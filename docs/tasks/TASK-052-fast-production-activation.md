# TASK-052: Fast Full Rebuild production activation

## Status

DONE

- Parent task: `TASK-051`

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is a release-critical cross-module activation spanning
  the Unity producer, external control, process launch, Fast handoff, Worker
  terminal convergence, publication safety, cancellation, progress projection,
  Runtime packaging, and compatibility with existing generations.

## Objective

Make the Project Control `Full Rebuild` action execute the production Fast Full
Rebuild path defined by `fast-full-rebuild-v1`. The user-facing command must no
longer launch the legacy `IndexWorkerProcess.RunAsync` path, and it must never
silently fall back to that path.

Close the complete activation chain in one coherent task: Unity producer to
canonical external command, Project Service admission and Fast handoff, one
production Fast Worker process, `FastFullRebuildCoordinator`, terminal
result/lifecycle/ack convergence, cancellation, bounded progress projection,
Runtime publication contents, and a later small-project Runtime acceptance
gate. Do not split routine compile or adjacent contract corrections into new
tasks.

## Scope

- Unity Project Control command production, display state, and progress fields.
- External command/control schemas, stores, claims, lifecycle, timing, ack, and
  recovery needed for the distinct Fast command/result identities.
- Project Service admission, Fast handoff construction, process launch, and
  cancellation routing.
- Sidecar/Program production dispatch for a distinct Fast Worker entry.
- Existing `FastFullRebuildCoordinator`, `SourceEpochWorkerGate`,
  `SourceEpochProductionWorkerSession`, production routes, candidate validation,
  publication, and cleanup integration.
- Runtime publish/package contents needed to carry the new production entry.
- Focused generated contract fixtures and one adjacent terminal-convergence
  regression.
- Later task-local Runtime deployment and small FixtureProject acceptance remain
  part of TASK-052 but require a separate explicit User authorization after the
  source and read-only verification gates pass.

## Frozen Design

### User-facing command

- Project Control `Full Rebuild` submits the distinct Fast command identity
  `fast_full_rebuild_v1` and expects `fast_full_rebuild_result_v1`.
- The Fast command may use the existing exclusive index control slot, but its
  canonical command/profile/result identities must remain distinct from legacy
  `full_index`, request-v3, and Forensic Capture.
- Legacy `full_index` compatibility may remain for historical recovery or an
  explicitly named diagnostic path, but it is not the default user action and
  is never an automatic fallback.

### Production launch and handoff

- Project Service validates the same project/configuration/profile/scope and
  quiescence boundaries before claiming the Fast command.
- It creates exactly one canonical `resdb-index-worker-fast-handoff-v1` bound to
  the external command, launch identity, generation, roots, excludes,
  classification policy, attempt settings, execution profile, and Source Epoch.
- The Fast handoff contains no prebuilt Manifest or request-v3 substitution.
- One distinct production process entry consumes that handoff and invokes
  `FastFullRebuildCoordinator`; the legacy `worker` entry continues to consume
  request-v3 only.
- Missing, malformed, replaced, mismatched, or unsupported Fast evidence fails
  closed. There is no retry into the legacy Worker.

### Terminal and progress behavior

- Published, failed, cancelled, blocked, and recoverable post-commit outcomes
  converge once through matching Fast result, lifecycle, timing, and ack
  evidence while preserving the prior active generation on non-published paths.
- The existing Cancel action reaches the active Fast Worker and produces a
  bounded terminal result without killing Unity or an unrelated process.
- Project Service and Project Control project the active Fast phase and bounded
  progress from source-bound evidence. They must not display `failed / 0 / 0`
  while a live Worker heartbeat is advancing.
- Progress is diagnostic and monotonic; it must not invent a total when Source
  Epoch or Inventory cannot yet prove one.

### Runtime and compatibility

- The supported Runtime publish contains the Fast production entry and all
  required dependencies. Source and published Runtime dispatch must agree.
- Existing valid generations remain readable. The first Fast Evidence-schema
  generation is a complete atomic replacement; legacy and Fast Evidence are not
  mixed in one incremental generation.
- Query behavior and legacy read compatibility do not depend on the build entry
  used to create a valid generation.

## Constraints

- Coder is the sole writer. Verifier is read-only and begins only from one
  stable Coder Result that passes review admission.
- Preserve the normative `fast-full-rebuild-v1` correctness, Source Epoch,
  Evidence, Governor, single-Writer, cancellation, cleanup, and publication
  contracts. Do not weaken validation to meet the performance target.
- Do not redesign route algorithms, large-YAML v4, Parser semantics, query
  schemas, or Forensic Capture.
- Do not read representative/private resources, enumerate external `Assets`, or
  run a real Full Rebuild in the source implementation stage.
- Do not launch Unity, create a Unity project, start Unity validation, deploy or
  replace Runtime, or use/reconnect/reconfigure Unity MCP during the source
  implementation and frozen review stages.
- Runtime deployment, an already-open FixtureProject operation, or any Unity/MCP
  acceptance requires a later explicit User authorization within this task.
- Do not query AIServer Memory or Wiki.
- Do not stage, commit, push, or alter unrelated/protected local state.
- Preserve all existing dirty files and historical task/evidence records. Append
  a new Result; never overwrite an earlier attempt.

## Non-goals

- Another representative-project Full Rebuild or performance claim.
- Optimizing the Fast route to `<=600s`; this task makes that path real and
  measurable before the next projection and representative run.
- Removing legacy request-v3/result-v3 recovery compatibility.
- Full regression, release publication, package-version change, MCP transport
  redesign, or Forensic Capture activation.

## Acceptance Criteria

- [ ] Project Control `Full Rebuild` emits the distinct Fast identity and cannot
      silently dispatch legacy `full_index`.
- [ ] One external Fast command creates one canonical handoff and launches one
      production Fast Worker entry invoking `FastFullRebuildCoordinator`.
- [ ] Generated mixed identity-only, ordinary-YAML, and large-YAML inputs pass
      through existing production route owners, Source Epoch, Governor,
      candidate validation, one Writer, and atomic publication.
- [ ] Fast result, lifecycle, timing, ack, generation, receipt, and handoff
      identities close on the same command/job/launch for published, failed,
      cancelled, and recovery paths.
- [ ] Cancellation and all pre/post-launch failures preserve the prior active
      generation, leave no partial publication, and clean or explicitly retain
      only positively owned state.
- [ ] Live progress projection cannot report terminal failure or `0 / 0` while
      a matching live Fast heartbeat reports advancing bounded work.
- [ ] Existing legacy generations and request-v3 recovery remain readable and
      distinct; no Fast-to-legacy fallback or mixed Evidence generation exists.
- [ ] The supported Runtime publish includes and dispatches the Fast entry.
- [ ] The affected Release build and focused activation selector pass with zero
      warnings/errors, followed by the named adjacent convergence regression.
- [ ] After separate User authorization, one small FixtureProject Runtime
      acceptance proves the installed Runtime uses the Fast entry; it must not
      use the representative project or claim the `<=600s` product target.

## Gate Classification

- Functional hard gates: wrong user command identity; legacy fallback; duplicate
  Worker/Writer; mismatched handoff/result/lifecycle/ack; partial publication;
  prior-generation loss; cancellation/cleanup failure; false terminal progress;
  focused activation or adjacent convergence failure.
- External prerequisites and scope: Runtime deployment and FixtureProject Unity
  acceptance require explicit User authorization and an already-open exact
  project/MCP binding. Their absence does not invalidate source implementation.
- Evidence or operational warnings: representative performance, peak memory,
  complete package regression, and release publication remain later evidence.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Add one exact selector:
  `Run-Contract-Tests.ps1 -Selector focused-fast-production-activation -HardTimeoutSeconds 600 -RunId <owned-run-id>`.
- The selector must cover external command production/admission, canonical Fast
  handoff, production process dispatch, complete generated mixed-route success,
  cancellation, failure/recovery convergence, legacy non-fallback, and progress
  projection.
- Adjacent regression suite:
  `focused-worker-terminal-convergence`; do not run broader suites by default.
- Coder may perform at most one locked restore, one serial Release `win-x64`
  `--no-restore` build, one focused activation selector, and one adjacent
  selector. A compile correction discovered inside this coherent slice remains
  in the same attempt; a behavioral test failure stops the attempt without an
  automatic retry.
- Total source-stage validation budget is `<=10 minutes`. If exceeded, stop
  before starting another command and return `PARTIAL`.
- Verifier reviews the frozen changed files, exact dispatch binding, Result, and
  named evidence without rerunning build or tests unless the User separately
  authorizes it.
- Runtime deployment and FixtureProject acceptance are `NOT AUTHORIZED` in the
  initial source attempt. After source PASS and explicit User authorization,
  append a task-local Runtime acceptance stage rather than creating routine
  transport tasks.

## Result

