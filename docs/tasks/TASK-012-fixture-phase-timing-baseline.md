# TASK-012: Record Fixture Phase Timing Baseline

## Status

DONE

- Parent task: `TASK-011`
- Priority: `P1` because the phase-timing implementation must be proven in one deployed production process chain before representative-project work or performance optimization begins.

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.deep
- Selection reason: no implementation is authorized. Verification must correlate two process-local monotonic clocks with strict request, result, lifecycle, publication, and generation identities.

## Source Snapshot

- Repository source commit: `7a697554e440984feceae4534f85579960b752b2`.
- TASK-011 status: `DONE / PASS`.
- Required Worker timing schema: `resdb-index-worker-phase-timing-v1`.
- Required Service timing schema: `resdb-index-job-timing-v1`.
- Existing production result and lifecycle schemas remain `resdb-index-worker-result-v3` and `resdb-project-service-index-lifecycle-v1`.

## Objective

Deploy the exact TASK-011 source through the supported package runtime publication path, then record one production-path Fixture full-index run as the first additive phase-timing baseline.

This task validates telemetry completeness and identity. It does not judge performance, select an optimization, or authorize representative-project access.

## Human-Controlled Gates

Every Unity operation is user-controlled. Planner and Verifier must notify the User and wait for an explicit completion message at each gate; they must not substitute automation for the manual action.

1. `Close gate`: ask the User to close the repository Fixture Unity Editor process. Do not publish runtime until the User confirms it is closed.
2. `Reopen gate`: after one supported runtime publication completes, ask the User to reopen the Fixture project and restore its existing project-level Unity MCP connection. Do not launch or reconnect Unity or MCP on the User's behalf.
3. `Run gate`: after Verifier reports admission `PASS`, ask the User for immediate confirmation and instruct the User to click Project Control `Full Index` exactly once. Verifier must not invoke the command through MCP, a menu automation tool, CLI, control-file write, or test harness.

No later gate is implied by an earlier approval. A missing confirmation keeps the task pending rather than triggering an automated fallback.

## Stage A: Runtime Publication

- This stage is an operational preparation owned by Planner after the `Close gate`; it is not Verifier activity.
- Confirm source still resolves to the frozen commit and the TASK-011 implementation files are clean relative to that commit.
- Execute the package's supported production `Publish.ps1` path once using its pinned toolchain, locked dependencies, production distribution verification, and project-local output ownership.
- Record the source commit, successful distribution-verification outcome, runtime manifest file count and SHA-256, and entry-point SHA-256 without writing machine-specific paths to this card.
- Do not manually copy or edit runtime files. Do not change package manifests, lock files, MCP configuration, project settings, Unity assets, active profile, or generated index evidence.
- If publication fails, record the original bounded error and stop. Do not retry, repair, switch caches or feeds, or use an alternate deployment path without a new User decision.

## Stage B: Read-Only Admission

Verifier begins only after the `Reopen gate` is complete.

- Enumerate available Unity instances once and bind only the repository Fixture project through its existing project-level Unity MCP.
- Confirm the project root is the intended checkout without recording its absolute path in the tracked Result.
- Confirm the deployed runtime manifest and entry point match the Stage A digests.
- Read Console and Project Control state without starting a test, build, index, reconcile, repair, or configuration action.
- Admission requires Console Error count `0`, service ready/idle, no running Worker, no active external request or claim, and no unresolved cancellation, recovery, or staging state.
- Existing automatic work may be observed but not stopped or manipulated. If it prevents a stable idle admission within the bounded check, return `BLOCKED`; do not force the run.
- Only after every admission criterion passes may Verifier request the separate `Run gate` from the User.

## Stage C: One Manual Full Index

- The User manually opens `Tools > Unity ResDB > Project Control` and clicks `Full Index` exactly once after the `Run gate` confirmation.
- Verifier may perform bounded read-only status and Console observations after the User reports the click. Do not issue another command or continuously poll.
- If the run exceeds 10 minutes, notify the User, start no additional checks, and do not terminate Unity, Service, Worker, or the run. Continue or stop only on a new User instruction.
- A failed, cancelled, incomplete, or telemetry-invalid run is evidence. Do not automatically rerun it.

## Evidence Scope

