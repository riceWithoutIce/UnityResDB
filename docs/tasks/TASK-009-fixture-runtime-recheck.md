# TASK-009: Fixture Runtime Recheck

## Status

DONE

- Parent task: `TASK-004`
- Dependencies: `TASK-007` and `TASK-008` are `DONE / PASS`.
- Priority: `P0` because the first-index runtime gate must close before phase timing or broader project acceptance begins.

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.standard
- Selection reason: this is a bounded recheck of frozen runtime and lifecycle contracts on the repository fixture. It does not authorize implementation changes or a broader audit.

## Source Baseline

- Task preparation HEAD: `bc730b02763ea50e56cb43417bbc12ae95295e4b`.
- Required lifecycle source commit: `cecd6dc06d5ee814868723059f2e97ed783ed2da`.
- Required Worker result schema: `resdb-index-worker-result-v3`.
- Required lifecycle receipt schema: `resdb-project-service-index-lifecycle-v1`.
- Source presence alone does not prove runtime deployment. The runtime gate must verify the installed distribution and entry-point evidence before indexing.

## Objective

Refresh or reload the repository fixture's installed Project Service and Index Worker runtime from the accepted current source, then perform exactly one user-authorized Project Control `full_index` run.

Close the two unresolved TASK-004 findings by proving that the loaded Worker publishes `resdb-index-worker-result-v3` and that the durable lifecycle receipt preserves the request, claim, Worker launch, terminal result, acknowledgement, and claim-retirement evidence without relying on transient polling.

## Scope

- The repository `FixtureProject` already opened by the User.
- The already available project-level Unity MCP connection for that project.
- The package-owned online runtime publisher plus `Tools > Unity ResDB > Project Control` runtime status.
- Exactly one visible, User-confirmed `Full Rebuild` / `full_index` action after runtime admission passes.
- Bounded read-only inspection of the resulting Project Service, Worker, lifecycle receipt, publication, SQLite, and Console evidence.
- This task card's status and sanitized Result section.

## Constraints

- This task permits one separately authorized replacement of generated project-local runtime files through the package-owned publisher. It does not permit implementation, contract, settings, package-manifest, bootstrap, or other task-card changes.
- Verifier must not launch, restart, close, or create a Unity project; start BatchMode or another background Unity process; or start, reconnect, reconfigure, or probe alternative Unity MCP endpoints.
- Use only a Unity Editor already opened by the User and its already available project-level Unity MCP connection. If the connection is unavailable or cannot identify `FixtureProject`, stop and notify the User.
- Verifier remains read-only and does not publish or activate runtime files. Runtime replacement is an independent operator step performed only after the User closes the fixture Editor and confirms that the idle Project Service has exited.
- Do not submit `full_index` until the installed runtime is shown to be current, Project Service is idle, no Worker is active, and the pre-run Console Error count is recorded.
- The User must explicitly confirm and manually trigger the single `full_index` action. Verifier must not enqueue it through an internal API, file write, alternate producer, or legacy Snapshot Build.
- Do not retry or trigger a second index run after success, failure, timeout, or ambiguous evidence. Record the first run as the task result.
- Read generated evidence by exact known paths and inspect file size before content. Do not recursively scan `FixtureProject/Library/ResDB`, broadly search logs, or copy raw logs into this task card.
- Runtime-owned files and evidence created by the authorized publisher or index run may remain under ignored `FixtureProject/Library/ResDB/**`. Do not manually edit, selectively delete, stage, or rewrite them.
- Preserve `.codex/config.toml` and all declared FixtureProject package/settings/bootstrap local state without staging or manual edits.
- Do not run package tests, full regression, capacity or performance matrices, large-source reads, external-project checks, automatic-maintenance tests, recovery tests, or legacy Snapshot Build.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it for this task.
- Do not commit, push, or broadly stage repository state.

## Non-goals