Coder appends changed files, source snapshot digest, exact commands and exits,
focused counts, dispatch-path proof, original errors, cleanup, NOT RUN scope,
remaining risks, and `next_handoff`. A read-only Verifier returns one consolidated
Verdict for Planner to append. Preserve every prior Result.

## Next

- Actor: `Coder`
- Action: implement the complete source-level production activation closure and
  run only the frozen focused verification chain. On a stable passing Result,
  hand off automatically to the read-only Verifier under the same task
  authorization.
- Gate: no Runtime deployment, Unity operation, representative-resource read,
  or real Full Rebuild is authorized by this initial stage.
- Dispatch status: `ready_for_coder_authorization`

## Coder Result: source implementation attempt 1 (2026-09-21)

- Profile: `resdb.coder.deep`; sole-writer source stage under the approved frozen task.
- Functional verdict: `FAIL`.
- Evidence status: `PARTIAL`.
- Completed implementation:
  - Project Control `Full Rebuild` now produces external command
    `fast_full_rebuild_v1`; legacy `full_index` remains a distinct compatibility
    identity and is not selected by the user-facing button.
  - Project Service admits the Fast command in the existing exclusive Index slot,
    creates one canonical `resdb-index-worker-fast-handoff-v1`, and dispatches a
    distinct `fast-worker` process. The new entry calls
    `ProjectServiceRuntime.RunFastWorkerAsync` and then
    `FastFullRebuildCoordinator`; it does not write or consume request-v3.
  - Added durable `fast_full_rebuild_result_v1`, matching handoff/result/process
    identity checks, cancellation signal handling, prior-generation-preserving
    failed/cancelled results, Fast lifecycle/ack result-schema convergence, and
    Fast recovery reads.
  - Added source-bound Fast heartbeat projection and the Project Control unknown-
    total label `Discovering bounded work...`, so pre-Inventory progress is not
    rendered as `0 / 0`.
  - Sidecar source dispatch includes `fast-worker`; the existing Sidecar project
    reference carries the Project Service assembly and its Fast implementation
    into the supported Runtime publish graph.
  - Added exact selector `focused-fast-production-activation` with generated
    mixed-route/Source Epoch/Governor/single-Writer/publication fixtures plus a
    real distinct child-process dispatch fixture, Fast-vs-request-v3 assertion,
    identity assertion, and monotonic progress fixture.
- Changed files owned by this attempt:
  - `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlProtocol.cs`
  - `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectWindow.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs` (new)
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastProductionActivationContractTests.cs` (new)
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/Program.cs`
  - `docs/tasks/TASK-052-fast-production-activation.md` (this append-only Result)
- Source snapshot SHA-256 before validation:
  `c7bad4279e8957e2dc5d26138d6566fe886301f295215034aa180a77350e9d59`.
- Validation attempt (`task052-source-20260921`, total `56,759 ms`):
  - one locked `dotnet restore --runtime win-x64 --locked-mode
    --disable-parallel -p:ResDBValidationHarness=true`: exit `0`;
  - one serial `dotnet build --configuration Release --runtime win-x64
    --no-restore --no-incremental --disable-build-servers -maxcpucount:1
    -p:BuildInParallel=false -p:UseSharedCompilation=false
    -p:ResDBValidationHarness=true`: exit `0`, `0 warnings`, `0 errors`;
  - `focused-fast-production-activation`: exit `0`, `7/7` passed. The set
    includes generated identity-only, ordinary-YAML, and large-YAML/v4 routes,
    Source Epoch, Governor, one SQLite Writer, publication/recovery/failure/
    cancellation cleanup, distinct external identities, a real `fast-worker`
    child process, absence of request-v3/result-v3 in that process job, and
    monotonic source-bound progress;
  - `focused-worker-terminal-convergence`: exit `1`, `5/6` passed. Per the
    frozen first-behavior-failure rule, no correction or retry was performed.
- Original behavioral error (preserved):
  `worker_live_wait_preserves_active_claim: System.InvalidOperationException:
  Live Worker wait did not preserve active service state and claim ownership.`
- Read-only diagnosis: the fixture writes a legacy `full_index` heartbeat with
  phase `building_candidate`; the new generic live-heartbeat projection copies
  that phase into external `worker_phase`, while the frozen adjacent legacy
  contract requires `reconciling`. Fast projection must be gated to the matching
  Fast command so legacy request-v3 display semantics remain unchanged.
- Cleanup: validation workspace outcome `removed`; evidence publication error
  empty; no child process was left running. Repository source changes remain
  unstaged and uncommitted.
- NOT RUN / NOT AUTHORIZED: no second attempt or selector retry; no Sidecar
  publish/build or distribution verification beyond the Project Service Release
  build; no Unity, MCP, Runtime deployment/replacement, FixtureProject operation,
  representative/private source read, real Full Rebuild, performance claim,
  full regression, Git stage/commit/push, or AIServer Memory/Wiki.
- Remaining risk: source activation is compile-clean and its focused Fast suite
  passes, but the known adjacent legacy status regression blocks a stable PASS
  and therefore blocks read-only Verifier admission and later Runtime acceptance.
- `next_handoff`: return to Planner/User for authorization of one new bounded
  Coder attempt that gates heartbeat phase/progress projection to
  `fast_full_rebuild_v1`, then reruns only the failed adjacent fixture and its
  immediate Fast progress regression under a newly frozen attempt budget.

Completed: source activation implementation and its primary focused evidence
completed, but attempt 1 stopped on the required adjacent regression.
Next actor: Planner

## Coder Result: bounded nullable correction attempt 6 (2026-09-21)

- Profile: `resdb.coder.deep`; User-authorized compile correction and frozen
  terminal/recovery verification.
- Functional verdict: `PASS`; evidence status: `COMPLETE` for the authorized
  source repair and adjacent regression.
- Change owned by Attempt 6:
  - `ExternalControlContractTests.cs` replaces the two nullable-flow accesses
    with explicit null branches and proven non-null local bindings. No default
    values, null-forgiving operators, skipped fields, weakened assertions, or
    product implementation changes were introduced.
  - `docs/tasks/TASK-052-fast-production-activation.md` receives this
    append-only Result.
- Source snapshot SHA-256 before validation:
  `fe38fe37a7b9d3e724d5b048895287fd21a7e4d6ba446fd5196063ce886b8934`.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-terminal-repair -HardTimeoutSeconds 600 -RunId task052-terminal-repair6-20260921`;
  exit `0`, elapsed `35,174 ms`.
- One locked restore: exit `0`.
- One serial Release `win-x64 --no-restore` build: exit `0`,
  `0 warnings`, `0 errors`.
- Strict sequential repair selector: `4/4 PASS`:
  - `fast_persisted_handoff_without_result_blocks_once`
  - `fast_prelaunch_failure_closes_claim`
  - `fast_recovery_rejects_launch_and_publication_mismatch`
  - `fast_terminal_states_and_legacy_remain_distinct`
- Adjacent `focused-fast-production-activation`: `7/7 PASS`. This includes
  the generated production Fast child-process path and the immediate legacy
  live-wait boundary embedded by the focused repair fixture.
- Original errors: 无.
- Cleanup: validation workspace `removed`; cleanup error `none`; no child
  process retained. Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-terminal-repair6-20260921/result.json`.
  Scoped `git diff --check` passed (line-ending warning only).
- NOT RUN / NOT AUTHORIZED: no broader regression, Sidecar publish or
  distribution verification, Runtime deployment, Unity/MCP, FixtureProject,
  representative/private resource read, real Full Rebuild, performance
  acceptance, Git stage/commit/push, AIServer, or unrelated cleanup.
- Remaining risks: evidence remains source/harness scoped. Runtime packaging,
  installation, user-triggered Fast acceptance, and representative performance
  remain separate authorized stages.
- `next_handoff`: read-only Verifier reviews the frozen Attempt 3-6 terminal
  and recovery source closure, Attempt 6 snapshot, append-only Results, and
  named durable evidence without rerunning tests.

Completed: Attempt 6 compiled cleanly and passed `4/4` focused terminal repair
plus `7/7` adjacent Fast production activation.
Next actor: Verifier

## Verifier Result: Attempt 6 finding-only recheck (2026-09-21)

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the authorized
  source-level terminal/recovery repair. Runtime/Unity acceptance remains
  `DEFERRED`.
- The independently recomputed source snapshot SHA-256 is
  `fe38fe37a7b9d3e724d5b048895287fd21a7e4d6ba446fd5196063ce886b8934`,
  exactly matching the Attempt 6 card and durable result. Evidence records
  `status=success`, elapsed `35,174 ms`, `original_error=none`, and cleanup
  `removed`; the accepted Release build reports zero warnings and errors.
- Original BLOCKER 1 is `CLOSED`: a persisted handoff without result resumes
  only its matching live launch or writes one durable `blocked` terminal after
  the launch is proven non-live. A pre-handoff task fault converges through a
  service-terminal failure with ack/lifecycle/timing and no fabricated launch.