For the single manual job, inspect only the bounded canonical evidence needed to establish:

- external request and claim identity;
- `resdb-index-worker-result-v3` terminal result;
- `resdb-project-service-index-lifecycle-v1` terminal lifecycle receipt;
- `resdb-index-worker-phase-timing-v1` Worker timing receipt;
- `resdb-index-job-timing-v1` Service timing receipt;
- immutable generation manifest, publication marker, active-pointer observation, and database digest;
- read-only SQLite `PRAGMA integrity_check`;
- before/after Console Error count.

Do not recursively scan the generated evidence tree or read broad logs. Check file size before reading, use structured JSON/SQLite readers, and retain only sanitized digests, counts, classifications, and durations in the tracked Result.

## Timing Report

Report the Service layer as one exclusive partition:

1. `admission_claim`
2. `manifest_build`
3. `worker_launch_handoff`
4. `worker_wait`
5. `terminal_convergence`

Report the Worker layer as a separate exclusive partition:

1. `bootstrap_recovery`
2. `manifest_baseline`
3. `candidate_build`
4. `candidate_validation`
5. `publication`
6. `terminal_write_cleanup`

For each layer, include clock frequency, total ticks, total normalized milliseconds, every phase's ticks and normalized milliseconds, and its percentage of that layer. Verify the exact checked tick sum before calculating percentages.

Worker timing is nested diagnostic evidence within Service `worker_wait`. Do not add Worker time to the Service total and do not subtract timestamps across processes. Report existing Stable Reader, Provider, Aggregator, heartbeat, queue, byte, and Parser-concurrency metrics separately as overlapping operation metrics.

## Successor Rule

The manual job passes its publication boundary when its own result, lifecycle, timing receipts, generation manifest, publication marker, and database agree. A later active pointer does not fail the task if exactly one directly chained, fully closed, contract-allowed automatic successor proves the transition. Do not include the successor's time in the manual baseline.

If no complete direct successor explains a changed active pointer, return `INCONCLUSIVE_EVIDENCE` or `FAIL` according to the observed contract violation; do not rerun.

## Constraints

- No source, contract, task-scope, configuration, profile, package, lock-file, Unity asset, or project-setting modification is authorized.
- Expected mutations are limited to supported runtime publication and normal project-local generated runtime/index evidence. Never stage, commit, clean, or manually edit those generated paths.
- Do not launch, close, restart, reconnect, reconfigure, or repair Unity or Unity MCP. Notify the User whenever a Unity or MCP action is required.
- Do not use UI automation, BatchMode, CLI control injection, direct request-file creation, or a test harness to replace the User's one manual Full Index action.
- Do not run Unity Test Runner, builds beyond the supported runtime publication, contract suites, capacity tests, performance matrices, large-source reads, or external-project scans.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it for this task.
- Do not record a consumer name, username, drive letter, absolute path, PID, Unity instance ID, command/job/generation/run ID, session ID, or raw log in tracked documentation.
- Do not commit or push. Task evidence remains uncommitted until the User explicitly authorizes a precise persistence scope.

## Non-goals

- No performance PASS threshold or claim that any phase is too slow.
- No optimization of validation, duplicate reads, I/O, Parser lanes, Worker count, SQLite, heartbeat, or publication.
- No parallel-build `CS2012` investigation.
- No representative-project preflight or access to a large Scene or other large source.
- No cold/warm matrix, repeated run, automatic-maintenance matrix, cancellation injection, crash injection, or recovery test.
- No release-readiness or performance-SLO decision.

## Acceptance Criteria

