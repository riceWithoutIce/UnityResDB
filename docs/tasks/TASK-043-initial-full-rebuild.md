# TASK-043: Initial Full Rebuild

## Status

FAIL

- Parent task: `none`
- Final actor: `User/Planner`
- Final writer: `planner`

## Execution Profiles

- Execution mode: subagent
- Coder: none
- Verifier: resdb.verifier.deep
- Selection reason: first production-shaped Full Rebuild with publication,
  lifecycle, correctness, and timing acceptance; no source implementation is
  planned.

## Objective

Run and verify the first complete ResDB Full Rebuild for the representative ZT
Client project. The operation must produce a correct published generation and
meet the user target of ten minutes from accepted Full Rebuild command to
publication and cleanup completion.

This task's "build" means the production Full Rebuild/index-generation
operation. It does not mean a .NET Release build of the validation harness.

Target project supplied by User: `F:\work\ZT\Client`

## Scope

- The already opened target Unity project and its existing project-scoped
  Unity MCP session.
- One user-confirmed Full Rebuild using roots=`Assets` and
  excludes=`**/AIWork/**`.
- The resulting request, claim, Worker execution, generation, publication,
  active pointer, database, lifecycle, timing, Console, and cleanup evidence.
- Read-only verification of the published generation and its database using
  the supported Runtime SQLite.
- One immutable deep Verifier Result with correctness, performance, evidence,
  NOT RUN scope, and `next_handoff`.

## Constraints

- Before execution, the project identity must match `F:\work\ZT\Client`.
  A different or ambiguous project path is an immediate stop.
- User manually confirms and triggers exactly one Full Rebuild. Verifier does
  not click menus, start the operation, or retry it.
- Use the existing Unity MCP session only. Do not start, stop, reconnect,
  repair, reconfigure, upgrade, or probe another MCP endpoint.
- Do not use Unity CLI, BatchMode, a second Unity instance, or a locally
  launched validation process.
- This task is explicitly authorized to read resources under the production
  roots during the Full Rebuild. Do not read resources outside the declared
  roots, the excluded `AIWork` subtree, or any private Dataset/external
  project.
- Do not run a second Full Rebuild, First Full Index, Incremental Index,
  projection, Stage 4A capture, or unrelated test suite.
- Do not start independent Project Service, Worker, Parser, Sidecar, or
  background validation processes outside the Full Rebuild's supported control
  plane. Do not clear leases, remove locks, or repair stale state manually.
- Use the supported Runtime SQLite for integrity checks. A system sqlite tool
  with incompatible STRICT-table support is not product evidence.
- Unity MCP version is advisory. A missing or different recommended version is
  a warning unless an observed incompatibility prevents the Full Rebuild path.
- Do not modify source, Runtime, settings, package/lock files, task history,
  or repository state. Do not perform Git, SVN, or other VCS operations.
- If a running operation exceeds the ten-minute target, do not terminate it
  automatically. Continue only within the declared attempt budget and record
  the performance result as `OVER_BUDGET`.

## Non-goals

- No source or package implementation changes.
- No .NET harness build or source compilation unless a separate task authorizes
  it.
- No Stage 4A Dataset Manifest capture or representative projection.
- No performance optimization or code repair during this task.
- No external project validation, private Dataset reads, or full regression.
- No MCP compatibility audit or MCP upgrade.

## Acceptance Criteria

- [ ] The exact target project is confirmed as `F:\work\ZT\Client` and the
      existing Unity/MCP session is ready.
- [ ] Exactly one user-confirmed Full Rebuild is accepted and reaches a
      terminal result without an unexplained failure, duplicate Worker launch,
      or ownership conflict.
- [ ] A new valid generation is published and the active pointer, generation
      manifest, result, lifecycle, publication marker, and database digests
      cross-bind exactly.
- [ ] Coverage reports discovered, processed, skipped, and failed records with
      explicit reasons; no unexplained skip, failure, duplicate, or orphaned
      publication remains.
- [ ] The published database passes `PRAGMA integrity_check=ok` and the
      supported Runtime SQLite confirms the expected schema/user version.