- Original BLOCKER 2 is `CLOSED`: recovery rebinds result, handoff, claim,
  lifecycle Worker launch, and the current active generation/candidate. Launch
  or publication mismatch does not retire the claim; existing lifecycle
  schema/hash/ack conflicts fail closed.
- Original BLOCKER 3 is `CLOSED`: `blocked` remains distinct across Fast result,
  Worker status, external ack/status, lifecycle, and service timing, and is
  restricted to the Fast identity. Legacy terminal and progress behavior remain
  distinct.
- Immediate regressions are intact: the terminal-repair selector is strict,
  sequential, and first-failure stopping; its four fixtures pass; the original
  legacy live-wait boundary is retained; adjacent Fast production activation
  passes `7/7`.
- No remaining finding exists within the authorized source repair scope.
- `NOT RUN`: Sidecar publish/distribution, Runtime deployment, Unity/MCP,
  FixtureProject, representative/private resources, real Full Rebuild,
  performance acceptance, wider regression, Git mutation, or AIServer. The
  Verifier remained read-only and did not rerun build/tests.
- `next_handoff`: owner=`Planner/User`; action=`decide whether to authorize the
  task-local supported Runtime publish/deploy and small FixtureProject Fast
  acceptance gate`; gate=`source closure passed, but do not claim installed
  Runtime activation or representative performance`; dispatch_status=
  `awaiting_runtime_fixture_authorization`.

Completed: all three frozen terminal/recovery blockers are closed and the
TASK-052 source stage passes.
Next actor: Planner/User
Next action: separately authorize or defer the Runtime/FixtureProject acceptance
stage; do not run a representative Full Rebuild under this task.

## Coder Result: bounded prelaunch repair attempt 5 (2026-09-21)

- Profile: `resdb.coder.deep`; User-authorized single attempt scoped to
  `fast_prelaunch_failure_closes_claim`.
- Functional verdict: `FAIL`; evidence status: `PARTIAL`. The attempt
  stopped at its only build; no compile correction, second build, selector, or
  Attempt 6 was performed.
- Source changes:
  - `CompleteFailedFastStart` now explicitly disables synthetic Worker-launch
    evidence when converging the pre-handoff service terminal;
  - the prelaunch fixture now separately names durable ack, ack disposition,
    lifecycle presence/state/result schema, zero launch identity, claim
    retirement, prior-generation preservation, and timing identity assertions.
- Changed files owned by Attempt 5:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
  - `docs/tasks/TASK-052-fast-production-activation.md` (this append-only Result)
- Source snapshot SHA-256 before validation:
  `95af53fdf87706dfcf195b6b07afb925c3e5d8fb2fcb0b14359a36252c8a900f`.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-terminal-repair -HardTimeoutSeconds 600 -RunId task052-terminal-repair5-20260921`;
  exit `1`, elapsed `19,258 ms`.
- One locked restore: exit `0`.
- One serial Release `win-x64 --no-restore` build: exit `1`,
  `0 warnings`, `2 errors`.
- Original build errors:
  - `ExternalControlContractTests.cs(189,17): error CS8602:
    Dereference of a possibly null reference.`
  - `ExternalControlContractTests.cs(192,17): error CS8602:
    Dereference of a possibly null reference.`
  Both arise because the fixture's custom `Require(value != null, ...)` does
  not provide nullable-flow annotations before subsequent member access.
- Cleanup: validation workspace `removed`; cleanup error `none`; no child
  process retained. Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-terminal-repair5-20260921/result.json`.
  Scoped `git diff --check` passed (line-ending warnings only).
- NOT RUN / NOT AUTHORIZED: no compile correction or rebuild; no focused repair
  fixture; no adjacent Fast production activation suite; no wider regression,
  Runtime/Sidecar deploy or publish, Unity/MCP, FixtureProject, real or private
  resource read, Full Rebuild, performance acceptance, Git mutation, AIServer,
  or unrelated cleanup.
- Remaining risks: the prelaunch source correction is uncompiled and
  unverified; all Attempt 3 terminal/recovery changes remain barred from
  Runtime deployment and Verifier acceptance.
- `next_handoff`: Planner/User decides whether to authorize one bounded
  compile correction replacing the two nullable fixture accesses with
  flow-safe bindings, followed by the original focused and adjacent chain.

Completed: Attempt 5 exhausted its one-build budget at compile time with
`PARTIAL / FAIL`; no Verifier handoff.
Next actor: Planner

## Coder Result: bounded terminal repair attempt 4 (2026-09-21)

- Profile: `resdb.coder.deep`; User-authorized single correction attempt.
- Functional verdict: `FAIL`; evidence status: `PARTIAL`. Attempt 4 stopped
  on its first behavioral failure; no Attempt 5, correction, or retry.
- Completed within this attempt:
  - non-published Fast recovery now canonicalizes absent active generation as
    `""`, while published recovery still requires a real matching generation
    and candidate publication;
  - prelaunch Fast completion disables POC synthetic Worker-launch evidence;
  - `focused-fast-terminal-repair` now runs fixtures sequentially and stops
    immediately after the first failed fixture.
- Changed files owned by Attempt 4:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`
  - `docs/tasks/TASK-052-fast-production-activation.md` (this append-only
    Result)
- Source snapshot SHA-256 before validation:
  `9435e0ca0f038b17a1352ac500e2c4aa9ca48224b45183db302242acd6f8bce1`.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-terminal-repair -HardTimeoutSeconds 600 -RunId task052-terminal-repair4-20260921`
  exited `1` after `24,183 ms`.
- Locked restore: exit `0`.
- Serial Release `win-x64 --no-restore` build: exit `0`, `0 warnings`,
  `0 errors`.
- Focused repair selector: exit `1`, `1/2 PASS`. The first fixture
  `fast_persisted_handoff_without_result_blocks_once` passed. The second
  fixture `fast_prelaunch_failure_closes_claim` failed, so the remaining
  recovery-mismatch and terminal-distinctness fixtures were not run.
- Original behavioral error:
  `fast_prelaunch_failure_closes_claim: InvalidOperationException:
  Pre-handoff exception left an unretired active claim.`
  The assertion remains compound; Attempt 4 confirms the claim-closure
  behavior is still incorrect after synthetic launch evidence was disabled.
- Cleanup: validation workspace `removed`; cleanup error `none`; no
  validation child process retained. Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-terminal-repair4-20260921/result.json`.
  Scoped `git diff --check` passed (line-ending warnings only).
- NOT RUN / NOT AUTHORIZED: no correction/retry; no recovery-mismatch or
  terminal-distinctness fixtures after the first failure; no adjacent
  `focused-fast-production-activation` suite; no wider regression, Sidecar
  publish/distribution, Runtime deployment, Unity/MCP, FixtureProject,
  representative/private resource read, real Full Rebuild, performance
  acceptance, Git stage/commit/push, AIServer, or unrelated cleanup.
- Remaining risks: prelaunch Fast claim closure remains open, and the
  lifecycle/launch/publication and blocked-distinctness fixes have not received
  the required deterministic regression coverage in this attempt.
- `next_handoff`: Planner/User decides whether to authorize another bounded
  correction specifically locating the remaining prelaunch claim-retirement
  failure, then rerunning the untouched recovery/terminal and adjacent
  regressions. Do not deploy Fast Runtime acceptance.

Completed: Attempt 4 stopped at the first behavioral failure with
`PARTIAL / FAIL`; no Verifier handoff.
Next actor: Planner
Next action: obtain User authorization for one bounded repair/recheck attempt;
do not start Verifier or Runtime acceptance from this failed snapshot.

## Coder Result: bounded repair attempt 2 (2026-09-21)

- Profile: `resdb.coder.deep`; bounded repair of the single Attempt 1 legacy
  projection regression.
- Functional verdict: `PASS`.
- Evidence status: `COMPLETE` for the authorized source repair and focused
  recheck.
- Repair:
  - live Worker heartbeat validation remains shared, but heartbeat phase and
    processed/total projection now occurs only when the claimed command is
    `fast_full_rebuild_v1`;
  - legacy `full_index` continues to expose external Worker phase
    `reconciling` while its live claim remains owned;
  - added one narrow selector containing exactly the original failed legacy
    fixture and the adjacent Fast monotonic/source-bounded progress fixture.
- Changed files owned by Attempt 2:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastProductionActivationContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `docs/tasks/TASK-052-fast-production-activation.md` (this append-only Result)
- Source snapshot SHA-256 before validation:
  `bc813e030430205e0274ac28057a667b962222492784e6dcd813dbb0be414107`.
- Exact bounded runner invocation (exit `0`, elapsed `32,036 ms`):
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-production-progress-repair -HardTimeoutSeconds 600 -RunId task052-repair-20260921`.
- Exact restore stage (exit `0`):
  `dotnet restore G:\RiceProgram\UnityResDB-clean\Packages\com.rice.unity-resdb\Tools~\project-service-poc\src\UnityResDB.ProjectService.Poc\UnityResDB.ProjectService.Poc.csproj --runtime win-x64 --configfile G:\RiceProgram\UnityResDB-clean\Packages\com.rice.unity-resdb\Tools~\project-service-poc\NuGet.config --locked-mode --disable-parallel -p:RestoreFallbackFolders= -p:RestoreAdditionalProjectFallbackFolders= -p:ResDBValidationHarness=true -p:BuildInParallel=false -p:ProjectServiceArtifactsRoot=G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-repair-20260921\artifacts`.