- [ ] Stage A publishes a production runtime from the exact frozen source through the supported path and distribution verification passes.
- [ ] Stage B binds the intended Fixture project and confirms exact deployed runtime identity, Console Error `0`, and an idle single-Worker admission boundary.
- [ ] Exactly one User-confirmed manual Full Index reaches a terminal state without an automated trigger or rerun.
- [ ] The manual job's result-v3 and lifecycle-v1 form one consistent terminal closure with one successful Worker launch and maximum Worker concurrency one.
- [ ] The Worker and Service timing receipts exist, pass strict size/canonical decoding, and bind the manual request/result/lifecycle/launch/generation evidence as required.
- [ ] Service records Worker timing as `valid`; no missing, malformed, conflict, or identity-mismatch reason remains.
- [ ] Both fixed phase arrays are complete, ordered, non-negative, overflow-safe, and sum exactly to their own receipt totals.
- [ ] The final report keeps Service exclusive timing, nested Worker exclusive timing, and overlapping operation metrics distinct.
- [ ] The published immutable generation is `valid_complete`, its database digest matches, and read-only SQLite `integrity_check` returns `ok`.
- [ ] Console Error remains `0`, cleanup converges, and no source, configuration, package, lock, setting, or Unity asset is modified.
- [ ] Any later active-pointer movement is either proven as one legal direct automatic successor or reported without rewriting the manual baseline.
- [ ] No performance threshold is applied; the result records a reusable baseline and identifies the largest observed phase without declaring it a bottleneck.

## Failure Handling

- Runtime publication failure: `BLOCKED`; preserve the original error and request a User decision.
- Admission failure or unavailable MCP: `BLOCKED`; notify the User and do not try another instance or endpoint.
- Functional result, lifecycle, generation, SQLite, Console, or cleanup failure: `FAIL`.
- Missing, malformed, conflicting, non-additive, or identity-mismatched timing evidence: `FAIL`, even if the Index result itself published successfully.
- User stop or an unfinished run: `INCOMPLETE` or `DEFERRED`; never extrapolate completion time from progress.
- Any failure ends this single attempt. Planner presents the evidence to the User before a repair, repeat run, or scope change.

## Verification Budget

- Stage A publication target: `<= 10 minutes`.
- Stage B admission target: `<= 5 minutes` excluding User action time.
- Stage C run target: record actual duration; at 10 minutes notify the User and pause new checks without terminating the active run.
- Post-run evidence review target: `<= 10 minutes`.
- No adjacent regression suite is authorized.

## Result

Verifier appends one concise immutable result with runtime digests, admission verdict, manual-job closure, two normalized phase tables, separate overlapping operation metrics, original errors, excluded checks, successor classification, and remaining risk.

The tracked Result must remain generic and sanitized. Transient runtime identifiers and absolute evidence paths remain local only.

### Planner Stage A Result - 2026-09-04

- Verdict: `PASS` for the single supported runtime publication. Source HEAD was exactly `7a697554e440984feceae4534f85579960b752b2`, and all ten TASK-011 source, test, contract, and task files were clean relative to that commit before publication.
- Process boundary: after explicit User authorization, exactly three project-bound `mcp-bridge` Sidecar processes were stopped. Their parent shells were not terminated. The bounded Fixture Unity/Service/Worker/bridge process count was zero immediately before and after publication.
- Execution: the package-owned online `Publish.ps1` entry ran exactly once. Locked online restore, self-contained production publish, distribution verification, manifest generation, and active-runtime installation completed successfully. No offline flavor, retry, cleanup script, manual runtime edit, Unity action, MCP action, or index command was used.
- Runtime manifest: schema `1`, runtime `win-x64`, `244` files, encoded length `42,303` bytes, SHA-256 `24d54ff4e9a95c3d580517cbe67a09d00d32077e90551602d148c8d10b5a9327`; the active pointer binds the same digest.
- Entry point: exactly one `UnityResDB.Sidecar.exe`, length `162,816` bytes, SHA-256 `a154eec41b4df52e02c761fea8962431e29c2f5576716b4923a79ad01e923a70`; its manifest record matches the installed file.
- Project Service assembly: length `1,433,088` bytes, SHA-256 `080c1fc96d0edd29186cba2c63190a2d6a3f39915f6f1f7b9855d3421bfa9ee8`; its manifest record matches the installed file, and byte-level metadata inspection contains both required timing schema identifiers.
- Repository boundary: publication introduced no tracked package-source change and staged nothing. Existing protected local package/settings/bootstrap state remains outside this task and outside staging; generated runtime changes remain project-local and ignored.
- Original errors: none from the supported publication. An initial diagnostic attempt to find .NET metadata strings by decoding the whole assembly as ASCII returned no matches; this was not a runtime failure. A byte-level UTF-16LE metadata check found both schema identifiers without rerunning publication.
- Timing boundary: runtime publication completed within the Stage A budget and is not Index Job timing evidence.
- Next actor: `User`.
- Next action: reopen the repository Fixture Unity project and restore its existing project-level Unity MCP connection, then report completion. This does not authorize Full Index.

