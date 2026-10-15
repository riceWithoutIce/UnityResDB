# TASK-097: Candidate phase performance attribution

## Status

DONE

- Active actor: none; Attempt 3 independent frozen-scope review PASS.
- Attempts 1/2 remain immutable PARTIAL records; Attempt 3 source/generated
  acceptance is PASS / COMPLETE. No real-project run or release is authorized.

- Parent task: `TASK-096`
- This task is diagnostic only. It does not claim a performance improvement or
  authorize another ZT Full Rebuild run.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: the change crosses Worker timing boundaries, bounded
  diagnostics, and Aggregator backpressure semantics; the Verifier must check
  that the new measurements remain observational and do not alter outcomes.

## Objective

Split the existing candidate-cost `parser_provider` measurement into bounded,
comparable phases for the production Full Rebuild v2 ordinary YAML route. The
diagnostics must distinguish provider execution, bridge publication/wait,
identity/meta finalization, and existing Aggregator writer/transaction/commit
costs without changing route selection, parser concurrency, batching policy,
publication, cleanup, or failure semantics.

The result must make the current real-project baseline explainable. It must
preserve the distinction between inclusive nested timings and additive wall
time; no report may sum overlapping phases as if they were independent.

## Scope

- `IndexWorkerRuntime` ordinary YAML attempt and direct timing/metrics
  consumers.
- Existing bounded candidate-cost diagnostics schema, codec, receipt binding,
  and its focused generated fixtures. A versioned additive schema boundary is
  allowed; historical v1 receipts remain immutable.
- Existing Aggregator metrics needed to expose queue wait, writer operation,
  transaction, and commit boundaries already used by the candidate receipt.
- Focused selector dispatch and one adjacent candidate-cost diagnostics suite.

## Constraints

- Observation only: do not change parser concurrency, route selection, YAML
  provider behavior, channel capacity, producer batching, batch-fill window,
  transaction limits, memory policy, stop-budget behavior, publication order,
  cleanup, or error attribution.
- Keep the existing bounded receipt size, ownership, source/result digest
  binding, partial-result semantics, and inclusive nested timing declaration.
- Provider core timing must exclude synchronous Aggregator bridge waits; bridge
  publication and wait must be represented separately. Identity/meta
  finalization must have its own bounded measurement.
- Diagnostics and probe/serialization failures must not change the initiating
  result, active generation, cleanup, or cancellation behavior.
- Do not add per-resource files, unbounded event logs, periodic disk writes, or
  hot-path payload copies. Keep the measurement overhead bounded and explicit.
- Preserve prior TASK-096 evidence and all protected ZT/FixtureProject state.
- No Unity/MCP launch, private-resource reads, operational Full Rebuild,
  Runtime deployment, performance acceptance claim, Git stage/commit/push,
  environment-variable changes, process termination, or broad regression.
- Coder is the sole writer. Verifier is read-only and reviews one stable Coder
  snapshot plus the focused evidence.

## Non-goals

- Optimizing the parser, increasing concurrency, changing Aggregator batching,
  reducing commit frequency, or changing memory limits.
- Proving that the current route completes within 600 or 750 seconds.
- Re-running the ZT project or publishing a complete index.
- Replacing the existing candidate-cost v1 history or rewriting old receipts.

## Acceptance Criteria

- [ ] A versioned bounded diagnostic record reports separate provider-core,
  bridge-publication/wait, identity/meta-finalization, writer, transaction,
  commit, and queue-wait measurements with explicit inclusive/nested semantics.
- [ ] Generated fixtures prove the phase boundaries, partial terminal result,
  cancellation/failure outcome preservation, canonical digest binding, receipt
  size bound, and no publication on incomplete candidate runs.
- [ ] The focused selector runs the new attribution fixtures and retains the
  existing candidate-cost diagnostics assertions unchanged.
- [ ] The production dependency graph and Harness graph build with zero
  warnings/errors; no execution-policy or schema consumer is silently changed.
- [ ] An independent read-only Verifier returns one frozen-scope verdict.

