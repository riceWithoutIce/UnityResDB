# TASK-044: Worker terminal convergence

## Status

DONE

- Parent task: `TASK-043`
- Final actor: `resdb.verifier.deep`
- Final writer: `planner`

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: cross-process lifecycle, recovery, status publication, and
  duplicate-launch behavior require deep reasoning and source-bound focused
  regression.

## Objective

Correct the Project Service lifecycle so a launched Worker that is still alive
and publishing fresh heartbeat/status evidence remains an active in-progress
job, rather than being prematurely converted to
`index_worker_result_missing_after_launch`. Preserve fail-closed recovery when
the Worker has exited or its evidence is stale/malformed, and converge exactly
once when a valid terminal result later appears.

This task addresses the failure observed during TASK-043's first ZT Client
Full Index. It is a source and focused-contract-test task; it does not reuse,
repair, or clean the live ZT Client run as implementation evidence.

## Scope

- Project Service external index lifecycle and status publication, primarily
  `ExternalControlAdapter.cs` and its direct lifecycle/process-observation
  dependencies.
- Existing durable lifecycle receipt, Worker request/status/result identity,
  process-start identity, claim, ack, and recovery helpers.
- Focused deterministic contract fixtures and selector dispatch for Worker
  terminal convergence.
- Adjacent existing lifecycle/host focused checks needed to detect regressions.

## Constraints

- Coder is the only source writer. Verifier is strictly read-only after a
  stable Coder Result.
- Do not modify or clean the live `F:\work\ZT\Client` claim, owner, staging,
  process, Runtime, or evidence state. Do not stop its Service or Worker.
- Do not start Unity, Unity MCP, Unity CLI, BatchMode, Project Service, Worker,
  Parser, Sidecar, Full Rebuild, or any external-project operation.
- Do not read Assets, private Dataset data, large resources, or `.meta` files.
- Do not weaken identity, fail-closed, claim-retention, publication, or
  duplicate-launch assertions. Failed/cancelled/missing-result states must not
  publish a generation or retire a launched claim.
- A live Worker is considered in progress only when its process identity and
  fresh durable heartbeat/status bind to the lifecycle receipt. Stale,
  malformed, mismatched, or exited Worker evidence must remain recoverable and
  fail closed.
- Do not add polling threads, indefinite waits, synthetic terminal results, or
  a second Worker admission path.
- Do not perform Git, SVN, or other VCS operations. Commit/push are not part of
  this task.
- Preserve TASK-043's live-run evidence as historical failure evidence; do not
  rewrite it or declare that run successful after the source fix.

## Non-goals

- No optimization of source reading, parsing, Provider, Aggregator, or SQLite.
- No change to generation/publication schema or the one-Service/one-Worker
  ownership contract except for the required convergence semantics.
- No automatic cleanup or recovery of the currently live ZT Client run.
- No real-resource, Unity, MCP, Full Rebuild, or ten-minute performance rerun.

## Acceptance Criteria

- [ ] While the recorded Worker process is alive, process-start identity
      matches and heartbeat/status is fresh, a missing result keeps the job in
      an explicit in-progress state; Service status is not published as a
      terminal failure and the claim is not retired.
- [ ] If the Worker exits before a matching result appears, the Service
      publishes a recoverable fail-closed outcome with
      `index_worker_result_missing_after_launch`, preserves the claim and
      prior generation, and emits no ack, publication, or synthetic result.
- [ ] A valid late terminal result matching job, generation, WorkerLaunchId,
      request digest, lifecycle receipt, and process identity converges exactly
      once to the existing terminal path.
- [ ] Malformed, mismatched, stale, or identity-reused evidence remains
      fail-closed and cannot create a second launch or retire the claim.
- [ ] Service status, worker phase, lifecycle receipt, and claim state remain
      mutually coherent across active wait, Worker exit, result arrival, and
      Service restart/recovery.
- [ ] Existing lifecycle/host behavior and one-Service/one-Worker admission
      remain unchanged outside this finding.

## Gate Classification

- Functional hard gates: premature terminal failure while a valid Worker is
  alive, claim retirement or publication without a matching terminal result,
  duplicate launch, identity mismatch acceptance, or regression of existing
  recovery/fail-closed behavior.
- External prerequisites and scope: Unity/MCP and the current ZT Client live
  run are excluded from this source task.
- Evidence or operational warnings: full Unity/real-resource validation and
  TASK-043 timing rerun remain deferred until this task passes.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact Coder/Verifier command: `Run-Contract-Tests.ps1
  -Selector focused-worker-terminal-convergence -HardTimeoutSeconds 600`.
- The selector must run deterministic fixtures for live Worker wait, exited
  Worker missing result, late valid result, malformed/mismatched evidence,
  restart recovery, claim retention, and no duplicate launch.