## Next

- Actor: Planner
- Action: TASK-012 is closed. Align the representative-project Stage 4A read-only preflight as a separate task; notify the User before any large-source access and do not infer authorization for a full representative run.

### Verifier Stage B Admission - 2026-09-04

- Verdict: `BLOCKED`. The bounded admission stopped at the first unavailable required state read. The existing project-level MCP returned the original error `Transport closed` for the read-only ResDB/Project Service status query. No retry, endpoint probe, reconnect, recovery, or alternative instance was attempted.
- Reviewed source HEAD: `7a697554e440984feceae4534f85579960b752b2`; the checkout boundary was confirmed locally. The single enumerated Unity instance was `FixtureProject`, and its project information matched the repository Fixture project and expected Unity `2022.3.47f1`. No instance, PID, session, or absolute path identifier is retained here.
- Editor admission: `PASS` for the bounded reads completed before the block. Editor state was ready for tools, idle, not compiling, not refreshing, not running tests, not playing, and not BatchMode.
- Console admission: `PASS` for the bounded error query; Console returned `0` error entries.
- Runtime identity: `NOT VERIFIED`. The Stage A manifest digest `24d54ff4e9a95c3d580517cbe67a09d00d32077e90551602d148c8d10b5a9327` and entry-point digest `a154eec41b4df52e02c761fea8962431e29c2f5576716b4923a79ad01e923a70` could not be compared because the required project-level ResDB status read was unavailable.
- Project Service admission: `BLOCKED/NOT VERIFIED`. Service ready/idle, running Worker absence, external request/claim absence, cancellation/recovery convergence, and staging cleanliness were not established after the status transport closed.
- No Full Index, reconcile, build, test, runtime publication/repair, configuration change, control-file write, UI automation, Unity/MCP lifecycle operation, or generated-state mutation was performed. This Result is the only task-card write; no commit or push occurred.
- `NOT RUN`: all Stage C and post-run work, including the manual Full Index gate and all result/lifecycle/timing/generation/SQLite evidence checks. The separate manual Run gate is not authorized by this blocked admission.
- Next actor: `User`.
- Next action: decide when the already-existing project-level MCP status transport is available for a fresh Stage B admission. Do not trigger Full Index or ask Verifier to bypass the blocked admission; no recovery or retry was performed in this attempt.

### Planner Final Disposition - 2026-09-04

- Final verdict: `PASS`; TASK-012 is `DONE`. The first Stage B attempt remains immutable `BLOCKED` history, but the replacement project-bound Verifier transport completed admission and the single human-controlled Stage C run produced complete production evidence.
- Human action: the User clicked the Project Control `Full Rebuild` control exactly once. Frozen evidence binds that control to external `full_index` / `ManualFull` / `manual_full`; it was neither Incremental nor the legacy Snapshot Build. No second command or automated substitute was used.
- Functional closure: `PASS`. The acknowledgement is `published` with no error; result-v3 is published and `valid_complete`; Manifest/indexed/processed counts are `11/11/11`; lifecycle-v1 is terminal `published`, records one successful Worker launch, maximum Worker concurrency one, no duplicate launch, and claim-retirement eligibility.
- Identity closure: `PASS`. Request, result, lifecycle, launch, generation, acknowledgement, Worker timing, and Service timing hashes cross-bind. All six bounded control documents are below `65,536` bytes and satisfy the observed canonical UTF-8, newline, and top-level uniqueness requirements.
- Cleanup and Editor closure: `PASS`. External request/claim and both staging classes converged to zero; the manual job staging path is absent; Project Service is idle with Worker complete, not paused, not dirty, and no last error. Console Error was `0` before and after the run.
- Publication closure: `PASS`. The manual immutable generation is `unity-resdb-external-generation-v1` / `valid_complete`; its `81,920`-byte database matches the declared SHA-256 and its publication marker is canonical. Runtime SQLite `3.53.3` in read-only, non-pooled mode returned exactly `integrity_check=ok`, `quick_check=ok`, and `user_version=4`.
- Tooling note: the system SQLite `3.32.2` client rejected the database's supported `STRICT` syntax. The compatible published-runtime SQLite result proves this was an inspection-client incompatibility, not a product or index-run error.