- Exact serial build stage (exit `0`, `0 warnings`, `0 errors`):
  `dotnet build G:\RiceProgram\UnityResDB-clean\Packages\com.rice.unity-resdb\Tools~\project-service-poc\src\UnityResDB.ProjectService.Poc\UnityResDB.ProjectService.Poc.csproj --configuration Release --runtime win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBValidationHarness=true -p:ProjectServiceArtifactsRoot=G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-repair-20260921\artifacts`.
- Exact focused selector stage (exit `0`):
  `dotnet G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-repair-20260921\artifacts\project-service\bin\UnityResDB.ProjectService.Poc\Release\net10.0\win-x64\UnityResDB.ProjectService.Poc.dll focused-fast-production-progress-repair --project-root G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-repair-20260921\work\synthetic-project --run-id task052-repair-20260921`.
  Result: `2/2 PASS`:
  - `worker_live_wait_preserves_active_claim`
  - `fast_live_progress_is_monotonic_and_source_bounded`
- Original errors: 无.
- Cleanup: validation workspace outcome `removed`; evidence publication error
  `无`; no validation child process was retained. Durable result evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-repair-20260921/result.json`.
- NOT RUN / NOT AUTHORIZED: no broader focused suite or full regression; no
  Sidecar publish/build or distribution verification; no Unity, MCP, Runtime
  deployment/replacement, FixtureProject operation, representative/private
  source read, real Full Rebuild, performance claim, Git stage/commit/push, or
  AIServer Memory/Wiki.
- Remaining risks: the repair proves only the original legacy regression and
  its immediate Fast progress neighbor against this source snapshot. Runtime
  packaging/installation and an actual user-triggered Fast rebuild remain
  deferred to separately authorized stages.
- `next_handoff`: read-only Verifier reviews the frozen Attempt 2 files,
  command-identity gate, append-only Result, and named evidence without rerun.

Completed: the single Attempt 1 regression is repaired and the bounded source
recheck is stable at `2/2 PASS`.
Next actor: Verifier

## Verifier Result: frozen source review (2026-09-21)

- Functional verdict: `FAIL`; evidence status: `COMPLETE` for the source-bound
  review, with Runtime/Unity acceptance `DEFERRED`.
- Reviewed source snapshot SHA-256:
  `bc813e030430205e0274ac28057a667b962222492784e6dcd813dbb0be414107`,
  matching Coder Attempt 2. Its durable result reports `success`, `2/2 PASS`,
  `cleanup_outcome=removed`, and no original error. Attempt 1's Release build,
  Fast selector `7/7 PASS`, and adjacent `5/6 FAIL` remain historical evidence.
- The Attempt 1 `worker_live_wait_preserves_active_claim` finding is closed:
  Fast progress is source-bound while legacy `full_index` preserves external
  phase `reconciling`.
- `[BLOCKER]` A persisted Fast handoff with no result throws
  `index_worker_recovery_pending` before the protective catch in
  `FastFullRebuildProduction.cs`. Pre-launch roots/profile/settings/handoff
  work is likewise outside that catch. `ProductionProjectServiceHost` awaits
  the faulted task without converting it to terminal evidence. A restart can
  repeatedly leave the claim without a Fast result/lifecycle/ack.
- `[BLOCKER]` Fast terminal recovery checks handoff/result/configuration but
  does not rebind the durable lifecycle Worker launch identity or compare the
  actual active generation/candidate status to the recovered result. A stale
  or mismatched result can retire the claim and publish an ack against
  inconsistent lifecycle or publication state.
- `[BLOCKER]` A Fast `blocked` outcome becomes `failed` in
  `CompleteActiveFastIndex`; the lifecycle schema cannot represent `blocked`,
  and the production status similarly collapses it. Cleanup, evidence, or
  termination uncertainty therefore loses its distinct frozen terminal
  meaning across result/status/lifecycle/timing/ack.
- Verified portions: Project Control emits `fast_full_rebuild_v1`; canonical
  handoff and `fast-worker` dispatch are distinct from request-v3; no silent
  legacy fallback was found; the Sidecar source/project-reference graph includes
  the Fast entry. These do not close the three terminal/recovery blockers.
- `NOT RUN`: Sidecar publish/distribution, Runtime deployment, Unity/MCP,
  FixtureProject, representative/private resources, real Full Rebuild,
  performance acceptance, full regression, or Git mutation. Verifier did not
  edit implementation, task card, or evidence, and did not rerun build/tests.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize one
  bounded repair of the three terminal/recovery findings and immediate
  regressions`; gate=`no Runtime deployment or user-facing Fast acceptance
  until the blockers close`; dispatch_status=`awaiting_repair_decision`.

Completed: TASK-052 frozen source review found three production terminal and
recovery blockers; original Attempt 1 progress regression is closed.
Next actor: User/Planner
Next action: decide repair, deferral, or risk acceptance before any new Coder
attempt; do not dispatch automatically.

## Coder Result: bounded terminal repair attempt 3 (2026-09-21)

- Profile: `resdb.coder.deep`; User-authorized single attempt for the three
  frozen Verifier blockers.
- Functional verdict: `FAIL`; evidence status: `PARTIAL`. No Attempt 4 or
  correction/retry was performed after the behavioral failure.
- Attempted repair:
  - persisted Fast handoff with no result recovers the original live launch or
    writes a distinct blocked result after the launch is known not to be live;
    a candidate already active without a result remains fail-closed;
  - pre-handoff task faults are routed to a service terminal failure, while
    Fast recovered results rebind claim/lifecycle Worker launch identity and
    active generation/candidate status before acknowledgement;
  - Fast `blocked` is represented distinctly in result, external status,
    lifecycle, service timing, and ack, with legacy disposition restricted.
- Changed files owned by Attempt 3 (all remain unstaged):
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `docs/tasks/TASK-052-fast-production-activation.md` (this append-only Result).
- Source snapshot SHA-256 before validation:
  `a145506b1de53f814a974954bdc1f6a8d6f2c6e4861b2fda37dcae7d41be84ec`.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-terminal-repair -HardTimeoutSeconds 600 -RunId task052-terminal-repair-20260921`
  exited `1` after `31,252 ms`.
- One locked restore stage:
  `dotnet restore G:\RiceProgram\UnityResDB-clean\Packages\com.rice.unity-resdb\Tools~\project-service-poc\src\UnityResDB.ProjectService.Poc\UnityResDB.ProjectService.Poc.csproj --runtime win-x64 --configfile G:\RiceProgram\UnityResDB-clean\Packages\com.rice.unity-resdb\Tools~\project-service-poc\NuGet.config --locked-mode --disable-parallel -p:RestoreFallbackFolders= -p:RestoreAdditionalProjectFallbackFolders= -p:ResDBValidationHarness=true -p:BuildInParallel=false -p:ProjectServiceArtifactsRoot=G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-terminal-repair-20260921\artifacts`;
  exit `0`.
- One serial build stage:
  `dotnet build G:\RiceProgram\UnityResDB-clean\Packages\com.rice.unity-resdb\Tools~\project-service-poc\src\UnityResDB.ProjectService.Poc\UnityResDB.ProjectService.Poc.csproj --configuration Release --runtime win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBValidationHarness=true -p:ProjectServiceArtifactsRoot=G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-terminal-repair-20260921\artifacts`;
  exit `0`, `0 warnings`, `0 errors`.
- One focused selector stage:
  `dotnet G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-terminal-repair-20260921\artifacts\project-service\bin\UnityResDB.ProjectService.Poc\Release\net10.0\win-x64\UnityResDB.ProjectService.Poc.dll focused-fast-terminal-repair --project-root G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\runs\project-service\task052-terminal-repair-20260921\work\synthetic-project --run-id task052-terminal-repair-20260921`;
  exit `1`, `1/4 PASS`. The subsequent adjacent
  `focused-fast-production-activation` suite was `NOT RUN`.
- Original errors:
  - `fast_persisted_handoff_without_result_blocks_once:
    ProjectServiceContractException: Recovered Fast result disagrees with the
    active immutable generation.`
  - `fast_prelaunch_failure_closes_claim: InvalidOperationException:
    Pre-handoff exception left an unretired active claim.`
  - `fast_terminal_states_and_legacy_remain_distinct:
    ProjectServiceContractException: Recovered Fast result disagrees with the
    active immutable generation.`
- Read-only failure diagnosis: the recovery guard compares absent active
  generation (`null`) against the Fast result's canonical empty string (`""`),
  rejecting an otherwise empty non-published active state. The second fixture
  has a compound assertion; the exact failing term remains undetermined.
  Additionally, the repair runner eagerly evaluated all four fixtures before
  deciding whether to run its adjacent suite, contrary to the intended
  first-behavior-failure stop. The three recorded failures came from this
  single selector invocation, not from retries.
- Cleanup: owned validation workspace `removed`; evidence error `无`;
  no validation child process retained. Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-terminal-repair-20260921/result.json`.
  Scoped `git diff --check` passed (line-ending conversion warnings only).