- Build prerequisite: one locked affected-module restore if required, then one
  serial Release/win-x64 `--no-restore` build. Do not retry after a first
  failure.
- Adjacent regression suite: `focused-lifecycle` or the existing equivalent
  lifecycle selector, at most once.
- Expected duration: `<= 10 minutes`; if exceeded, stop the attempt and record
  `PARTIAL`.
- In-scope budget: one Coder implementation attempt and one read-only Verifier
  review/recheck; no automatic Attempt 2.

## Result

Coder appends changed files, focused build/test results, original errors,
source snapshot, and remaining risks. Verifier returns one immutable Verdict
covering only this lifecycle finding and adjacent regression. Preserve the
TASK-043 live-run evidence and do not claim real-resource Full Rebuild or
performance success from deterministic fixtures.

## Next

- Actor: Planner
- Action: record PASS/DONE and decide separately whether to close the TASK-043
  lifecycle finding or authorize live/production validation.
- Gate: TASK-044 frozen lifecycle scope accepted; TASK-043 live validation and
  performance remain separate.
- Dispatch status: `ready_for_planner`

## Coder Result - 2026-09-18 (attempt-1, build-blocked)

- `changed_files`:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `docs/tasks/TASK-044-worker-terminal-convergence.md` (append-only Result)
- `source_snapshot`: dirty workspace; per-file SHA-256 fingerprints are `ExternalControlAdapter.cs=37602395ED21B1F15C6CBA029877A711026513DA210B4A031564913D1DC9BD29`, `ExternalControlContractTests.cs=9CC1CF60D3D5860125081D174AEA176DE32EE6F37C7C9074808DDEFAB3653704`, `Program.cs=F3D149478B8A69E7D4EBE4CCCEA68833C2A557BAD48C31BF170C5DDA645C3EA7`, `Run-Contract-Tests.ps1=2E62E3E1F0B73DE7BCEB4A1CF167D89183354762AF9673463E146EBAB5C82036`.
- `commands`:
  - locked restore: `scripts/Restore.ps1 -ProjectRoot G:\RiceProgram\UnityResDB-clean\FixtureProject` -> exit `0`.
  - serial Release/win-x64 `dotnet build ... --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBValidationHarness=true` -> exit `1`.
- `test_count`: focused selector `0/6`, not run because the first build failed; adjacent `focused-lifecycle` not run.
- `original_error`: build stopped in existing `UnityResDB.UnityYamlProvider.Harness` with 42 errors, including missing `Rice.UnityResDB.StableReader`, `FileSignature`, `MetaFirstCoordinator`, `StableFileReader`, `AssetReadOutcome`, and `FileSeal` references. No retry was performed.
- `implementation`: live Worker convergence now requires matching process identity plus fresh durable status, preserves active wait, adopts a live launched claim after Service restart, and keeps exited/stale/mismatched evidence fail-closed. Added six deterministic fixture names and `focused-worker-terminal-convergence` dispatch.
- `NOT RUN`: focused selector, adjacent lifecycle selector, Unity/MCP/CLI/BatchMode/Project Service/Worker, live ZT Client operation, Full Rebuild, performance rerun, and Verifier review.
- `risks`: source compilation and focused behavior remain unverified because the locked build is blocked by the pre-existing Harness dependency boundary; the implementation snapshot must be reviewed and rebuilt in a fresh authorized attempt.
- `next_handoff`: `resdb.verifier.deep` only after a successful bounded rebuild; otherwise Planner must authorize a new Coder attempt to resolve the build prerequisite. `dispatch_status: pending_manual_relay`.

## Coder Result - 2026-09-18 (attempt-2, build-blocked)

- `attempt`: `2`; immutable scope was limited to correcting newly added deterministic fixture UUID literals to valid UUID v4 variant values. No assertion or production semantic changes were made.
- `changed_files`: `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs` plus this append-only task Result. Existing implementation snapshot remained unchanged.
- `source_snapshot`: `ExternalControlAdapter.cs=37602395ED21B1F15C6CBA029877A711026513DA210B4A031564913D1DC9BD29`, `ExternalControlContractTests.cs=F5D7767E4E839196FC69F4E09B1D8648E3C279D038B047FE61CB86C9AFE2BC18`, `Program.cs=F3D149478B8A69E7D4EBE4CCCEA68833C2A557BAD48C31BF170C5DDA645C3EA7`, `Run-Contract-Tests.ps1=2E62E3E1F0B73DE7BCEB4A1CF167D89183354762AF9673463E146EBAB5C82036`.
- `fixture_uuid_check`: 8 newly added UUID literals parsed successfully as version `4` with variant `8/9/a/b`.
- `commands`:
  - locked restore was required because `project-service-poc/obj/project.assets.json` was absent -> exit `0`.
  - serial Release/win-x64 `dotnet build ... --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBValidationHarness=true` -> exit `1`.