- [ ] Pre/post Console Error evidence shows no new task-attributed errors.
- [ ] External request/claim, Worker staging, publication staging, locks, and
      owned temporary state converge to the declared terminal cleanup state.
- [ ] The measured interval from accepted Full Rebuild command through
      publication, active-pointer stabilization, and cleanup is at most ten
      minutes.

## Gate Classification

- Correctness hard gates: target identity drift, invalid or mismatched
  generation/publication evidence, data loss or unexplained coverage states,
  database integrity failure, lifecycle/ownership failure, new task-attributed
  Console Errors, or unauthorized state changes.
- Performance hard gate for this task: total Full Rebuild interval over ten
  minutes produces `Performance verdict: OVER_BUDGET` and prevents TASK-043
  from being recorded as a complete pass, even if correctness passes.
- External prerequisites and scope: unavailable or mismatched Unity/MCP blocks
  this task only; it is not a ResDB implementation failure.
- Evidence or operational warnings: unknown MCP package version, optional
  telemetry gaps, and unrelated pre-existing Console errors.
- Correctness verdict: `PASS | FAIL | BLOCKED`
- Performance verdict: `PASS | OVER_BUDGET | NOT_RUN`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Timing Contract

The timed interval begins when the Full Rebuild command is accepted by the
control plane and ends only after publication completes, the active pointer is
stable, and owned cleanup converges. Unity startup, MCP connection setup, and
user preparation before command acceptance are outside the interval.

Report phase timings for admission/claim, Worker launch and wait, source read,
parsing/provider, aggregation/write, publication, and terminal convergence or
cleanup. Worker timings nested inside Service wait must not be added twice.

## Verification

- Exact operation: one user-confirmed Full Rebuild, followed by read-only
  inspection of its terminal evidence and published generation.
- Expected duration: ten-minute performance target plus bounded observation;
  notify the User before any additional step expected to exceed ten minutes.
- Adjacent regression suite: `none`.
- In-scope run budget: one Full Rebuild and one read-only verification pass;
  first transport, scope, ownership, integrity, cleanup, or timeout failure
  stops the attempt. No retry or automatic repair.
- Do not request a full regression by default.

## Result

Verifier returns one immutable Result containing target identity, command/run
identity, generation/publication bindings, coverage, database integrity,
Console counts, cleanup, phase timings, total elapsed time, correctness
verdict, performance verdict, evidence status, original errors, NOT RUN scope,
remaining risks, and `next_handoff`. Preserve TASK-040, TASK-041, and all
earlier Full Rebuild history. This task does not authorize Stage 4A.

### Verifier Result - Admission Attempt 1 (2026-09-18)

- Correctness verdict: `BLOCKED`.
- Performance verdict: `NOT_RUN`.
- Evidence status: `PARTIAL`.
- The required first control-plane query returned
  `query_unavailable: The project Query Manager is unavailable.` The declared
  `unity_fixture` project-scoped control namespace was not exposed to the
  Verifier at that time, so target identity, Editor readiness, Console,
  Runtime, Project Control, ownership, locks, and staging were not confirmed.
- No Full Rebuild was clicked or observed. No Unity CLI/BatchMode, endpoint
  switch, reconnect, process lifecycle action, resource read, generation,
  publication, database, timing, cleanup, or VCS operation occurred.
- Attempt 1 is immutable and does not represent a Full Rebuild failure.

### Planner Authorization - Admission Attempt 2 (2026-09-18)

- User has opened the declared `unity_fixture` project-scoped MCP. Perform one
  fresh read-only admission attempt against that namespace only.
- Do not use `127.0.0.1:19011/mcp`, `mcp__unity_resdb` as a fallback, Unity CLI,
  BatchMode, reconnect, upgrade, or alternate endpoint probing.
- If admission passes, stop and notify the User to manually click exactly one
  Full Rebuild. Do not trigger it from the Verifier.
- If the first required query fails, stop immediately and return a new
  `BLOCKED`/`PARTIAL` result without retry or expanded checks.

### Verifier Result - Admission Attempt 2 (2026-09-18)

- Correctness verdict: `BLOCKED`.
- Performance verdict: `NOT_RUN`.
- Evidence status: `PARTIAL`.
- The user reported that `unity_fixture` was open, but the current Codex
  session still exposed no `mcp__unity_fixture/*` tools or equivalent
  project-scoped control namespace. The only visible `mcp__unity_resdb/*`
  bridge was explicitly disallowed as a fallback for this attempt.