## Gate Classification

- Functional hard gates: bounded schema/codec, phase boundary correctness,
  result/publication/cleanup preservation, focused fixtures, and build health.
- External prerequisites: none for source/generated verification.
- Evidence warnings: no real-project rerun, no parser optimization claim, no
  concurrency or batching recommendation, and no complete-index acceptance.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Frozen command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-phase-attribution -HardTimeoutSeconds 600`.
- The selector must include the new phase-attribution fixtures and retain
  `focused-candidate-cost-diagnostics` as the single adjacent suite.
- Run one pinned locked restore and one serial Release/win-x64 build through the
  existing owned validation runner. Stop on the first build, selector,
  evidence, source-drift, ownership, or cleanup failure; do not retry or open
  an automatic Attempt 2.
- No operational Unity/MCP or real-project run is part of this task.
- Record source snapshot, changed files, exact commands/exit codes, fixture
  counts, evidence/cleanup, NOT RUN scope, and remaining risks.

## Result

Coder appends immutable Results with the phase schema, changed files, checks,
original errors, cleanup, and next handoff. Verifier returns one read-only
frozen-scope verdict. Preserve every earlier attempt and receipt.

## Next

- Actor: User/Planner
- Action: review Attempt 1 PARTIAL and decide a narrow generated-result helper
  prerequisite repair; no retry or repair was dispatched by Coder.
- Gate: a separately authorized stable source/generated PASS admits the
  independent Verifier; no performance tuning or real-project run.

## Result — Coder Attempt 1 2026-10-15 (immutable PARTIAL)

Actor: task-scoped `resdb.coder.deep` subagent; sole source writer.
Branch `codex/resdb-development`; HEAD
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty.
Run ID `task097-attempt1-20261015`; source snapshot before and after validation:
`7c42e5a658dbb1877c4afc581d73e72dc5f41557ee017aaa6428295dc1db8916`.

Implementation: candidate-cost diagnostics v2 adds fixed four-phase attribution
v1 while retaining all fourteen existing operations and four routes. Production
ordinary provider core excludes only its own nested bridge callback ticks;
bridge acceptance includes conversion/publication and separately records
incomplete synchronous task wait (including resumption, not queue-only wait).
Identity/meta finalization has its own scope. Partial failures use `finally`
scopes. No parser, route, batching, queue, transaction, memory, deadline,
publication, cleanup or error-attribution policy was changed. Historical v1
receipts remain untouched, with explicit development-phase schema retirement.
The governing timing contract records units, inclusion/exclusion, fixed bounds
and observational overhead; it is included in the source snapshot.

Exact changed files for this attempt (other dirty files pre-existed):

- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ProviderAttemptAggregatorBridge.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidatePhaseAttribution.cs` (new)
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidatePhaseAttributionContractTests.cs` (new)
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidateCostDiagnostics.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidateCostDiagnosticsContractTests.cs` (two helper visibility changes only; original assertions retained)
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs` (Harness dispatch only)
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj` (exclude new fixture from production)
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/ProjectService.Common.ps1` (bind governing timing contract)
- `docs/contracts/index-job-phase-timing-v1.md`
- `docs/tasks/TASK-097-candidate-phase-attribution.md`

Exactly one owned chain was executed:

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-phase-attribution -RunId task097-attempt1-20261015 -HardTimeoutSeconds 600
```

Wrapper exit code **1**; elapsed **49,631ms**. The pinned SDK is `10.0.300`.
The existing runner executes one locked restore and one serial build for each
required dependency graph (Harness project-service and Production Sidecar):

```text
dotnet restore <graph-project> --runtime win-x64 --configfile <graph-NuGet.config> --locked-mode --disable-parallel -p:RestoreFallbackFolders= -p:RestoreAdditionalProjectFallbackFolders= <graph-properties>
dotnet build <graph-project> --configuration Release --runtime win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=true <graph-properties>
```