- NOT RUN / NOT AUTHORIZED: no corrected selector, no adjacent suite, no wider
  regression; no Sidecar publish/distribution, Runtime deployment, Unity/MCP,
  FixtureProject operation, representative/private source read, real Full
  Rebuild, performance acceptance, Git stage/commit/push, AIServer, or cleanup
  of unrelated dirty state.
- Remaining risks: all three Verifier blockers remain open pending a separately
  authorized corrected attempt. The source is compile-clean but its terminal
  convergence is not accepted; an actual Fast command must not be deployed.
- `next_handoff`: Planner/User decides whether to authorize a new bounded
  correction covering the null/empty comparison, the pre-handoff fixture
  failure, strict first-failure selector behavior, and then the original three
  terminal/recovery findings and adjacent regressions.

Completed: Attempt 3 stopped at its first validation invocation with
`PARTIAL / FAIL`; no source-level acceptance or Verifier handoff.
Next actor: Planner

## Runtime Deploy Result: supported publish and activation (2026-09-21)

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the authorized
  task-local Runtime publish/install and identity verification.
- Gate A: `PASS`. The prior bounded admission check found zero target-bound
  Unity, Sidecar, or dotnet processes and all three relevant locks exclusively
  openable. The single follow-up read of `service-owner.json` reported
  `leaseState="stopped"`; no live owner was present.