- `test_count`: focused `focused-worker-terminal-convergence` `0/6`, not run because build failed; adjacent `focused-lifecycle` not run.
- `original_error`: the same existing `UnityResDB.UnityYamlProvider.Harness` dependency boundary failed with 42 errors, including missing `Rice.UnityResDB.StableReader`, `FileSignature`, `MetaFirstCoordinator`, `StableFileReader`, `AssetReadOutcome`, and `FileSeal`; MSB4181 followed without an additional source diagnostic.
- `NOT RUN`: focused selector, adjacent lifecycle selector, Unity/MCP/CLI/BatchMode/Project Service/Worker, live ZT Client operation, Full Rebuild, performance rerun, and Verifier review.
- `risks`: implementation behavior remains uncompiled and focused convergence remains unverified; Attempt 2 did not expand into Harness redesign or TASK-043 live-state operations.
- `next_handoff`: `resdb.verifier.deep` remains deferred until an authorized build prerequisite repair produces a successful bounded build; otherwise Planner should preserve this PARTIAL/BLOCKED evidence and open a separately scoped build-repair attempt. `dispatch_status: pending_manual_relay`.

## Verifier Result - 2026-09-18 (frozen-scope review after TASK-045)

- `verifier`: `resdb.verifier.deep`
- `verdict`: `PASS`
- `reviewed_branch`: `codex/resdb-development`
- `reviewed_head`: `e745fff0cbb554e3f35775d7982af5ad60662c15` (shared worktree
  advanced after the Coder snapshot; review is source-bound to the hashes below)
- `staging`: no staged changes observed; unrelated dirty/protected changes were
  preserved.
- `source_binding`: the four TASK-044 implementation/dispatch files match the
  immutable Attempt 2 Coder Result: `ExternalControlAdapter.cs`
  `37602395ED21B1F15C6CBA029877A711026513DA210B4A031564913D1DC9BD29`,
  `ExternalControlContractTests.cs`
  `F5D7767E4E839196FC69F4E09B1D8648E3C279D038B047FE61CB86C9AFE2BC18`,
  `Program.cs`
  `F3D149478B8A69E7D4EBE4CCCEA68833C2A557BAD48C31BF170C5DDA645C3EA7`,
  `Run-Contract-Tests.ps1`
  `2E62E3E1F0B73DE7BCEB4A1CF167D89183354762AF9673463E146EBAB5C82036`.
- `scope_review`: PASS. `EnsurePostLaunchResultAvailable` requires matching
  lifecycle/job/launch/process identity, fresh durable status/heartbeat, and
  a live process before returning the in-progress disposition. Exited, stale,
  malformed, or mismatched evidence raises the recoverable
  `index_worker_result_missing_after_launch` path. `TryRecoverTerminalIndex`
  source-binds the claim, request, lifecycle receipt, WorkerLaunchId, and
  result before invoking the existing terminal path, which preserves exactly-
  once recovery and claim retirement semantics. Restart recovery adopts the
  existing job and launch rather than admitting a duplicate Worker.
- `fixture_dispatch`: PASS. The focused selector dispatches exactly six
  fixtures: live wait/claim retention, exited missing result fail-closed, late
  valid result exactly-once convergence, restart/no duplicate launch,
  mismatched evidence fail-closed, and stale evidence fail-closed. The
  adjacent `focused-lifecycle` selector remains available through the existing
  dispatch path.
- `validation_evidence`: accepted from immutable Coder/TASK-045 evidence:
  authorized lock regeneration exit `0`; serial Release/win-x64 build exit `0`
  with 0 warnings/errors; `focused-worker-terminal-convergence` `6/6`; and
  adjacent `focused-lifecycle` `9/9`. TASK-045 Verifier independently marked
  the build prerequisite PASS.
- `findings`: none within the frozen TASK-044 lifecycle scope. No weakening of
  identity, claim-retention, fail-closed, publication, or duplicate-launch
  assertions was observed in the focused fixtures or source dispatch.
- `NOT RUN`: no restore/build/selector rerun by Verifier; no Unity, Unity
  MCP/CLI, Project Service host, Worker, Index, Full Rebuild, runtime
  deployment, real/private resources, performance rerun, or TASK-043 live
  claim/process/staging/evidence operation.
- `remaining_risks`: deterministic contract evidence does not prove the live
  ZT Client run, production Worker integration, real-resource behavior,
  generation publication under external load, or the ten-minute performance
  target. The bounded Coder Result is not a complete command transcript.
- `next_handoff`: `owner=Planner`; `action=record TASK-044 PASS/DONE and
  decide whether to close the TASK-043 lifecycle finding or schedule a
  separately authorized live/production validation`; `gate=TASK-044 frozen
  lifecycle scope accepted`; `dispatch_status=ready_for_planner`.