These are the runner's actual argument templates, not an independently retained
expanded command transcript. Harness project/config are
`Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj`
and `Tools~/project-service-poc/NuGet.config`; Production project/config are
`Tools~/resdb-mcp/src/UnityResDB.Sidecar/UnityResDB.Sidecar.csproj` and
`Tools~/resdb-mcp/NuGet.config`, all below `Packages/com.rice.unity-resdb`.
Graph properties are `ResDBValidationHarness=true|false`,
`BuildInParallel=false`, and the five existing graph-specific artifact roots
under `.codex-artifacts/unityresdb-validation/runs/project-service/task097-attempt1-20261015/artifacts/harness|production/`.
Both restore calls exited 0; both build calls exited 0 with **0 warnings/errors**;
Harness build reported 19.96s and Production build 18.87s. All existing lock
digest and graph output checks passed. The focused Harness child exited **1**.

Primary fixtures: **2/3 executed**, then stop on first failure; **3/6 NOT RUN**.
The single adjacent candidate-cost diagnostics suite: **11 NOT RUN**. Passed:
attempt-local bridge subtraction/throwing-finalization boundary; deterministic
incomplete bridge failure/cancellation preservation. Failed:
`phase_production_ordinary_routes_publish_bound_v2_fixed_receipt`.

Original error:
`ProjectServiceContractException: Meta coverage diagnostics are not bounded canonical project-relative paths.`
Code: `meta_coverage_diagnostics_invalid`. Stack: new generated Production
fixture -> reused `CandidateCostDiagnosticsContractTests.PublishAndRead` -> its
existing `CreateWorkerResult` -> `WriteTerminalResultAndCandidateDiagnostics` ->
`FastFullRebuildWorkerResult.Validate` -> `MetaCoverageDiagnostics.Validate`.
The generated run reached converged/published before the fixture tried to
construct its result. Read-only attribution after stop found that this helper
passes `ConflictedMeta*` but omits the currently required published-result
`MetaProjectionOverflow*` fields. The validator maps the absent overflow count
to -1 and rejects it. This is a fixture result-construction prerequisite; it
does not demonstrate a production phase-timing or YAML-parser failure. The
helper was not repaired and no test was rerun in Attempt 1.

Canonical evidence:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task097-attempt1-20261015/result.json`.
SHA-256 `fbba73b420647f0f463d1123fdb803d918a6e79c46562252796303922d5079c1`.
Evidence `status=failure`; `cleanup_outcome=removed`; `cleanup_error=none`;
owned run root absent; `persistent_environment=unchanged`. The bounded retained
tail includes the initiating exception; `original_error` itself is tail-bounded
and starts part-way through the stack. No source/lock drift was reported.

NOT RUN: remaining primary/adjacent assertions, independent Verifier, Unity,
Unity MCP, real/private resources, ZT/FixtureProject operational work, Full
Rebuild, Runtime publish/install, performance acceptance, other suites or broad
regression. No environment changes, process termination, Git stage/commit/push,
or protected-state cleanup occurred.

Remaining risks: source graphs build, but full phase/codec/terminal evidence is
not established until the fixture prerequisite is repaired and the complete
focused chain passes. No real-project overhead or throughput claim is made.

`next_handoff`: owner=User/Planner; action=decide a separately authorized narrow
fixture-terminal-result prerequisite repair and new bounded attempt;
gate=PARTIAL, no Verifier admission; dispatch_status=not_dispatched.
Completed: Attempt 1 stopped after first failure; writer released.

## Authorization — Attempt 2 2026-10-15

User authorized the proposed narrow repair: "同意授权". Preserve Attempt 1
and its evidence unchanged. The sole implementation change allowed is filling
the existing generated `CreateWorkerResult` helper's `MetaProjectionOverflow*`
fields from its authoritative generated result, without defaults that conceal
missing evidence or changes to assertions, production semantics or policies.
Append an immutable Attempt 2 Result to this card.

Run once through the existing owned runner:
`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-phase-attribution -RunId task097-attempt2-20261015 -HardTimeoutSeconds 600`.
This includes the two existing dependency graphs and the six phase-attribution
fixtures plus eleven candidate-cost adjacent fixtures. First failure stops;
no automatic Attempt 3 or operational run. Preserve original errors, source
snapshot, locks, environment and cleanup evidence. Stable complete PASS and
released writer automatically admit the declared independent deep read-only
Verifier for frozen TASK-097 acceptance and its named adjacent scope, without
rerunning builds/tests. Findings return to User/Planner once. No commit/push,
release/install, Unity/MCP, private resources or real Full Rebuild is authorized.

Next actor: Coder. Action: narrow helper repair and one bounded Attempt 2.

## Result — Coder Attempt 2 2026-10-15 (immutable PARTIAL)

Actor: task-scoped `resdb.coder.deep` subagent; sole source writer.
Branch `codex/resdb-development`; HEAD
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; no Git index changes made.
Run ID `task097-attempt2-20261015`; source snapshot captured by the runner and
recomputed after the stopped chain:
`8c785a1658b11cb6b3d8ddd4ba05aae42ea72dc0ea1050f7eec9f0576cbca212`.

Functional verdict: FAIL (focused cancellation fixture).
Evidence status: PARTIAL (first-failure stop; no Verifier admission).

Only implementation change in this attempt:
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidateCostDiagnosticsContractTests.cs`,
inside `CreateWorkerResult`. Its three `MetaProjectionOverflow*` constructor
arguments now map directly from `fixture.Publisher.ReadActive()` when
`run.Published`, otherwise null, matching the existing publication-diagnostics
mapping. No fallback count, path list or truncation value was introduced.
No assertions, production code, scheduling or timing policies were changed.
This Result is the only task-document addition; Attempt 1 and unrelated dirty
files were preserved. The repaired file SHA-256 is
`45710d069631fb32b07e52765550660cd858e5fd62916a2135948782dc38d22a`.