- The required `unity_fixture` query could not be issued. Target identity,
  Editor/ResDB/Project Control readiness, Console baseline, ownership, locks,
  staging, and all Full Rebuild evidence remain `NOT RUN`.
- No reconnect, endpoint change, process action, resource read, Unity CLI,
  Full Rebuild action, or VCS operation occurred. Attempt 2 is immutable and
  does not represent a Full Rebuild failure.
- `next_handoff`: restore or reload the existing `unity_fixture` MCP
  registration in the current Codex session so that its project-scoped tools
  are exposed; then decide whether to authorize a fresh admission attempt.

### Verifier Result - Admission Attempt 3 (2026-09-18)

- Correctness verdict: `BLOCKED`.
- Performance verdict: `NOT_RUN`.
- Evidence status: `PARTIAL`.
- The `unity_fixture` namespace is now exposed and read-only resources are
  reachable. Console error query returned zero entries, editor state reported
  `ready_for_tools=true`, idle activity, no compilation, no play mode, and one
  connected instance.
- The connected instance and project info identify
  `G:/RiceProgram/UnityResDB-clean/FixtureProject` (`FixtureProject@b2b34e7c...`),
  not the TASK-043 target `F:/work/ZT/Client`. This is a target identity
  mismatch and an external admission block; it is not a Full Rebuild failure.
- No ResDB control-plane command, Full Rebuild, resource read, process action,
  endpoint switch, reconnect, Unity CLI/BatchMode, or VCS operation occurred.
- `next_handoff`: expose or bind a project-scoped Unity MCP session whose
  project info is exactly `F:/work/ZT/Client`, then authorize a fresh admission
  attempt. Do not run Full Rebuild against FixtureProject under TASK-043.

### Verifier Result - Admission Attempt 4 (2026-09-18)

- Correctness verdict: `BLOCKED`.
- Performance verdict: `NOT_RUN`.
- Evidence status: `PARTIAL`.
- The screenshot-provided Puerts MCP was available in the current tool list as
  `unityMCP`, but its resource listing and read-only Console call both failed
  at transport with HTTP `502` (`unexpected server response`). It therefore
  could not establish the `F:/work/ZT/Client` project identity or readiness.
- No fallback to `unity_fixture`/FixtureProject, no alternate endpoint probe,
  reconnect, process action, Unity CLI/BatchMode, resource read, ResDB command,
  Full Rebuild, or VCS operation occurred in this attempt.
- `next_handoff`: restore a healthy project-scoped MCP transport that is bound
  to exactly `F:/work/ZT/Client`; then authorize a fresh admission attempt.
  Do not trigger Full Rebuild until project identity and readiness pass.

### Verifier Result - Admission Attempt 5 (2026-09-18)

- Correctness verdict: `BLOCKED`.
- Performance verdict: `NOT_RUN`.
- Evidence status: `PARTIAL`.
- The screenshot-provided Puerts `unityMCP` transport is now healthy. Its
  project info identifies exactly `F:/work/ZT/Client`, the single Unity
  instance is `Client@90be129c...`, and editor state reports
  `ready_for_tools=true`, idle activity, no compilation, and no play mode.
- The bounded Console query returned one existing assertion error
  (`Assertion failed on expression: 'type != NULL'`), retained as baseline and
  not attributed to this task.
- The ResDB `resdb_status` admission call still returned
  `query_unavailable: The project Query Manager is unavailable.` Therefore
  ResDB Runtime/Project Control readiness, Service/Worker ownership, locks,
  staging, and Full Rebuild admission remain unverified.
- No Full Rebuild, resource read, process action, reconnect, endpoint switch,
  Unity CLI/BatchMode, or VCS operation occurred.
- `next_handoff`: restore the ZT Client ResDB Query Manager/Project Service
  control plane while keeping the healthy `unityMCP` session, then authorize a
  fresh bounded admission attempt. Do not trigger Full Rebuild while
  `resdb_status` remains unavailable.

### Planner Failure Evidence Inspection - 2026-09-18