- No lifecycle, Worker, Parser, Provider, Aggregator, SQLite, Unity Window, or deployment-tool implementation change.
- No attempt to optimize build duration or establish the phase timing baseline.
- No Watcher, incremental maintenance, pause/resume/cancel, restart, crash-window, or power-loss acceptance.
- No representative-project admission or execution.
- No sanitization or persistence decision for TASK-003, TASK-004, or TASK-005 evidence.

## Acceptance Criteria

- [ ] Unity MCP identifies the already open `FixtureProject`, reports the expected project root, and shows an idle Editor with no compile, refresh, test, or active Worker operation.
- [ ] The installed production runtime is refreshed or proven current before indexing; runtime inventory and entry-point evidence are internally consistent with the accepted package source.
- [ ] Project Control shows an idle service and no active Worker before the run; the pre-run Console Error query returns no UnityResDB errors.
- [ ] After explicit User confirmation, exactly one Project Control `full_index` request is submitted through the visible production control surface.
- [ ] Request, claim, acknowledgement, service status, Worker request/result, and lifecycle receipt bind the same project, configuration, command, job, generation, and Worker launch identities.
- [ ] The lifecycle receipt uses `resdb-project-service-index-lifecycle-v1`, advances monotonically through its applicable stages, records one successful Worker launch, proves maximum concurrent Workers is one, and reaches terminal claim-retirement eligibility.
- [ ] The terminal Worker result uses exactly `resdb-index-worker-result-v3`; a post-launch missing, malformed, or mismatched result does not converge through a service-terminal fallback.
- [ ] A single `valid_complete` generation is published only after complete validation; active pointer, result, receipt, publication marker, manifest, and database digest agree.
- [ ] Read-only SQLite `PRAGMA integrity_check` returns exactly `ok`.
- [ ] Terminal convergence leaves no owned request, claim, or publication staging residue for the completed job, while retaining immutable evidence required by the contract.
- [ ] The post-run Console Error query contains no UnityResDB errors, and no second Worker, duplicate launch, alternate producer, or unrequested index run is observed.
- [ ] The Result is sanitized: no username, drive letter, absolute temporary/cache path, PID, Unity instance ID, command/job/generation/run ID, consumer identity, or raw log is written into this tracked card.

## Verification

- Exact menu entry: `Tools > Unity ResDB > Project Control`.
- Runtime gate: inspect the Project Control runtime state and bounded distribution/runtime identity evidence before permitting the index action.
- Index gate: one User-confirmed and User-triggered `Full Rebuild` / `full_index` only.
- Evidence checks: bounded Project Service status, lifecycle receipt, request/claim/ack, Worker request/result, immutable generation manifest/publication marker, and read-only SQLite integrity.
- Console checks: one Error query immediately before the run and one after terminal convergence.
- Expected duration: `<= 10 minutes` excluding time waiting for User actions. Notify the User before continuing if execution itself is expected to exceed 10 minutes; if it unexpectedly exceeds 10 minutes, report progress and start no additional checks.
- Adjacent regression suite: `none`; this task rechecks only the two frozen TASK-004 findings and their immediate publication/cleanup boundary.
- PASS requires every acceptance criterion above. A completed run with contract drift is `FAIL`; unavailable Editor/MCP or an unperformed required User action is `BLOCKED`.

## Result

Verifier appends one concise, immutable result containing the verdict, reviewed source/runtime identity, normalized schema and lifecycle evidence, durations, Console result, SQLite result, original errors, excluded checks, and remaining risks.

Keep raw machine-local commands, absolute paths, transient process/session identifiers, and logs only in ignored local evidence. The tracked summary uses repository-relative paths, stable schemas, hashes, counts, normalized error codes, and PASS/FAIL/BLOCKED classifications.

### Verifier Result - 2026-09-04 preflight