Exactly one authorized owned chain was executed:

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-phase-attribution -RunId task097-attempt2-20261015 -HardTimeoutSeconds 600
```

Wrapper exit code **1**; elapsed **44,180ms**. The runner uses pinned SDK
`10.0.300`. Both existing locked restores exited 0; Harness and Production
serial Release/win-x64 builds each exited 0 with **0 warnings/errors**.
Harness build reported 20.26s; Production build 16.57s. The existing graph
output and pre-selector source/lock checks passed. Restore/build argument
templates, projects and configs are the unchanged ones recorded in Attempt 1;
the isolated graph roots instead belong to
`.codex-artifacts/unityresdb-validation/runs/project-service/task097-attempt2-20261015/artifacts/harness|production/`.
No separately expanded build-command transcript was retained by this selector.
The focused Harness child exited **1**.

Primary fixtures: **3/4 executed passed**, then stop; **2/6 NOT RUN**.
The single adjacent candidate-cost diagnostics suite: **11 NOT RUN**.
Passed primary fixtures:

- `phase_local_ticks_exclude_only_own_bridge_and_record_throwing_finalization`
- `phase_bridge_wait_preserves_incomplete_failure_and_cancellation`
- `phase_production_ordinary_routes_publish_bound_v2_fixed_receipt`

The third fixture, which failed in Attempt 1, now passed with the direct helper
mapping. The fourth fixture failed:
`phase_production_cancellation_retains_partial_and_no_publication`.
Original error:
`System.InvalidOperationException: Cancellation published or lost its authoritative outcome: source_epoch_cancelled`.
The retained stack points to `CandidatePhaseAttributionContractTests.Cancelled`
line 129, called by `RunFocused` line 28, and its `Require` line 182. The failing
compound assertion requires `run.Outcome == SourceEpochOutcome.Cancelled`,
`!run.Published`, and `fixture.Publisher.ReadActive() == null`. The error reports
the reason but not the values of those three operands; this evidence alone does
not identify which operand failed. No repair, assertion change, additional
execution, or broader cause investigation followed the first failure.

Canonical evidence:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task097-attempt2-20261015/result.json`.
SHA-256 `63f34b3475199527eed443bd908d246a8e3d35960f93738ff74ec12110c7de2c`.
Evidence `status=failure`; original initiating error and bounded stack retained;
`cleanup_outcome=removed`; `cleanup_error=none`; owned run root confirmed absent;
`persistent_environment=unchanged`; completed UTC `2026-10-15T04:24:56.2972132Z`.
No source/lock drift was reported. Attempt 1 evidence SHA-256 was rechecked and
remains `fbba73b420647f0f463d1123fdb803d918a6e79c46562252796303922d5079c1`.