#### accepted manual timing baseline

Both clocks report `10,000,000 Hz`. Each layer's checked phase-tick sum equals its own total exactly.

| Worker phase | Ticks | Milliseconds | Worker share |
| --- | ---: | ---: | ---: |
| `bootstrap_recovery` | 2,715,484 | 271.5484 | 22.56% |
| `manifest_baseline` | 541,125 | 54.1125 | 4.50% |
| `candidate_build` | 7,383,213 | 738.3213 | 61.34% |
| `candidate_validation` | 173,048 | 17.3048 | 1.44% |
| `publication` | 913,390 | 91.3390 | 7.59% |
| `terminal_write_cleanup` | 310,976 | 31.0976 | 2.58% |
| **Worker total** | **12,037,236** | **1,203.7236** | **100%** |

| Service phase | Ticks | Milliseconds | Service share |
| --- | ---: | ---: | ---: |
| `admission_claim` | 506,820 | 50.6820 | 3.29% |
| `manifest_build` | 163,812 | 16.3812 | 1.06% |
| `worker_launch_handoff` | 283,763 | 28.3763 | 1.84% |
| `worker_wait` | 13,934,430 | 1,393.4430 | 90.54% |
| `terminal_convergence` | 500,797 | 50.0797 | 3.25% |
| **Service total** | **15,389,622** | **1,538.9622** | **100%** |

- Interpretation: Worker timing is nested diagnostic evidence within Service `worker_wait` and is not added to the Service total. The largest observed Worker phase is `candidate_build`; the largest Service phase is `worker_wait`. These are baseline observations, not bottleneck or threshold decisions.
- Overlapping operation metrics, not additive to either table: Worker result elapsed `959 ms`; Stable Reader source `98,512 bytes / 113,732 us`, meta `18,879 bytes / 203,972 us`; ordinary Provider source `16,778 bytes / 223 us`, attempts `4`, execution `200,381 us`, bridge publication `34,098 us`; Aggregator operations `24 / 92,275 us`, transactions/commits `22/22`; heartbeat updates/writes `17/10`, durable writes `96,254 us`; queue high-water/backpressure `2/0`; maximum Parser concurrency `2`; writer loops/connections `1/1`; recovered staging `0`; peak Worker Working Set `55,263,232 bytes`.

#### successor disposition

- Observed lineage is explicitly two automatic hops after the manual generation, not one. The first successor is a uniquely direct, fully closed internal `Incremental / watcher_paths` publication whose active-before equals the manual generation, with canonical absence of external fields and valid timing. A second directly chained internal `Incremental / watcher_paths` publication then advanced the current pointer. The final pointer, manifest, and `81,920`-byte database are mutually consistent, stable across the bounded read, and the database returns `integrity_check=ok`.
- Planner interpretation: `exactly one directly chained successor` limits ambiguity at each lineage edge; it does not impose a global chain-length limit of one on legitimate continuous automatic maintenance. A finite later pointer is accepted when every observed adjacent transition has one direct contract-allowed successor and the final target is stable and internally valid. Any branch, missing edge, conflicting identity, invalid target, or unbounded chase remains `INCONCLUSIVE_EVIDENCE` or `FAIL`.
- Classification: `EXPECTED_AUTOMATIC_SUCCESSOR_CHAIN`, length two. Successor durations are excluded from the manual baseline. The two-hop fact is retained and does not invalidate the manual job's already sealed publication boundary.

#### limits and handoff

- No source, configuration, package, lock, setting, or Unity asset was modified. No build, test, second Full Rebuild, legacy Snapshot Build, automated index command, performance matrix, large-source read, external-project scan, commit, or push was performed.
- Performance disposition: this run establishes the first real production-path Fixture phase baseline only. It does not prove a representative-project SLO and does not authorize an optimization from a single small sample.
- No repeat run is required or authorized under TASK-012.
- Next actor: `Planner` / `User`.
- Next action: align a separate representative-project Stage 4A read-only preflight. Before any large-source read or complete representative run, notify the User and obtain separate authorization.