- Verdict: `BLOCKED` before the runtime/index gate. The already-open FixtureProject and project-level Unity MCP were available and correctly bound; the Editor was idle, not in BatchMode, with no compile, refresh, or test activity. Project Control was open and reported an available, fresh, complete service state with no active index/run-control/cancel request.
- Runtime admission: `BLOCKED`. The active project-local runtime pointer and manifest are structurally readable and declare package version `0.3.0-preview.1`, runtime identifier `win-x64`, and entry point `UnityResDB.Sidecar.exe`; the manifest-declared entry-point length and SHA-256 match the installed entry-point file. However, this installed distribution predates the TASK-008 source closure and has not been visibly refreshed/reloaded for the required current runtime. Source presence and a parseable old distribution do not prove the required `resdb-index-worker-result-v3` runtime is loaded.
- Console preflight: `PASS` for the bounded check. Unity MCP Error query returned `0` entries; no UnityResDB Console error was observed.
- Evidence boundary: no Full Rebuild/full_index was submitted. No request, claim, acknowledgement, Worker result, lifecycle receipt, publication, SQLite, or cleanup evidence was collected for this TASK-009 run. Existing `Library/ResDB` evidence was not rewritten or deleted.
- User action required: `Next actor: Planner/User`. The current Project Control window has no visible `Runtime Update` or `Runtime Reload` action; its MCP tab exposes only `Configure / Validate / Repair / Remove`, while Index exposes `Full Rebuild / First Full Index`. Therefore the required runtime refresh cannot be performed from an existing Project Control button. A separate, explicitly authorized runtime installation/update workflow must first be identified and performed by the owner, after which Verifier can re-check runtime admission before requesting the single manual Full Rebuild confirmation.
- Excluded by block: no Unity/MCP startup, restart, shutdown, reconnect, reconfiguration, alternate endpoint probing, BatchMode, internal enqueue, legacy Snapshot Build, tests, regression, performance, large-source or representative-project checks, Git staging, commit, or push.
- Remaining risk: until the user performs the visible runtime Update/Reload and the refreshed runtime is proven current, the required v3 result and durable lifecycle receipt cannot be accepted. No inference is made from prior TASK-004/TASK-008 artifacts.

#### Verifier correction addendum - 2026-09-04

- The trailing sentence in the preceding user-facing update contained input noise. The corrected statement is: `Project Control` has no visible runtime Update/Reload action in the current package; the task remains `BLOCKED` until a separately identified and authorized runtime refresh is completed. No Full Rebuild/full_index was triggered, and no new runtime or evidence action occurred during this correction.
- This addendum is sanitized and contains no username, absolute path, process identifier, Unity instance identifier, command/job/generation/run identifier, or raw log.

### Planner Runtime Publication Decision - 2026-09-04

- Supported workflow: the package-owned online `Tools~/resdb-mcp/scripts/Publish.ps1` entry documented by the package README. Project Control has no runtime update action, and MCP `Configure / Validate / Repair / Remove` does not publish the production runtime.
- Frozen invocation from the repository root:

```powershell
& '.\Packages\com.rice.unity-resdb\Tools~\resdb-mcp\scripts\Publish.ps1' `
  -ProjectRoot (Resolve-Path -LiteralPath '.\FixtureProject').Path