- `resdb_status` remains unavailable with
  `query_unavailable: The project Query Manager is unavailable.`
- The failed run is job
  `job-39870407e38c4b68beee038769ae3efc`; its request manifest receipt declares
  `135905` total records and `133749` indexed records when complete.
- Lifecycle receipt remains non-terminal at `stage=worker_launched`, with one
  Worker launch, no terminal result schema, no result digest, no generation,
  and `claim_retirement_eligible=false`.
- The small Worker status file is still changing: the latest bounded read
  reports `phase=building_candidate`, `processed_records=20993`,
  `total_records=135905`, and `cancellation_requested=false`.
- Process identity inspection found the recorded Project Service PID and Worker
  PID both still alive and matching the project-local `UnityResDB.Sidecar.exe`.
  Worker staging contains a candidate directory and the job staging marker;
  no cleanup was attempted.
- Project Service status is internally inconsistent with the live evidence:
  it reports `service_state=failed`, `worker_phase=failed`,
  `last_error=index_worker_result_missing_after_launch`, `active_generation=""`,
  `processed_records=0`, and `database_bytes=0`, while the Worker continues to
  heartbeat and process records. This is a lifecycle convergence defect or
  stale parent failure observation, not evidence of a completed terminal run.
- No process was stopped, no claim/staging/owner file was changed, no retry or
  second Full Rebuild was issued, and no resource content was read.
- `next_handoff`: User/Planner must decide whether to authorize one bounded
  observation of the existing live job until its recorded processes settle, or
  create a focused repair task for premature parent failure handling. Do not
  retry, cancel, or manually clean this run before that decision.

## Next

- Actor: Verifier
- Action: restore the ZT Client ResDB Query Manager/Project Service control
  plane; do not trigger Full Rebuild until `resdb_status` and the remaining
  admission checks pass.
- Gate: existing Unity/MCP session is open; no Unity CLI fallback; Stage 4A is
  not authorized.
- Dispatch status: `blocked_external_prerequisite`

### Verifier Admission Attempt 6 - 2026-09-19

- Admission verdict: `PASS`; execution remains `NOT RUN`.
- The existing Unity MCP session identifies exactly the selected representative
  project. The Editor is idle, ready for tools, not compiling, not awaiting a
  domain reload, and not in Play Mode.
- Console baseline remains one pre-existing Unity assertion. It is retained as
  baseline and is not attributed to the next ResDB command.
- TASK-046 deployed and activated the current production Runtime. Its Gate C
  result is `PASS`; the installed Project Service artifact contains the
  TASK-044 terminal-convergence repair and no validation Harness artifacts.
- The prior failed job is terminal with a failed ack. Its request, claim, and
  Worker staging are empty, and no previous Service or Worker process remains.
- The Project Control window is open. There is intentionally no independent
  Project Service Start button: before the first successful generation, the
  Supervisor remains in `Waiting for first full index` and starts the Service
  only after a valid index request is enqueued.
- The current execution profile is `development_validation` version 1. The
  bounded host check found sufficient free memory above its minimum admission
  floor and sufficient output-volume capacity. The profile still enforces its
  2 GiB Worker working-set ceiling; the preceding run's
  `resource_working_set` failure remains a specific acceptance risk, not an
  admission block.
- In the current UI, `First Full Index` is the label for the first
  `full_index` command. It is the TASK-043 Full Rebuild operation; it is not an
  Incremental or legacy Snapshot Build.
- `next_handoff`: User may click `First Full Index` exactly once. Do not click
  Incremental, Cancel, or issue a second command. Verifier then observes the
  single run without automatic retry. `dispatch_status: waiting_user_trigger`.

### Full Rebuild Reacceptance - Start Snapshot (2026-09-19)

- The User manually clicked `First Full Index` exactly once. The accepted
  command is `full_index` with command id
  `3b87b9ab-c0b2-413a-84da-1ea87367d438` and job id
  `job-3b87b9abc0b2413a84da1ea87367d438`.
- The request was claimed once by the newly deployed Project Service. The
  request and claim digests match, lifecycle identity matches the active
  project configuration, and lifecycle stage is `claimed`.