NOT RUN: the last two primary fixtures, all eleven adjacent fixtures,
independent Verifier, Unity/MCP, private or real resources, operational Full
Rebuild, ZT/FixtureProject operations, Runtime publication/install, performance
acceptance, other suites and broad regression. No environment persistence,
process termination, Git stage/commit/push, or protected-state cleanup occurred.
Only the runner's owned generated run was removed; immutable evidence remains.

Remaining risk: the focused cancellation/publication condition is unresolved,
and the complete primary/adjacent phase/codec/terminal evidence is not
established. Build health and the repaired published-result fixture do not
substitute for a complete selector PASS or real-project performance evidence.

`next_handoff`: owner=User/Planner; action=review this first-failure evidence and
decide any separately authorized narrow cause analysis or subsequent attempt;
gate=PARTIAL, Verifier not admitted; dispatch_status=not_dispatched.

Completed: narrow helper repair and one bounded Attempt 2; first failure
preserved; writer released.
Next actor: User/Planner
Next action: decide the unresolved cancellation-fixture boundary before any new
repair or execution.

## Authorization — Attempt 3 2026-10-15

User authorized the proposed narrow correction: "继续授权". Preserve Attempts
1/2 and their evidence. Read-only Planner attribution found that generated
fixtures share the publication root, and the earlier successful fixture leaves
an active generation there; cancellation/failure must preserve that baseline,
not require the root to have no active generation.

Only `CandidatePhaseAttributionContractTests.cs` may change implementation in
this attempt. Capture the actual active baseline before the cancellation and
failure runs and assert unchanged published generation/content afterward;
retain exact authoritative outcome/reason, `Published == false`, partial phase
evidence and owned cleanup assertions. Split diagnostics as needed so any
failure reports the individual observed conditions. Do not reset shared state,
accept arbitrary baseline drift, weaken assertions, or change production code.
If this attribution is contradicted or a semantic change is required, stop and
report rather than adding a workaround. Append an immutable Attempt 3 Result.

Execute exactly one existing owned chain:
`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-phase-attribution -RunId task097-attempt3-20261015 -HardTimeoutSeconds 600`.
Both dependency graphs, six primary fixtures and eleven adjacent candidate-cost
fixtures remain required. First failure stops; no automatic Attempt 4 or extra
test run. Stable complete PASS and released writer admit the declared deep
read-only Verifier automatically to review TASK-097 frozen scope and its named
adjacent regression, without rebuilding or rerunning tests. Findings return
once to User/Planner. No performance tuning, real-project run, Unity/MCP,
private resources, release/install, persistent environment changes, protected
cleanup, process termination, Git stage/commit/push or other suites.

Next actor: Coder. Action: narrow baseline-assertion correction and Attempt 3.

## Result — Coder Attempt 3 2026-10-15 (immutable PASS)

Actor: task-scoped `resdb.coder.deep` subagent; sole source writer.
Run ID `task097-attempt3-20261015`.
Functional verdict: PASS (bounded Coder source/generated checks).
Evidence status: COMPLETE for the authorized runner chain; independent Verifier
pending automatic parent handoff, not performed by Coder.