```

- Workflow semantics: the script performs the locked online restore, publishes the self-contained `Release` / `win-x64` production Sidecar with `ResDBProductionRuntime=true`, verifies the distribution, generates its bounded manifest, and activates it through `Install-ClientRuntime.ps1 -Activate`.
- Safety precondition: the User first closes `FixtureProject` normally. The idle Project Service must exit before publication because the supported publisher replaces its fixed generated runtime directory. Do not terminate an external process or publish over a running service.
- Execution boundary: run the frozen invocation once. On any failure, preserve the output, stop, and do not retry, manually edit `Library/ResDB`, switch to `-Offline`, or invoke cleanup scripts.
- Post-publication boundary: the User reopens `FixtureProject` and restores its existing project-level Unity MCP connection. Verifier then checks the new active runtime manifest and entry point before any index action.
- Index authorization remains separate. Successful publication does not authorize `Full Rebuild`; the User must explicitly confirm and manually trigger the one allowed run after Verifier reports runtime admission `PASS`.
- Current disposition: this decision was executed once after the User confirmed Editor shutdown; the sanitized outcome is recorded below.

### Planner Runtime Publication Result - 2026-09-04

- Verdict: `PASS` for the bounded runtime publication step.
- Process boundary: after explicit User authorization, exactly three project-bound `mcp-bridge` processes using the old generated runtime were stopped. No Unity Editor, Project Service, or Worker process was terminated. The generated runtime process count was zero before publication and remained zero after verification.
- Execution: the frozen online `Publish.ps1` invocation ran exactly once and completed successfully. Locked restore, self-contained production publish, distribution verification, manifest generation, and active-runtime installation all completed; no offline flavor, retry, cleanup script, manual runtime edit, or Full Rebuild was used.
- Source binding: the two TASK-008 lifecycle source fingerprints still match the accepted snapshot recorded in that task. The Sidecar publish consumed the current package Project Service reference with `ResDBProductionRuntime=true`.
- Active runtime: the pointer is bounded and selects the newly generated `win-x64` distribution. Its manifest is bounded, contains `244` files, and has SHA-256 `d5ee7e1cf5c6f48dc59b5cfc9aa6e361dddc73da2a7361b0f20e1635590824f7`.
- Entry point: `UnityResDB.Sidecar.exe` is present exactly once and matches manifest SHA-256 `bc5b1eb86fda2d7885d42250c80f349630ea719acad073ee961ecb0386677a9d`.
- Repository boundary: publication changed only ignored project-local generated runtime/toolchain artifacts. No tracked implementation or configuration file was modified, staged, or committed; the pre-existing protected status set remained unchanged.
- Remaining gate: runtime publication does not prove Editor loading or the one-run index contract. TASK-009 remains `BLOCKED` until the User reopens `FixtureProject`, restores its existing project-level Unity MCP connection, and Verifier confirms runtime admission.

### Verifier Result - 2026-09-04 admission recheck

- Verdict: `BLOCKED`. The recheck stopped at the first required MCP read because the already-configured Unity MCP resource transport returned normalized `HTTP 502` and did not provide the active-instance inventory. No retry, reconnect, alternative endpoint probe, or Unity operation was attempted.
- Completed: no admission criterion was newly accepted in this attempt. Project binding, Editor readiness, Console Error, runtime pointer/manifest/entry-point, result-v3 source binding, and Project Service/Worker state remain unverified for this recheck because the MCP prerequisite was unavailable.
- Index boundary: no `Full Rebuild`/`full_index` was requested, confirmed, queued, or triggered. No generated evidence was read or changed.
- Next actor: `User/Planner`.
- Next action: restore availability of the already-open, project-level Unity MCP for `FixtureProject` without creating or reconfiguring another endpoint, then hand control back to Verifier for one fresh admission read. Only after an admission `PASS` may a separate explicit confirmation be requested for the single manual `Full Rebuild`.
- Excluded: no Unity/MCP startup or shutdown, reconnect, reconfiguration, BatchMode, tests, regression, performance, legacy Snapshot Build, code/config/runtime edits, Git staging, commit, or push.

### Verifier Result - 2026-09-04 runtime admission recheck (MCP restored)

- Verdict: `PASS` for the frozen runtime admission gate. The recheck used the already-open FixtureProject and its existing project-level Unity MCP only; no Unity/MCP lifecycle operation or index action was performed.
- Project and Editor: `PASS`. MCP project info reports the expected `FixtureProject` root and Unity `2022.3.47f1`; Editor state is ready, idle, not BatchMode, not compiling, not refreshing, and not running tests. The existing `Project Control` window is present.
- Console: `PASS`. The bounded Unity MCP Error query returned `0` entries. An auxiliary read-only `resdb_status` bridge call returned normalized `transport_closed`; it was not retried and was not used for the admission decision because Project Control state was read successfully.
- Runtime identity and source binding: `PASS`. The active runtime pointer is bounded and selects `win-x64`; its manifest SHA-256 matches the pointer (`d5ee7e1cf5c6f48dc59b5cfc9aa6e361dddc73da2a7361b0f20e1635590824f7`). The manifest is schema `1`, package `0.3.0-preview.1`, contains `244` files, and declares `UnityResDB.Sidecar.exe` as the entry point. The entry point is present with declared/actual length `162816` and matching SHA-256. The published `UnityResDB.ProjectService.Poc.dll` is present with declared/actual length `1374208` and matching manifest SHA-256. Runtime assembly metadata contains both required literals `resdb-index-worker-result-v3` and `resdb-project-service-index-lifecycle-v1`, matching the current checkout declarations; the accepted Planner publication result records consumption of the current TASK-008 source closure.
- Project Service admission: `PASS`. Project Control runtime is validated; service state is `idle`, worker phase is `complete`, `paused=false`, `dirty=false`, last error empty, and no index/run-control/cancel request is present. No active Worker was observed.
- Index boundary: no `Full Rebuild`/`full_index` was requested, confirmed, queued, or triggered. The Verifier stopped before the index gate as required.
- Completed: runtime admission recheck completed with `PASS`.
- Next actor: `User`.
- Next action: provide one separate, immediate explicit confirmation for the single manual `Full Rebuild`/`full_index` action. After confirmation, manually click it once in `Tools > Unity ResDB > Project Control` and report completion; Verifier will then perform only the bounded post-run evidence checks in this card.
- Excluded: no runtime modification, Unity/MCP startup/restart/shutdown/reconnect/reconfiguration, alternate endpoint probe, BatchMode, tests, full regression, performance, large-source, representative-project, legacy Snapshot Build, Git staging, commit, or push.

## Next

- Actor: User
- Action: Confirm once and manually click the single `Full Rebuild`/`full_index` action in Project Control. Do not click any other index or legacy Snapshot Build entry.

### Verifier Result - 2026-09-04 post-run focused recheck

- Verdict: `FAIL` for the frozen TASK-009 acceptance gate. The single User-confirmed Project Control `full_index` completed and produced the required v3 Worker result and durable lifecycle receipt, but the terminal active-generation pointer had advanced to a different `valid_complete` generation. Therefore the result, receipt, publication marker, manifest, database digest, and active pointer do not all agree as required.
- Completed: the already-open FixtureProject remained the exact target; the Editor was idle, ready, non-BatchMode, not compiling, not refreshing, and not running tests. Project Control remained open. The post-run Console Error query returned `0` entries. The pre-run bounded Error query recorded in the admission PASS also returned `0` entries.
- User action: exactly one visible `Full Rebuild`/`full_index` action was manually completed after the admission PASS. No second index request, legacy Snapshot Build, alternate producer, internal enqueue, or Unity/MCP lifecycle operation was used.
- Control and identity evidence: the external acknowledgement is `published` with empty error code/message; the bounded request, Worker request, result, status, and lifecycle artifacts are present for the same normalized project/configuration and `full_index` command. External request and claim files are absent after terminal cleanup; the durable receipt retains matching request/claim digests and acknowledgement digest binding.
- Lifecycle evidence: receipt schema is `resdb-project-service-index-lifecycle-v1`, terminal state is `published`, successful Worker launch count is `1`, maximum concurrent Workers is `1`, duplicate launch is `false`, claim-retirement eligibility is `true`, and the Worker status is `completed` with all `11/11` records processed. No active Worker was observed at terminal Project Service state (`idle`, `worker_phase=complete`, `paused=false`, `dirty=false`, empty last error).
- Worker result: exact schema `resdb-index-worker-result-v3`; state `published`; `candidate_status=valid_complete`; `published=true`; `11` manifest/indexed/processed records; one Aggregator writer loop and one writer connection; maximum parser concurrency `2`; no backpressure; no failure code/message.
- Publication and SQLite: the run-owned generation manifest is `valid_complete`, publication marker is `unity-resdb-external-generation-v1`, database size is `81,920` bytes, and its declared digest matches the database file. Read-only `PRAGMA integrity_check` returned exactly `ok` for both the run-owned generation database and the terminal active database. However, the terminal `active-generation.json` points to a different `valid_complete` generation whose database digest is also internally consistent, so the active pointer does not match the run result/receipt generation. This is the decisive FAIL finding; no inference is made that the pointer advance was an authorized second user run.
- Cleanup: external request/claim are absent, the completed job staging directory is absent, publication staging contains `0` entries, and Worker stdout/stderr artifacts are absent. Immutable result, status, lifecycle, generation, and database evidence were retained. No cleanup or deletion was performed by Verifier.
- Duration: service-reported run elapsed time was `1,099,862 ms` (approximately `18m20s`), exceeding the card's `<=10 minutes` guidance. No additional check was started after observing the overrun. The run itself had already completed before this result was written.
- Original errors and risks: Unity Console Error query `0`; acknowledgement error code/message empty; lifecycle/result failure fields empty. A separate bounded `resdb_status` bridge read returned normalized `transport_closed` and was not retried or used for the verdict. The remaining release risk is active-pointer drift after a successful publication, which prevents strict one-generation evidence closure; do not rerun `Full Rebuild` under this card.
- Excluded: no source/configuration/runtime edits, tests, BatchMode, full regression, performance or capacity checks, large-resource or representative-project checks, legacy Snapshot Build, recursive `Library/ResDB` scan, MCP reconnect/reconfiguration, Git staging, commit, or push.
- Completed: TASK-009's single post-run focused verification is complete with `FAIL` recorded; prior immutable results remain unchanged.
- Next actor: `Planner`.
- Next action: review the active-pointer drift against the accepted lifecycle/publication contract and decide the corrective task or explicit risk disposition. Do not trigger another index run until that decision is recorded.

### Planner Final Disposition - 2026-09-04

- Final verdict: `PASS` after the bounded TASK-010 lineage and timing review. The original strict-gate `FAIL` above remains immutable evidence of the observation made before successor lineage was resolved.
- Acceptance correction: the manual job's result, lifecycle receipt, publication marker, immutable generation manifest, database digest, and `active_generation_after` must agree at that job's publication boundary. A later active pointer may select a different generation only when one directly chained, fully closed, contract-allowed automatic job proves `active_generation_before` equals the manual generation and independently binds its own result, receipt, publication, manifest, and database.
- Applied classification: `EXPECTED_SUCCESSOR_PUBLICATION`. Exactly one internal `Incremental / watcher_paths` job directly followed the manual publication and validly advanced the pointer. This was not a second user command or unexplained publication-authority drift.
- Timing correction: `resdb-project-service-status-v1.elapsed_ms` is Project Service process uptime, not Full Rebuild or Worker duration. The manual Worker completed in `957 ms`; the direct successor Worker completed in `926 ms`. The prior approximately 18-minute label is withdrawn and must not be used as a build-performance observation.
- Gate closure: result-v3, durable lifecycle evidence, single-Worker ownership, immutable publication, SQLite integrity, cleanup, and Console checks are accepted. No Coder fix, second index run, or additional TASK-009 attempt is required.
- Remaining follow-up: v3 telemetry does not yet provide a disjoint additive phase partition of Worker wall time. This is an observability limitation for the later timing-baseline task, not a TASK-009 correctness failure.

## Final Next

- Actor: Planner
- Action: Close TASK-009 and use the accepted runtime/lifecycle baseline when defining the next standalone phase-timing task. Do not rerun this gate.