- Exact supported invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\resdb-mcp\scripts\Publish.ps1 -ProjectRoot 'G:\RiceProgram\UnityResDB-clean\FixtureProject'`;
  invoked exactly once, exit `0`, without `-Offline`.
- Accepted source snapshot SHA-256:
  `fe38fe37a7b9d3e724d5b048895287fd21a7e4d6ba446fd5196063ce886b8934`.
- Activated package/server identity: `0.3.0-preview.1`; active-pointer schema
  `1`; Runtime manifest schema `1`; RID `win-x64`; selected Runtime directory
  `sidecar-c4/win-x64`; entry point `UnityResDB.Sidecar.exe`.
- Runtime manifest SHA-256:
  `8c628fa7229ff10f37ef11e372dba1657b4c35ea7ab10acb7c2de9be19b4e96a`.
  The active pointer matches the actual manifest digest. All `244/244`
  manifest entries exist within the selected Runtime directory and match both
  declared length and SHA-256. Exactly one `UnityResDB.Sidecar.exe` exists.
- Key published identities:
  - `UnityResDB.Sidecar.exe`:
    `35de3cb32f692aa4e3303f2a5d8111c80e2334349097219e79d87dc7d63c1700`;
  - `UnityResDB.Sidecar.dll`:
    `095780fcca6f71af30d3d6aee4eebbeaaebc2ab24b4b8df122aeeff501221ca0`;
  - `UnityResDB.ProjectService.Poc.dll`:
    `0b31a3e41d831ef618c163a4e9aab26870698e0fa60d85627530a86af32d6382`;
  - `UnityResDB.StableReader.Poc.dll`:
    `8487581af3d9f1fe0233f05cb8f5666fa32ab79384790d8b16474012b6a8dfa0`;
  - `UnityResDB.UnityYamlProvider.Poc.dll`:
    `4cb84d459d05e22629d4d3f29bc7f29b11cb1735d905b04c38b9f9cc3e61200e`;
  - `UnityResDB.FactAggregator.Poc.dll`:
    `edffb7261f2139e91440fd2302fca141abbabbbfc4a41183b3eda389537883ae`.
- Production payload verification: Project Service, Stable Reader, Unity YAML
  Provider, and Fact Aggregator assemblies are each present exactly once. No
  test, Harness, or fixture artifact occurs in the manifest, and the Sidecar
  deps file contains no such dependency reference.
- Fast source-to-published binding: Sidecar source dispatches `fast-worker` to
  `RunFastWorkerAsync`, which delegates to
  `ProjectServiceRuntime.RunFastWorkerAsync`. The published Sidecar assembly
  contains both dispatch markers. The published Project Service assembly
  contains `fast-worker`, `fast_full_rebuild_v1`,
  `FastFullRebuildWorkerProcess`, and `ProductionFastFullRebuildJob`, matching
  the accepted source entry and implementation identities.
- Publisher-owned generated roots changed by the supported flow:
  `FixtureProject/Library/ResDB/toolchain/packages`,
  `FixtureProject/Library/ResDB/artifacts/online`, and
  `FixtureProject/Library/ResDB/runtime`. No implementation source was edited.
- Original errors: 无.
- Cleanup/process outcome: no manual cleanup was required. The post-publish
  bounded process check found zero target-bound Unity, Sidecar, or dotnet
  processes; the publish did not leave a long-lived service or Worker.
- `NOT RUN / NOT AUTHORIZED`: no Unity start/reconnect, Unity MCP, Project
  Service, Worker, Index, Full Rebuild, representative/private resource read,
  runtime executable probe beyond the publisher-owned distribution check,
  performance acceptance, Git stage/commit/push, AIServer, or unrelated
  cleanup.
- Remaining risks: Unity compilation and the user-triggered FixtureProject Fast
  acceptance are still unobserved. Real Full Rebuild behavior and representative
  performance remain separate acceptance stages; this deploy PASS does not
  claim either result.
- `next_handoff`: owner=`User`; action=`open FixtureProject and wait for Unity
  compilation`; gate=`do not trigger Full Rebuild until the separately
  authorized Verifier acceptance stage`.

Completed: the accepted Fast production source was published and activated as
the current FixtureProject Runtime with complete manifest and dispatch binding
evidence.
Next actor: User
Next action: open FixtureProject and wait for Unity compilation; do not trigger
Full Rebuild until the separately authorized Verifier acceptance stage.

## Verifier Admission: FixtureProject Runtime acceptance (2026-09-22)

- Functional verdict: `BLOCKED`; evidence status: `PARTIAL`.
- Exact-path read-only checks pass for the current FixtureProject binding:
  Runtime pointer matches the installed `sidecar-c4/win-x64` manifest digest;
  Project Service is idle with `worker_phase=complete`, `first_full_complete=true`,
  `11/11` processed/total, matching project and instance identity, and no active
  claim. Unity Editor, the project MCP process, the project bridge, and the
  project Service are responsive. Existing worker locks are present but no active
  job owns them.
- Unity compilation was reported complete by User. No source resource was read,
  no Full Rebuild was clicked, and no process or configuration was changed.
- Admission remains blocked/inconclusive because the existing
  `mcp__unity_resdb__resdb_status` bridge returned `Transport closed`. Verifier
  did not repeat the probe, reconnect, create an endpoint, or switch projects.
  MCP version remains advisory and is not the cause of a product verdict.
- `NOT RUN`: Fast command click, FixtureProject Fast Worker, Project Control
  terminal acceptance, resource scan, Runtime replacement, representative
  project, performance, Git, and AIServer operations.
- `next_handoff`: owner=`User/Planner`; action=`restore the existing
  unity_resdb query bridge for FixtureProject, then request one bounded admission
  recheck`; gate=`do not click Full Rebuild while the bridge is transport-closed`;
  dispatch_status=`awaiting_bridge_recovery`.

Completed: read-only FixtureProject Runtime admission; filesystem and process
binding passed, but the existing query bridge transport is closed.
Next actor: User/Planner
Next action: restore the existing bridge and notify Planner; no Full Rebuild yet.

## Verifier Admission Recheck: restored FixtureProject bridge (2026-09-22)

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the bounded
  pre-run admission only.
- Unity MCP exposes exactly one connected `FixtureProject` instance and its
  project root matches the task checkout. The Editor is idle, not compiling,
  not reloading, not importing assets, and reports `ready_for_tools=true`.
- The bounded pre-run Console Error query returned zero entries.
- The existing project-local `unity_resdb` bridge recovered without endpoint,
  configuration, Runtime, or package changes. Its single read-only
  `resdb_status` call returned `available=true`, `analysis_complete=true`,
  `freshness=fresh`, `candidate_status=valid_complete`, and no unavailable
  reason.
- Existing state remains the prior small Fixture baseline. This recheck did not
  click `Full Rebuild`, launch a Worker, enumerate or read source resources,
  replace Runtime files, run tests, or perform Git operations.
- MCP package version remains advisory and is not a ResDB product gate.
- `next_handoff`: owner=`User`; action=`manually click Project Control Full
  Rebuild exactly once, then notify Planner`; gate=`do not click again or start
  another project run while the single Fixture acceptance is observed`;
  dispatch_status=`awaiting_single_user_action`.

Completed: restored-bridge read-only admission for the small FixtureProject
Fast Runtime acceptance.
Next actor: User
Next action: click Project Control `Full Rebuild` exactly once and report that
the click was made; do not repeat it.

## Verifier Runtime Acceptance: single FixtureProject Fast run (2026-09-22)

- Functional verdict: `FAIL`; evidence status: `COMPLETE` for the single
  authorized small FixtureProject attempt.
- The User clicked Project Control `Full Rebuild` exactly once. The durable ack
  proves the distinct command `fast_full_rebuild_v1`; no legacy `full_index`
  fallback was observed.
- The command failed before Fast Worker handoff with
  `fast_full_rebuild_prelaunch_failure`. Its lifecycle is terminal `failed`,
  successful Worker launches are `0`, maximum concurrent Workers are `0`, and
  no generation was published by this command.
- The prior active generation remained valid. Project Service returned to
  `idle` / `complete`, the external claim retired, and the bounded Console
  Error query remained at zero. The temporarily unavailable query plane during
  the run did not replace or corrupt the prior generation.
- Frozen-source diagnosis identifies the production mismatch: project
  configuration stores excludes as glob patterns (the Fixture configuration
  uses `**/AIWork/**`), while `ProductionFastFullRebuildJob` passes those values
  directly into `SourceEpochWorkerFastHandoff.Create`. Source Epoch freezes
  excludes as canonical path prefixes and rejects any exclude not contained by
  a configured root such as `Assets`. The glob therefore fails before the
  handoff file is written. Existing generated fixtures did not exercise this
  real configured-glob boundary.
- The selected installed Runtime remains the previously verified task-local
  publish; the failure is not explained by MCP version, endpoint selection, or
  an unselected Runtime directory.
- Adjacent observation: after the terminal Fast failure, the Project Service
  later exited with code `1` and the supervisor restarted it. Evidence does not
  independently prove that this later exit shares the same exception, so it
  must be re-observed after the primary repair rather than assigned a cause.
- `NOT RUN`: no retry, second click, representative project, performance claim,
  additional resource scan, Runtime replacement, source edit, build/test, Git,
  or AIServer operation.
- `next_handoff`: owner=`User/Planner`; action=`authorize one bounded TASK-052
  repair that reconciles configured glob excludes with Source Epoch frozen
  scope, adds a production-shaped fixture, and verifies the adjacent service
  stability boundary`; gate=`do not republish Runtime or click Full Rebuild
  again until source repair and read-only review pass`;
  dispatch_status=`awaiting_repair_authorization`.

Completed: one authorized FixtureProject Fast production attempt and bounded
failure diagnosis.
Next actor: User/Planner
Next action: decide whether to authorize the bounded TASK-052 repair; do not
retry the Unity command on the current Runtime.

## Coder Result: configured-glob binding repair attempt (2026-09-22)

- Functional verdict: `PARTIAL`; evidence status: `FAIL`. The single authorized
  validation invocation stopped at its first behavior failure. No correction,
  retry, second selector invocation, or follow-on attempt was performed.
- Branch: `codex/resdb-development`; reviewed HEAD:
  `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Attempt/run id: `task052-glob-repair-20260922`.
- Source snapshot SHA-256:
  `307e8c77654e1913770f80657fa4fa1207d846d6e0fc0020fe1fd7e2a30404df`.
- Repair implemented:
  - the Fast handoff retains every configured exclude rule, including
    `**/AIWork/**`, for `ProductionExcludeMatcher`, Inventory, and Watcher;
  - Source Epoch binding now derives only concrete, no-wildcard excludes that
    are contained by a configured logical root;
  - the complete configured exclude set remains frozen by configuration and
    scope digests, so deriving the kernel prefix set does not discard the
    production exclusion contract or enlarge the scanned resource scope;
  - the production-shaped fixture now uses `roots=["Assets"]`,
    `excludes=["**/AIWork/**"]`, one included source and one excluded AIWork
    source, and checks the Fast handoff/result and absence of legacy request-v3
    evidence.
- Files changed by this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastProductionActivationContractTests.cs`;
  - this append-only Result in
    `docs/tasks/TASK-052-fast-production-activation.md`.
- Exact bounded runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-production-activation -HardTimeoutSeconds 600 -RunId task052-glob-repair-20260922`;
  exit `1`, elapsed `37,183 ms`.
- Locked restore: `PASS`, exit `0`.
- Serial Release/win-x64 `--no-restore` build: `PASS`, exit `0`,
  `0 warnings / 0 errors`, elapsed `17.24 s`.
- Focused selector: `FAIL`, `6/7 PASS`, exit `1`. The modified production
  fixture crossed the original configured-glob pre-handoff boundary and
  produced a published Fast result. Its added direct recovery assertion then
  failed because direct `ProductionFastFullRebuildJob` invocation does not
  create the service-layer lifecycle receipt required by
  `ReadRecoveredResult`.
- Original error:
  `production_fast_process_dispatches_without_request_v3: ProjectServiceContractException: Recovered Fast result has no durable lifecycle receipt.`
- Failure classification: fixture orchestration error after Fast publication;
  it is not a repeat of the runtime `source_epoch_fast_handoff_invalid`
  configured-glob failure. Because the attempt is immutable and retries are
  forbidden, the production source repair remains unaccepted despite this
  narrower observation.
- Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-glob-repair-20260922/result.json`;
  status=`failure`, cleanup outcome=`removed`, cleanup error=`none`. The owned
  run root is absent. Scoped `git diff --check` passed with only the existing
  line-ending conversion warning.
- `NOT RUN / NOT AUTHORIZED`: no corrected fixture or Attempt 2; no additional
  selector, broader suite, full regression, Unity, Unity MCP, Runtime publish
  or replacement, FixtureProject command, representative/private source read,
  Full Rebuild, performance acceptance, Git stage/commit/push, AIServer, or
  unrelated cleanup.
- Remaining risks: the configured-glob source change is compile-clean but has
  no passing focused receipt. The service-loop stability observation remains a
  runtime acceptance item; this attempt does not attribute the prior service
  exit or claim it closed.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize a
  new bounded attempt that removes the invalid direct recovery assertion (or
  supplies the service lifecycle through the existing adapter harness) and
  reruns the same focused selector once`; gate=`do not republish Runtime or
  click Full Rebuild until a stable PASS and read-only Verifier review`;
  dispatch_status=`awaiting_user_decision`.

Completed: bounded configured-glob repair implementation and one immutable
validation attempt, stopped at the first fixture orchestration failure.
Next actor: User/Planner
Next action: decide whether to authorize a fresh bounded correction attempt.

## Coder Result: configured-glob fixture correction attempt 2 (2026-09-22)

- Functional verdict: `PARTIAL`; evidence status: `FAIL`. This is a new
  immutable attempt. It stopped after the single focused validation invocation;
  no retry, assertion rewrite, diagnostic rerun, or Attempt 3 was performed.
- Branch: `codex/resdb-development`; reviewed HEAD:
  `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Attempt/run id: `task052-glob-repair-attempt2-20260922`.
- Source snapshot SHA-256:
  `e0d62f03a28ee3fd41eff65d42ba4da7cced3c158a42d840323a1ae440feecbd`.
- Authorized correction: removed only the direct
  `ProductionFastFullRebuildJob.ReadRecoveredResult` assertion from the
  production-shaped fixture. A direct job invocation does not own the service
  adapter lifecycle receipt, so the assertion crossed a layer boundary. The
  production glob/Source Epoch implementation and the fixture's roots,
  configured glob, Fast publication, exclusion, frozen-binding, receipt, and
  no-legacy-fallback assertions were otherwise unchanged.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-production-activation -HardTimeoutSeconds 600 -RunId task052-glob-repair-attempt2-20260922`;
  exit `1`, elapsed `26,590 ms`.
- Locked restore: `PASS`, exit `0`.
- Serial Release/win-x64 `--no-restore` build: `PASS`, exit `0`,
  `0 warnings / 0 errors`, elapsed `14.52 s`.
- Focused selector: `FAIL`, `6/7 PASS`, exit `1`. The production-shaped
  fixture again crossed the original configured-glob pre-handoff boundary and
  reached its post-run assertion. The remaining compound assertion failed.
- Original error:
  `production_fast_process_dispatches_without_request_v3: InvalidOperationException: Production Fast configured-glob dispatch changed scope, included excluded work, fell back to request-v3, or omitted terminal evidence.`
- Diagnostic limit: the assertion combines published/persisted equality,
  record counts, roots, configured glob retention, derived kernel-prefix
  binding, Fast evidence paths, receipt, and legacy absence. The immutable
  result contains no per-term actual values, so this attempt cannot reliably
  identify the failing sub-condition. No cause is assigned by inference.
- Adjacent coverage in the same selector: the four existing Fast integration
  fixtures and two other activation fixtures passed (`6/7` overall). Those
  fixtures retain prior-generation, terminal, candidate cleanup, session,
  Watcher, Writer, capacity, and route closure checks. A deployed service
  process remaining live after the command is still a separate runtime
  acceptance boundary and is not claimed by these direct-job fixtures.
- Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-glob-repair-attempt2-20260922/result.json`;
  status=`failure`, cleanup outcome=`removed`, cleanup error=`none`. The owned
  run root is absent; staging remains empty.
- `NOT RUN / NOT AUTHORIZED`: no diagnostic selector or corrected assertion,
  no Attempt 3, wider suite, full regression, Unity, Unity MCP, Runtime
  publish/replacement, FixtureProject command, representative/private source
  read, Full Rebuild, performance acceptance, Git stage/commit/push, AIServer,
  or unrelated cleanup.
- Remaining risks: the configured-glob implementation remains compile-clean
  but is not accepted. The failing post-run property is unknown, and the prior
  service exit remains un-attributed until a deployed acceptance is permitted.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize a
  fresh bounded Attempt 3 that first replaces the compound fixture assertion
  with independent evidence-bearing assertions, then runs the same focused
  selector once`; gate=`do not send to Verifier, republish Runtime, or click
  Full Rebuild until the focused selector passes`; dispatch_status=`awaiting_user_decision`.

Completed: Attempt 2 fixture-layer correction and one bounded validation run,
stopped at the first remaining post-run assertion failure.
Next actor: User/Planner
Next action: decide whether to authorize an evidence-bearing Attempt 3.

## Coder Result: configured-glob evidence attempt 3 (2026-09-22)

- Functional verdict: `PARTIAL`; evidence status: `FAIL`. The single authorized
  validation invocation stopped at its first independent fixture assertion.
  No retry, diagnostic rerun, source correction, or Attempt 4 was performed.
- Branch: `codex/resdb-development`; reviewed HEAD:
  `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Attempt/run id: `task052-glob-repair-attempt3-20260922`.
- Source snapshot SHA-256:
  `3525d633c328f957e81e372fb14286d3379ec3f9be79b8603c3f060c7cf0fb78`.
- Attempt-only change: the production-shaped fixture's post-run compound
  assertion was replaced by independent direct-job assertions for publication,
  persisted result equality, job identity, processed/total counts, roots,
  configured glob retention, derived kernel prefix excludes, Fast handoff/result
  evidence, legacy request/result absence, and Source Epoch receipt. Messages
  contain only safe booleans, counts, and logical rule names; no absolute path
  or host identity is emitted. No service lifecycle requirement was added and
  the production implementation was unchanged from Attempt 1.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-production-activation -HardTimeoutSeconds 600 -RunId task052-glob-repair-attempt3-20260922`;
  exit `1`, elapsed `28,437 ms`.
- Locked restore: `PASS`, exit `0`.
- Serial Release/win-x64 `--no-restore` build: `PASS`, exit `0`,
  `0 warnings / 0 errors`, elapsed `15.83 s`.
- Focused selector: `FAIL`, `6/7 PASS`, exit `1`.
- Exact first failed sub-condition:
  `Production Fast configured-glob publication expected=true actual=false.`
  The fixture no longer fails during handoff creation, so the original raw-glob
  Source Epoch admission error did not recur. The direct Fast job nevertheless
  returned a non-published terminal result.
- Diagnostic limit: the first independent assertion records publication state
  but not the associated `Outcome` and `Reason`; the bounded runner removed its
  owned run root after retaining the original error. This immutable attempt
  therefore cannot safely identify why publication was false. No reason is
  inferred from the missing evidence.
- Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-glob-repair-attempt3-20260922/result.json`;
  status=`failure`, cleanup outcome=`removed`, cleanup error=`none`. The owned
  run root is absent and staging remains empty.
- Adjacent result: the other six focused fixtures passed, retaining existing
  Fast integration coverage for terminal closure, prior generation, cleanup,
  session resources, routes and activation identity. This does not replace the
  missing terminal reason for the configured-glob fixture or deployed service
  stability acceptance.
- `NOT RUN / NOT AUTHORIZED`: no result instrumentation or Attempt 4, no wider
  suite/full regression, Unity, Unity MCP, Runtime deploy/replacement,
  FixtureProject command, representative/private source read, Full Rebuild,
  performance acceptance, Git stage/commit/push, AIServer, or unrelated cleanup.
- Remaining risks: the production glob/Source Epoch change is compile-clean
  and crosses handoff admission, but its generated production run is not
  publishable for an unknown terminal reason. The prior deployed service exit
  remains un-attributed.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize a
  fresh bounded Attempt 4 that first adds Outcome/Reason to the publication
  assertion, then runs the same focused selector once; use that exact terminal
  reason to decide any source correction`; gate=`do not send to Verifier,
  republish Runtime, or click Full Rebuild`; dispatch_status=`awaiting_user_decision`.

Completed: Attempt 3 produced the first exact failing sub-condition and stopped
without retry.
Next actor: User/Planner
Next action: decide whether to authorize terminal Outcome/Reason capture in a
new bounded attempt.

## Coder Result: configured-glob terminal diagnostics attempt 4 (2026-09-22)

- Functional verdict: `PARTIAL`; evidence status: `FAIL`. This attempt changed
  only the first independent fixture assertion message and stopped after its
  single authorized validation invocation. No diagnosis expansion, source
  repair, retry, or Attempt 5 was performed.
- Branch: `codex/resdb-development`; reviewed HEAD:
  `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Attempt/run id: `task052-glob-repair-attempt4-20260922`.
- Source snapshot SHA-256:
  `bbb6014ee79b43887a5bcbedca2bcfbd0bf9b44f3c8297f285ef85b07eeef066`.
- Attempt-only change: when `result.Published` is false, the fixture now emits
  safe `Outcome`, `Reason`, `Published`, `Recovered`, and active-generation
  equality values. The assertion condition remains `result.Published`; no
  production implementation or other fixture semantics changed.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-production-activation -HardTimeoutSeconds 600 -RunId task052-glob-repair-attempt4-20260922`;
  exit `1`, elapsed `37,212 ms`.
- Locked restore: `PASS`, exit `0`.
- Serial Release/win-x64 `--no-restore` build: `PASS`, exit `0`,
  `0 warnings / 0 errors`, elapsed `18.63 s`.
- Focused selector: `FAIL`, `6/7 PASS`, exit `1`.
- Exact first failed assertion and terminal values:
  `publication expected=true actual=False; outcome=blocked; reason=fast_full_rebuild_launch_failure; recovered=False; active_generation_equal=True`.
- Interpretation bounded by evidence: the original configured glob no longer
  fails Fast handoff creation. The direct job then reaches the Worker
  launch/child-execution boundary and returns its generic launch-failure
  blocked result without changing the active generation. The retained result
  does not contain the caught child exception or a narrower launch code, so
  this attempt does not attribute whether process start, child validation,
  child exit, or result observation failed.
- Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-glob-repair-attempt4-20260922/result.json`;
  status=`failure`, cleanup outcome=`removed`, cleanup error=`none`. The owned
  run root is absent and staging remains empty.
- Adjacent result: the other six focused fixtures passed. Their terminal,
  prior-generation, cleanup, session-resource, route and activation checks do
  not identify the configured-glob child failure and do not prove deployed
  service stability.
- `NOT RUN / NOT AUTHORIZED`: no child-process instrumentation or inspection,
  no Attempt 5, wider suite/full regression, Unity, Unity MCP, Runtime deploy
  or replacement, FixtureProject command, representative/private source read,
  Full Rebuild, performance acceptance, Git stage/commit/push, AIServer, or
  unrelated cleanup.
- Remaining risks: configured-glob admission is repaired, but the generated
  production-shaped command remains blocked at an undifferentiated launch
  boundary. The production repair is not accepted and the previous deployed
  service exit remains un-attributed.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize a
  narrow Attempt 5 that preserves a safe child/launcher failure code or
  exercises the same handoff in-process to identify the launch boundary before
  any repair`; gate=`do not send to Verifier, republish Runtime, or click Full
  Rebuild`; dispatch_status=`awaiting_user_decision`.

Completed: Attempt 4 captured the exact Fast terminal outcome and stopped
without source repair or retry.
Next actor: User/Planner
Next action: decide whether to authorize bounded Worker launch diagnostics.

## Coder Result: outer-project configured-glob attempt 5 (2026-09-22)

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the bounded
  source/fixture repair and focused activation scope.
- Branch: `codex/resdb-development`; reviewed HEAD:
  `e745fff0cbb554e3f35775d7982af5ad60662c15`; staging is empty.
- Attempt/run id: `task052-glob-repair-attempt5-20260922`.
- Source snapshot SHA-256:
  `bf148926069e74a21a307b6a38640517725edd9a8523cb257fa4148267fd41c9`.
- Attempt 5 fixture correction:
  - removed the Attempt 1 nested Unity project and second `ProjectServicePaths`;
  - reused the focused runner's existing synthetic Unity project and paths,
    matching the historically accepted child-launch environment;
  - retained the real `ProductionFastFullRebuildJob` process launcher (no
    in-process substitution);
  - generated one included `Assets` code target and one
    `Assets/AIWork` excluded target under fixture-owned directories;
  - seeded a prior immutable generation and asserted its database remained
    readable and byte-identical after the Fast publication;
  - asserted roots=`Assets`, original configured excludes=`**/AIWork/**`,
    configuration/scope digest binding, an empty valid Source Epoch concrete
    prefix set, exactly the included logical source in the published database,
    absence of the AIWork source, matching Fast handoff/result/receipt,
    matching generation transition, and no request-v3/result-v3 fallback;
  - removed both fixture-owned Assets directories in `finally` and asserted
    they were absent. No shared Assets directory or unrelated state was
    cleaned.
- Production repair retained from Attempt 1: all configured exclude rules stay
  in the Fast handoff for the production glob matcher, Inventory, and Watcher;
  Source Epoch receives only canonical no-wildcard root-contained path prefixes.
  The complete configured excludes remain bound by configuration and scope
  digests.
- Files in the accepted repair scope:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastProductionActivationContractTests.cs`;
  - this append-only Result in
    `docs/tasks/TASK-052-fast-production-activation.md`.
- Exact runner invocation:
  `& .\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1 -Selector focused-fast-production-activation -HardTimeoutSeconds 600 -RunId task052-glob-repair-attempt5-20260922`;
  exit `0`, elapsed `28,610 ms`.
- Locked restore: `PASS`, exit `0`.
- Serial Release/win-x64 `--no-restore` build: `PASS`, exit `0`,
  `0 warnings / 0 errors`, elapsed `15.36 s`.
- Focused selector: `PASS`, `7/7`. This includes the four adjacent Fast
  integration fixtures and all three production activation fixtures.
- Attempt 4 diagnosis resolved: the generic launch failure was caused by the
  newly introduced nested fixture environment. Reusing the prior accepted
  project/path environment completed the same real child launcher and Fast
  publication with configured glob exclusion. No launcher or production
  dispatch change was required.
- Original error: `none`.
- Durable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-glob-repair-attempt5-20260922/result.json`;
  status=`success`, cleanup outcome=`removed`, cleanup error=`none`, retained
  log=`Focused Fast production activation fixtures: 7/7`. The owned run root is
  absent. Scoped `git diff --check` passed with only the existing line-ending
  conversion warning.
- `NOT RUN / NOT AUTHORIZED`: no other selector or full regression, Unity,
  Unity MCP, Runtime publish/replacement, FixtureProject command,
  representative/private source read, Full Rebuild, performance acceptance,
  Git stage/commit/push, AIServer, or unrelated cleanup.
- Remaining risks: this PASS accepts the source repair and focused child-launch
  regression only. It does not prove the installed Runtime contains this
  snapshot, that the deployed Project Service stays live after a real command,
  or that FixtureProject Fast acceptance passes. Those remain post-review,
  separately authorized publish/runtime stages.
- `next_handoff`: owner=`read-only Verifier`; action=`review the exact Attempt 5
  source snapshot, glob-to-prefix separation, production-shaped child-launch
  fixture, 7/7 evidence and adjacent cleanup/generation assertions`;
  gate=`finding-only review before any Runtime publish or Unity command`;
  dispatch_status=`ready_for_verifier`.

Completed: configured-glob source repair and outer-project production-shaped
child-launch fixture passed the bounded focused activation suite.
Next actor: read-only Verifier
Next action: perform frozen-scope Attempt 5 review; do not deploy or run Unity.

## Verifier Result: configured-glob repair Attempt 5 (2026-09-22)

- Verdict: `PASS`; findings: none within the frozen Attempt 5 scope.
- Reviewed branch/HEAD: `codex/resdb-development` /
  `e745fff0cbb554e3f35775d7982af5ad60662c15`; staging was empty at review.
- Source snapshot binding:
  `bf148926069e74a21a307b6a38640517725edd9a8523cb257fa4148267fd41c9`.
- Immutable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task052-glob-repair-attempt5-20260922/result.json`;
  run=`task052-glob-repair-attempt5-20260922`, status=`success`,
  original_error=`none`, cleanup=`removed` with no cleanup error, and the
  owned run root absent.
- The production binding review passed: the complete configured exclude list
  remains in the Fast handoff and is consumed by `ProductionExcludeMatcher`,
  Inventory, and Watcher. `SourceEpochWorkerFastHandoff.CreateBindingInput`
  derives only canonical, non-wildcard prefixes that are contained by a
  configured logical root. The original glob therefore remains in the scope
  and configuration digests while the kernel receives a valid concrete-prefix
  binding; no glob was silently substituted into the kernel contract.
- The fixture review passed: it uses the existing focused synthetic project and
  real Fast child launcher, creates one included `Assets` code target and one
  excluded `Assets/AIWork` target with `roots=[Assets]` and
  `excludes=[**/AIWork/**]`, seeds a prior immutable generation, and verifies
  the included-only publication, excluded-source absence, handoff/result/
  receipt identity closure, generation transition, prior database readability,
  and absence of legacy request-v3/result-v3 evidence. Fixture-owned source
  directories are removed in `finally` and asserted absent.
- The bounded Coder evidence is internally consistent: one locked restore and
  one serial Release/win-x64 `--no-restore` build both passed with zero
  warnings/errors; `focused-fast-production-activation` passed `7/7`.
  No assertion weakening or in-process launcher substitution was found in the
  reviewed scope.
- `NOT RUN`: no restore/build/selector rerun; no Unity, Unity MCP, Runtime
  publish/replacement, FixtureProject command, Full Rebuild, representative or
  private resource read, performance acceptance, broader regression, Git
  stage/commit/push, or AIServer query.
- Remaining risks: this is source/focused evidence only. Installed Runtime
  contents, a live deployed Project Service, and real FixtureProject Fast
  acceptance remain separately authorized follow-up gates.
- `next_handoff`: owner=`Planner`; action=`record Attempt 5 finding-only PASS
  and decide whether to authorize the separately scoped Runtime/FixtureProject
  acceptance stage`; gate=`no Runtime publish or Unity command until that
  authorization`; dispatch_status=`awaiting_planner_disposition`.

Completed: read-only frozen review of configured-glob repair Attempt 5.
Next actor: Planner
Next action: record the finding-only PASS and maintain the Runtime/Unity
authorization boundary.

## Operational Acceptance: FixtureProject Fast Full Rebuild (2026-09-24)

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the one
  user-authorized FixtureProject run. TASK-052 is closed for Fast production
  activation and small-project runtime acceptance; the product performance
  target is not claimed by this result.
- The User clicked Project Control `Full Rebuild` exactly once. The durable
  ack records the distinct `fast_full_rebuild_v1` command with disposition
  `published`, no error code/message, and no legacy `full_index` fallback.
- Fast result: schema `fast_full_rebuild_result_v1`, outcome `converged`,
  `published=true`, candidate `valid_complete`, processed/total `11/11`,
  identity/fact count `11/21`, Worker elapsed `971 ms`, and one active
  generation transition. The matching lifecycle is terminal `published`,
  successful Worker launches `1`, maximum concurrency `1`, duplicate launch
  rejected `false`, and claim retirement eligible.
- Identity closure is present across the Fast handoff, result, lifecycle,
  receipt, timing, command and ack for the same command/job/Worker launch.
  The Service returned to `idle` with `worker_phase=complete`, `11/11`
  processed, `dirty=false`, `paused=false`, and an empty `last_error`.
  Query status is fresh with `11` assets, `21` facts, and queue depth `0`;
  the bounded Console Error check remained `0`.
- Generation note: the Fast result, receipt and lifecycle publish generation
  is `8936c329-af1d-4789-b546-990efe16c6f3`. A later internal automatic
  reconcile/successor advanced the stable active pointer to
  `539a7277-d237-4bae-84c6-a5652a1c56ca`; that generation is independently
  `valid_complete`, has the same logical content digest, and is readable by
  the query plane. This is recorded as a legitimate successor, not as proof
  that the hand-click directly produced the later pointer, and no rerun is
  justified.
- No second click, retry, legacy route, resource scan, Runtime replacement,
  sidecar cleanup, Unity/MCP reconfiguration, or Git operation was performed.
  No performance threshold, representative-project result, full regression,
  or external resource claim is made here.
- `next_handoff`: owner=`Planner`; action=`record TASK-052 DONE and proceed
  to the next bounded task`; gate=`do not repeat Full Rebuild solely because
  the active pointer was advanced by the documented automatic successor`;
  dispatch_status=`completed`.

Completed: one authorized FixtureProject Fast Full Rebuild acceptance with
explicit successor-pointer caveat.
Next actor: Planner
Next action: close TASK-052 and align the next task.