Only implementation file changed in this attempt:
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidatePhaseAttributionContractTests.cs`.
Its cancellation and malformed-YAML failure fixtures now capture the actual
non-null `activeBefore` immediately before their run, requiring the preceding
successful fixture's publication baseline to exist. After each incomplete run,
the fixtures require the same generation, logical content SHA-256, database
SHA-256 and database byte count. Both reads use `ReadActive`, which validates the
pointer against the immutable manifest and the actual database's size, hash and
logical content. No publication root or baseline is reset or manufactured.

Outcome, `Published == false`, exact receipt-to-run terminal outcome/reason,
partial state, provider phase counts and owned candidate cleanup assertions
remain mandatory. Cancellation additionally requires the authoritative
`SourceEpochReason.Cancelled`. Assertions now report observed outcome, reason,
publication, generation/content digests, byte counts or phase counts at the
failed boundary instead of the previous opaque compound message. The shared
root in `ProductionFixture` and the prior successful fixture agree with the
Planner attribution; no contradictory production behavior was found. No
production implementation, timing, route, batching, scheduling or policy change
was made. This appended Result is the only task-document addition; all earlier
Results and unrelated dirty state were preserved.

Final fixture-file SHA-256:
`569723b722a0206efa6fe82b540978e4e9903ff6e2827f8b75466446c80f5282`.
Runner source snapshot, independently recomputed after completion:
`c287f80a58cf21c450461d2bda75eb19732dccb8788404e6fb1484727e7cee44`.
The task card is outside that source digest; this Result does not alter the
validated implementation snapshot.

Exactly one authorized owned chain was executed, with no extra test run:

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-phase-attribution -RunId task097-attempt3-20261015 -HardTimeoutSeconds 600
```

Wrapper exit code **0**; runner elapsed **42,437ms**. Pinned SDK remains
`10.0.300`. Both existing graph locked restores exited 0; Harness and Production
serial Release/win-x64 builds each exited 0 with **0 warnings/errors**.
Harness build reported 16.98s; Production build 16.42s. Required graph outputs,
source digest and lock checks passed. The focused Harness child exited **0**.
The actual restore/build argument templates are unchanged from Attempt 1:

```text
dotnet restore <graph-project> --runtime win-x64 --configfile <graph-NuGet.config> --locked-mode --disable-parallel -p:RestoreFallbackFolders= -p:RestoreAdditionalProjectFallbackFolders= <graph-properties>
dotnet build <graph-project> --configuration Release --runtime win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=true <graph-properties>
```

Harness project/config and Production Sidecar project/config are the same
exact paths recorded in Attempt 1. Graph properties are
`ResDBValidationHarness=true|false`, `BuildInParallel=false` and the five
existing graph-specific artifact roots, now under
`.codex-artifacts/unityresdb-validation/runs/project-service/task097-attempt3-20261015/artifacts/harness|production/`.
The selector did not retain a separately expanded build-command transcript.

Primary fixtures: **6/6 PASS**. The named single adjacent candidate-cost
diagnostics suite: **11/11 PASS**. Primary coverage includes attempt-local
provider/bridge subtraction and throwing finalization; incomplete bridge
failure/cancellation; generated ordinary production routes and bound v2
receipt; production cancellation and malformed-YAML failure preserving the
prior publication, partial phases and cleanup; diagnostic publication failure
isolation and bounded codec. Existing adjacent assertions were not changed.

The existing generated overhead observation reported enabled/disabled elapsed
`206533/155801` microseconds and current-thread allocations `4495368/4511424`
bytes. It is one generated sample, ordered enabled then disabled, with
current-thread allocations only, no threshold and `hard_gate=false`; it does
not establish real-project overhead, performance improvement or acceptance.