- The Project Service is `running` and reports Worker phase `reconciling` with
  no error. At this bounded start snapshot the Worker had not yet launched;
  launch count and maximum concurrency were both zero.
- No duplicate command, retry, Incremental, Cancel, second Worker, publication,
  or terminal result was observed. Console baseline was unchanged before the
  command.
- `next_handoff`: User leaves the Editor and Project Control open and does not
  issue another command. Report the next visible terminal or material state
  change; no active polling is requested. `dispatch_status: run_in_progress`.

### Full Rebuild Reacceptance - Bounded Progress Snapshot (2026-09-19)

- The Project Control UI remained at `reconciling` and displayed `0 / 0`, but
  the durable Worker status proved that the run was making progress. This is a
  Service/UI progress-projection gap, not a stopped Worker.
- The single Worker launch is source-bound to the active lifecycle receipt;
  successful launch count and maximum concurrent Workers are both one, with no
  duplicate launch.
- Worker phase was `building_candidate` with a fresh heartbeat, no cancellation
  request, and `10,344 / 135,905` records processed. The terminal result did
  not yet exist.
- Both the Service and Worker processes were alive and responsive. The Worker
  had accumulated substantial CPU time, while its observed working set remained
  well below the 2 GiB execution-profile ceiling at this snapshot.
- The command has not reproduced the TASK-044 premature
  `index_worker_result_missing_after_launch` failure. Correctness, publication,
  cleanup, final resource usage, and the ten-minute performance target remain
  unresolved until terminal evidence exists.
- `next_handoff`: allow the one run to continue without retry or cancellation;
  User reports the next visible terminal/material state. Track the missing
  active Worker progress projection as a follow-up candidate. `dispatch_status:
  run_in_progress`.

### Full Rebuild Reacceptance - Terminal Result (2026-09-19)

- Correctness verdict: `FAIL`. Performance verdict: `FAIL`. Evidence status:
  `COMPLETE` for this failed run.
- The single authorized command reached a coherent fail-closed terminal state.
  Result, lifecycle, Worker timing, Service timing, and failed ack are bound to
  the same command/job/launch. Exactly one Worker was launched, maximum Worker
  concurrency was one, and no duplicate launch was observed.
- TASK-044 behavior is accepted in production for this failure path: the
  Service did not prematurely emit `index_worker_result_missing_after_launch`
  while the Worker was alive. It waited for the matching terminal Worker
  result and converged once.
- The Worker failed with `resource_working_set` after processing
  `87,235 / 135,905` records. Peak Worker working set was `2,166,112,256`
  bytes, exceeding the active 2 GiB ceiling by `18,628,608` bytes. No
  generation was published.
- Worker elapsed time was `2,999,597 ms` (about 50 minutes). The production job
  timing was `31,197,485,936` ticks at 10 MHz (about 52 minutes), dominated by
  `worker_wait`; manifest construction consumed about 120 seconds. Worker
  phase timing was almost entirely the incomplete `candidate_build` phase.
  This is far beyond the User's ten-minute Full Rebuild target.
- The screenshot's later Service uptime is not the job duration: the Service
  remained alive and idle after the terminal failure. Timing conclusions use
  the source-bound job and Worker receipts above.
- The failure reproduced the preceding run at the same processed-record count
  and the same 2 GiB working-set boundary. This is a stable product/performance
  blocker for the representative project, not transient admission or MCP
  behavior.
- Cleanup converged: external request and claim are absent, Worker staging is
  empty, the Worker process exited, and the retained Project Service is idle.
  No manual Cancel, process termination, retry, or cleanup was performed.
- Additional follow-up: Project Control displayed `reconciling / 0 / 0` while
  durable Worker progress advanced. User-facing active progress projection is
  incomplete, but it is secondary to the Full Rebuild blocker.
- `NOT RUN`: no second Full Rebuild, Incremental, manual cancellation, database
  integrity check, publication verification, query acceptance, or unrelated
  test suite.
- `next_handoff`: stop TASK-043 here. Planner should create one coherent repair
  task covering the repeatable candidate-build memory ceiling and the
  ten-minute performance target, with the UI progress projection tracked as a
  secondary acceptance item. `dispatch_status: failed_ready_for_planning`.