Canonical evidence:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task097-attempt3-20261015/result.json`.
SHA-256 `14f128a1d6c34569c6cad5da0eb51e2209d3e84850e098048b0838e2ec39cc71`.
Evidence `status=success`; `original_error=none`; `cleanup_outcome=removed`;
`cleanup_error=none`; owned run root confirmed absent;
`persistent_environment=unchanged`; completed UTC
`2026-10-15T04:32:31.5232361Z`. No source/lock drift was reported. Earlier
evidence was rehashed and remains unchanged: Attempt 1
`fbba73b420647f0f463d1123fdb803d918a6e79c46562252796303922d5079c1`;
Attempt 2 `63f34b3475199527eed443bd908d246a8e3d35960f93738ff74ec12110c7de2c`.
Only the runner's owned generated run was removed; immutable evidence remains.

NOT RUN: independent Verifier (next stage), Unity/MCP, private or real resources,
operational Full Rebuild, ZT/FixtureProject operations, Runtime publication or
installation, performance acceptance, other suites and broad regression.
No persistent environment changes, external process termination, Git index or
repository writes, protected-state cleanup, or extra agent dispatch occurred.
Remaining limits: this is source/generated evidence only; no real-project
throughput, parser optimization, complete-index or release acceptance claim.

`next_handoff`: owner=Verifier; action=parent automatically dispatches the
declared independent deep read-only Verifier against this stable snapshot,
TASK-097 frozen acceptance and its named adjacent scope; gate=stable complete
Coder PASS and released writer; dispatch_status=parent_pending. Verifier must
not rebuild or rerun tests; findings return once to User/Planner.

Completed: narrow cancellation/failure baseline assertion correction and one
bounded Attempt 3 PASS; immutable evidence retained; writer released.
Next actor: Verifier
Next action: parent dispatches the declared independent read-only review of
the stable TASK-097 snapshot and existing focused evidence.

## Result — Independent Verifier Attempt 3 2026-10-15

Functional verdict: PASS. Evidence status: COMPLETE, limited to the frozen
TASK-097 source/generated scope. No BLOCKER or FOLLOW-UP findings.
Verifier remained read-only, did not contact Coder, and did not rerun tests.

Independently recomputed source snapshot:
`c287f80a58cf21c450461d2bda75eb19732dccb8788404e6fb1484727e7cee44`.
Bound Attempt 3 evidence SHA-256:
`14f128a1d6c34569c6cad5da0eb51e2209d3e84850e098048b0838e2ec39cc71`.
Receipt success, primary 6/6, adjacent 11/11, cleanup removed, persistent
environment unchanged. Owned run root absent; Attempts 1/2 evidence unchanged.
Existing locked restores and serial Release/win-x64 builds passed both graphs
with zero warnings/errors. Actual runner branches, graph isolation and Harness
compilation boundaries were reviewed. Per-step build output was not separately
retained; build conclusions use the stable Coder Result and bound runner
receipt, not independent reproduction.

Review confirmed provider-core wraps Execute and subtracts only attempt-local
bridge ticks before unit conversion; bridge publication includes conversion,
publication, synchronous wait and deferred terminal messages. Finalization has
its own full scope. Incomplete-task wait is retained through finally on failure
and cancellation, includes caller resumption, and is distinct from queue-only
backpressure; completed tasks do not invent waiting. Exceptions propagate.

The v2 receipt preserves four routes, fourteen operations, four fixed phase
counters, missing measurements and explicit nested/inclusive semantics. Actual
production factory/store/codec, canonical/result digest binding and bounded
terminal publication are connected. Cancellation/failure fixtures require an
existing nonempty baseline and preserve its generation, logical/database digest
and bytes; ReadActive validates pointer/manifest/database. Exact cancellation
reason and authoritative run outcome/reason, unpublished/partial state and owned
cleanup assertions remain. The adjacent helper's overflow fields use direct
publication mappings without missing-evidence defaults; selector requires all
six primary fixtures before the eleven original adjacent fixtures.

NOT RUN: restore/build/selector by Verifier; Unity/MCP, real/private resources,
SQL, operational Full Rebuild, Runtime publish/install, performance acceptance
or full regression. Generated overhead is advisory only; it does not prove
real-project throughput, optimization gains, complete index or release safety.

Planner accepted this frozen source/generated PASS and closed TASK-097. Earlier
attempt records remain unchanged. No Git publication was performed.
Completed: TASK-097 source/generated implementation and independent review.
Next actor: User/Planner.
Next action: align a separately authorized local release/install and bounded
real-project diagnostic observation if real performance attribution is needed.
