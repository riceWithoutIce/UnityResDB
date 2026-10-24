# TASK-113: Deliver bounded routes and observe representative runtime

## Status

DONE — delivery, one bounded diagnostic and independent review completed:
Functional PASS / Evidence WARNING. Full index INCOMPLETE / NOT PUBLISHED;
<=600s NOT MET; no overall performance benefit established.

- Parent task: `TASK-112`; baseline: frozen TASK-110 Attempt4 plus its original-byte
  supplement. TASK-108 is secondary historical context only.
- Target: the same previously selected ZT Client consumer, named `<zt-client>` in
  durable records; resolve its exact local path from the accepted local binding,
  never substitute another checkout. Do not reopen historical source acceptance.
- On 2026-10-17 User confirmed "zt 已关闭" and explicitly authorized
  "发布、安装、单次运行和审核" for this prepared task. This covers the declared
  serial Coder/Verifier subagent starts and human handoffs; no broader operation.
- Active actor: none. Coder and Verifier stopped; no pending actionable finding.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: registered gpt-6.1-sol, native main model inheritance.
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: release/consumer identity and cross-process runtime lifecycle.
  Record actual model/reasoning if exposed, otherwise disclose unavailable metadata.
- After explicit authorization: one exclusive Coder owns delivery and observation;
  Parent relays human handoffs and waits. Independent read-only Verifier begins
  only after stable terminal Result. No further delegation or independent session.

## Objective and hypothesis

Deliver the accepted current source and observe whether bounded ordinary-route
parallelism operates on the real v2 path and changes the critical path. Check
progress/workload, CPU/memory, Writer/backpressure and complete-index outcome.
Keep functional lifecycle, evidence completeness and <=600s performance separate.

TASK-112 repair source:365 inputs, aggregate SHA256
`5c822e469c18c272f1b3d9bfea057b3deb7d86b28ed9641daad435ab58c361da`.
Retain its frozen complete source-input definition, source/graph bindings and
independent PASS/COMPLETE; do not rerun generated acceptance. TASK-111's accepted
4 KiB meta buffer is included with explicitly unproven elapsed non-degradation.
Thus comparison with TASK-110 assesses the combined snapshot, not a pure
single-variable experiment proving an isolated parallelism speedup.

TASK-110:750s budget stop,74253/133989 processed, preparation158.429976s,
Provider core accumulated467.035357s, Writer accumulated79.721855s, no published
index, <=600s NOT MET. Partial traversal, bytes/order/cache/load differ; compare
counts/bytes/completion and authoritative wall time without linear extrapolation.

## Authorized scope after grant

1. Reuse guarded publisher/distribution verifier and packaged installer. Produce
   one unique workspace-local `dist/<version>-<release-id>/` release and install
   that same Package/Runtime snapshot into the exact closed consumer. No rebuild
   during consumer installation. Freeze source before/after publish and terminal.
2. Preserve consumer settings, user resources, import queue/history, published
   generations, old releases and unrelated JSON. Back up exact Package/lock bytes;
   change only ResDB literals plus installer-owned Runtime/launcher/active pointer.
   Retain current ownership/process/operation admission, without terminating any
   external process. Empty owned staging is not an actual residual descendant.
3. Run installed launcher ValidateOnly; human opens Unity and confirms compilation
   and Server readiness. Human performs Retry only if required. No automated
   Unity/MCP/BatchMode launch, UI control, Initialize, queue reset or fallback.
4. Reuse accepted TASK-110 admission/readiness/Observer/capture machinery and
   TASK-108 provenance. Administrative copies may adapt exact task/release/source
   binding and evidence names, not product observation policy. One evidence root
   `.codex-artifacts/task113-<unique-id>/`; no write into old frozen roots.
5. Arm exactly one attributable live Observer before asking the human to click
   First Full Index / Full Rebuild once with750s. Deadline starts at durable
   ClaimUtc; human wait before claim does not consume the budget. Preserve
   automatic budget cancellation and existing bounded terminal/cleanup grace.
6. Retain command/claim/Worker identity, original handoff bytes, profiles, timings,
   candidate-cost diagnostics, process CPU/memory samples and terminal publication,
   ack/closure, Worker exit and owned staging cleanup. Use distinct filenames for
   raw product handoff and administrative reports; never overwrite either role.
7. Compare frozen TASK-110 and new evidence after stable closure. Parent archives
   Coder Result, then independent strictly read-only Verifier checks declared
   source/release/consumer and terminal bindings, once, without SDK/test/rerun.

## Observation contract

- Keep existing profile limits/settings; width derives from actual Parser/Open
  Attempt limits under accepted TASK-112. No queue/transaction/memory/large-YAML
  setting change, source repair, new runtime timer or per-resource logging.
- Capture actual effective profile and whatever existing production receipts emit
  for Governor/Parser peaks. Do not substitute configured capacity for measured
  concurrency. If existing operational output omits a peak, mark it unavailable;
  CPU utilization and timing overlap are supporting evidence, not exact Parser count.
- Report Inventory and preparation separately, then route-build wall intervals,
  per-attempt Provider totals, Writer work/waits and finalization/publication where
  available. Under parallelism cumulative per-attempt time may exceed elapsed wall
  time; do not add nested/parallel totals or treat them as wall-time shares.
- Source/record/Fact counts and bytes are essential workload context. Queue wait is
  producer backpressure; collection wait is consumer input wait, not SQL work.
  Process CPU deltas use identity-matched Worker samples, not Service lifetime CPU.
  Working-set peak and sampled values retain their distinct meanings.
- If the run completes, capture actual validation/finalization/publication tail
  and full wall time. If stopped, label unreached stages unknown and the index
  incomplete. Publication plus command closure establishes successful full-index
  lifecycle; a candidate ID or progress counter alone does not.
- Preserve sampled gaps and environmental/workload differences. No exact total
  speedup, isolated TASK-112 causal claim, or linear completion forecast is required.
- A partial but safely closed750s diagnostic is eligible for source-bound lifecycle
  review. It does not pass complete-index or <=600s acceptance. Do not silently
  extend the budget or start a second run.

## Verification and stop rules

- Publish command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId <unique-task113-id>`.
  Inspect supported modes before execution; no speculative offline/online retry.
- Existing `Verify-Distribution.ps1 -RuntimeRoot <release>/runtime/win-x64
  -ExpectedVersion <version>` and the release-packaged
  `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release>
  -ProjectRoot <zt-client> -Activate`.
- Installed `<zt-client>/Library/ResDB/runtime/Start-UnityResDBMcp.ps1
  -ProjectRoot <zt-client> -ValidateOnly` plus accepted readiness/Observer/capture.
  Record exact actual commands, original errors, inventories and receipts.
- Every SDK entry, including probes, forces
  DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false and uses existing isolated environment
  comparison/restoration. No persistent User/Machine/PATH configuration writes.
- One publish/install attempt, one Observer and one human-started750000ms run.
  Stop on first delivery/admission/source drift/ownership/evidence or cleanup
  failure; no automatic repair, retry, rearm or replacement. Preserve original
  evidence and return to User. Notify if release preparation exceeds10 minutes.
- Human owns reopen, compilation, Start and necessary Cancel. Current human close
  confirmation applies to installation; old session confirmations are not reused.
  If human reopens before install, require a new close confirmation.
- Agents may read only administrative statuses/settings/receipts/metrics; no
  private Assets/Dataset/resource bodies or SQL. Only the authorized normal product
  run reads its existing scope. No external-process kill to satisfy admission.
- No source/tests/contract optimization, generated revalidation, FixtureProject or
  Codex config change, AIServer query, Git mutation, remote publish or historical
  cleanup. Coder appends Result; Parent owns ROADMAP and Verifier report transport.

## Acceptance and verdicts

- Source365/release/install/consumer binding consistent; protected state retained.
- Current closed admission, human reopen/compile, live Observer before Start and
  exactly one750s command/Worker attributable.
- Safe terminal/ack/closure/exit/cleanup with original initiating result preserved.
- Evidence includes workload and honest unavailable fields; concurrency, critical
  path transfer, complete-index and <=600s conclusions remain independently stated.
- Independent stable-result review completes without test rerun or expanded audit.
- Functional: PASS | FAIL | BLOCKED | INCONCLUSIVE.
- Evidence: COMPLETE | WARNING | PARTIAL | DEFERRED.
- Missing key release identity, damaged state or false success fails functional
  acceptance. Budget stop/unavailable noncritical sample is an evidence limitation,
  not automatic product failure; incomplete index/600s is explicitly reported.

## Result

### Coder stable result, 2026-10-17

- Functional: **PASS for delivery identity and one safely closed bounded
  diagnostic lifecycle only**. This does not accept a complete published index.
- Evidence: **WARNING**. One transient Service-status sample read gap is retained;
  actual Parser/Governor concurrency peak is not emitted in existing operational
  receipts. Partial traversal and combined source changes limit attribution.
- Complete index: **NOT MET / cancelled / not published**.
- <=600s: **NOT MET**. No completion-time forecast is made.
- Role settings: main native model and reasoning inherited without override;
  actual model/reasoning metadata is unavailable to the Coder interface.

#### Delivery and protected state

Evidence root: `.codex-artifacts/task113-zt-20261017a/`.
Unique release: `dist/0.3.0-preview.1-task113-zt-20261017a/`.

- Current human closure confirmation preceded installation. Accepted admission
  found no matching target process, no claims/requests, stopped Service lease and
  empty standard staging roots. The same admission was repeated immediately
  before installation; no process was terminated.
- One online Publish, explicit `Verify-Distribution.ps1`, packaged Install and
  new installed launcher ValidateOnly each exited0. No offline retry or generated
  acceptance rerun occurred. SDK entry environment forced
  `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`; persistent environment stayed unchanged.
- Source365 matched TASK-112 repair-final's exact complete input set before
  publication, after publication and at terminal. Aggregate digest remained
  `5c822e469c18c272f1b3d9bfea057b3deb7d86b28ed9641daad435ab58c361da`.
- Release manifest SHA256:
  `55c66cd638f8f836ed9995b3bee305f29bdc6966cc3da402525366d0b105d3e3`.
  Runtime manifest SHA256:
  `62b71dd49624d42d551aeb1e233697fb7e2f55bb9d7c0c325b0c3536533de7d0`.
  Package143 and Runtime244 files matched release/installed inventories.
- Exact original Package/lock, pointer, launcher and settings bytes were backed
  up. Only one ResDB reference literal changed in each consumer JSON; all other
  bytes were retained. Before/AfterInstall administrative preservation PASS;
  old selected Runtime inventory and prior releases/generation remained intact.
- Postrun release/installed inventory and69 protected dirty repository file
  checks PASS before this authorized Result append. Settings, launcher and active
  Runtime pointer remained bound. No FixtureProject/config cleanup or Git mutation.
- The inherited admission template's `original_attempt_errors` contains two
  TASK-110 historical errors, not TASK-113 attempts. Current `original_error` is
  null and receipts are not rewritten. See
  `administrative-provenance-clarification.md` in the evidence root.

#### Human handoffs and terminal lifecycle

- Parent relayed actual human reopen confirmation: no compile errors, Server
  ready. Read-only named-pipe status succeeded with the new installed Service.
- One Observer armed at `2026-10-17T12:26:09.3261966Z`, tool session14109 returned
  running with fresh arm output. Live proof was archived before Parent requested
  Start. Human then explicitly reported750s configured and one click.
- Command: `9e9362ec-0fd7-4080-8065-ce5f30e5ecca`.
  Job: `job-9e9362ec0fd740808065ce5f30e5ecca`.
  Worker launch: `04d1d57b-9635-4367-bf2b-de5996b0b22b`; PID30536 with matching
  start identity and installed executable. One launch / maximum one Worker.
- Durable claim was `2026-10-17T12:28:45Z`; budget750000ms;
  deadline Unix milliseconds1792240875000. Preclaim human wait was excluded.
- Product outcome `cancelled`, initiating code `stop_budget_expired`, timeout
  classification at `parsing_provider`. First cancellation source
  `run_budget_expired`; no manual Cancel, second Start, rearm or runtime retry.
- Result elapsed749242ms; Worker timing749.2816344s; Service job749.8622391s.
  Observer closure detection at762.409s reflects sampling delay, not a budget
  extension. Observer exited0 after26 samples.
- All15 terminal digest/job/launch/claim/deadline checks passed. Ack and lifecycle
  are bound, claim retired, Worker exited, staging/fast-staging remained empty,
  and no active generation was created. Unity/Service were left open for User.
- Raw product handoff is `terminal-product-handoff.json`, SHA256
  `d8b264b9bb82f1efa1bffaef525a51d7be369fbeec3e577fd81708d00514ce84`.
  Administrative handoff is the distinct `coder-terminal-handoff.json`.
- Sample16 retained the original transient Service-status Open/file-not-found
  error during atomic replacement. Worker sample remained identity-valid;
  subsequent normal samples and terminal capture succeeded. No sample was retried
  or overwritten. Internal memory diagnostics retained374 observations and two
  unavailable boundary observations with `status=partial`.

#### Frozen TASK-110 comparison and interpretation

TASK-110 Attempt4's59-file freeze was checked unchanged; its original-byte
handoff supplement matches the historical result digest. Current profile limits
and `defer_large_yaml` match that baseline. This is a combined TASK-111 plus
TASK-112 comparison, not isolated proof of parallelism benefit.

| Metric | TASK-110 | TASK-113 |
|---|---:|---:|
| Processed / total | 74253 / 133989 | 70572 / 133989 |
| Ordinary completed | 60681 | 59091 |
| Identity-only completed | 13572 | 11481 |
| Facts | 1277591 | 1264021 |
| Ordinary declared source bytes | 8752573769 | 8315922255 |
| Actual source-read bytes | 8749901145 | 8301656448 |
| Manifest baseline seconds | 37.4412996 | 43.5141300 |
| Preparation total seconds | 158.429976 | 163.368529 |
| Collection/classification/meta seconds | 152.286259 | 157.226392 |
| Sort/persist seconds | 5.469830 | 5.374642 |
| Readback seconds | 0.673887 | 0.767495 |
| Provider core cumulative seconds | 467.035357 | 912.383594 |
| Writer work cumulative seconds | 79.721855 | 79.855591 |
| Producer queue-wait cumulative seconds | 39.685194 | 92.759062 |
| Consumer input collection-wait seconds | 509.837377 | 498.677438 |
| Bridge synchronous-wait cumulative seconds | 24.235756 | 49.621667 |
| Worker lifetime peak working set bytes | 534245376 | 714256384 |

- New run processed3681 fewer records (-4.96%) and13570 fewer Facts (-1.06%)
  under the same explicit budget. Different partial byte/route mixes, preparation
  duration, caches and environment prevent treating these as exact regression or
  equal-workload speedup measurements. This run establishes **no overall speedup**.
- Identity-matched Worker CPU windows ending at samples9–25 average about1.85
  cores versus1.04 historically; current maximum window about1.98. These include
  Parser, Writer and other threads. Increased CPU use and overlapping accumulated
  route/Provider time are consistent with parallel execution, but actual Parser
  or Governor peak remains **unavailable**, not inferred to equal configured2.
- Provider core912.38s and ordinary-route inclusive1015.82s are accumulated across
  overlapping attempts; neither is wall time. The candidate build wall interval
  was705.703158s, with preparation nested. No parallel/nested timers are summed.
- Writer work stayed near80s while cumulative producer waits increased; these
  observations alone do not prove Writer is the new dominant bottleneck or that
  a larger queue would help. Consumer collection wait is input wait, not SQL work.
- Worker lifetime peak was about681.2MiB against the existing2GiB limit. Sampled
  Worker working-set peak was651644928 bytes; internal bounded memory samples
  peaked709398528 bytes. No memory-pressure warning/stop was recorded. OS memory
  differed from baseline; none of these is a continuous job-only peak measurement.
- Candidate validation, finalization-to-publication and successful publication
  tail were not reached. Their costs remain unknown; complete-index correctness
  and completion performance are not established by safe budget cancellation.

Primary receipts: `frozen-source-binding.json`, `source-terminal-binding.json`,
`publish-result.json`, `verify-distribution-result.json`, `install-result.json`,
`admission-result.json`, `preserve-beforeinstall.json`, `preserve-afterinstall.json`,
`observer-live-before-start.json`, raw `terminal-*.json`, `terminal-summary.json`,
`final-state.json`, `postrun-integrity.json`, `comparison.json` and
`coder-terminal-handoff.json`. `final-evidence-inventory.json` freezes the exact
stable evidence set for independent review.

### Independent read-only review — 2026-10-17

Functional **PASS**, limited to delivery binding and one safely closed bounded
diagnostic; Evidence **WARNING**. No actionable finding or BLOCKER. Full index
**INCOMPLETE / NOT MET / NOT PUBLISHED**, <=600s **NOT MET**, no overall performance
benefit proved. Parent appends this report after Verifier stopped; frozen Coder
card hash refers to its original pre-review version and remains immutable.

Independent evidence confirmation:

- Stable Coder card SHA256
  `55b013a67359661b356ee387d63015969543d292613891f6323566aff505a5e4`;
  93-file inventory SHA256
  `d76e9894a8ab939b13055070af47a932ae799ca045455ead5d8947c699dbdf18`.
  All frozen lengths/hashes match. Current365 source inputs match TASK-112's
  repair-final definition and aggregate
  `5c822e469c18c272f1b3d9bfea057b3deb7d86b28ed9641daad435ab58c361da`.
- Unique release task113-zt-20261017a Package143 files, Runtime244 files and
  installed Runtime match inventories. Release/runtime manifest digests match
  provenance. Consumer Package/lock, pointer, launcher/settings bindings agree;
  backed-up Package/lock differ only by one ResDB literal each.
- Publish/distribution verify/install/installed ValidateOnly exit0; SDK guards and
  persistent environment receipts agree. Protected deltas are Parent's authorized
  roadmap/Result appends; no unexplained change, old release metadata retained.
- Human close/install/reopen/compile/Server-ready handoffs are attributable.
  Observer armed12:26:09.3261966Z, running session14109/fresh output precede Start
  and claim12:28:45Z. Command9e9362ec-0fd7-4080-8065-ce5f30e5ecca, job and launch
  04d1d57b-9635-4367-bf2b-de5996b0b22b match; one launch/maximum one Worker.
  Claim-based750000ms budget and deadline1792240875000 are correct.
- Independent handoff/result/cost/lifecycle/ack/Worker/job digest and identity
  checks succeed; original raw files match frozen copies, product/admin handoffs
  are distinct without overwrite. Cancelled/stop_budget_expired, first source
  run_budget_expired at parsing_provider is the genuine result, not publication.
  Ack/claim/request retirement, Worker exit, both empty staging roots and absent
  active-generation confirm safe closure. Worker749.2816344s/Service749.8622391s
  are distinct from Observer762.409s detection delay, not a budget extension.
- TASK-110's59-file freeze and original handoff supplement match; execution
  profile matches including defer_large_yaml=true. Counts/bytes/times match raw
  results: current70572 records/1264021 Facts versus74253/1277591 baseline.
- All identity-matched Worker CPU windows independently recompute; weighted
  samples9–25 average1.039 ->1.852 cores, maximum current1.983. This includes
  Parser/Writer/other threads, not an actual Parser peak.
- Provider912.383594s/ordinary-route1015.818340s are overlapping accumulated work,
  not wall time; candidate705.703158s includes preparation. No erroneous sum.
  Writer79.86s/producer wait92.76s alone do not prove Writer is the bottleneck;
  collection wait is input wait. Lifecycle peak681.2MiB stays distinct from
  sampled/internal peaks and is not claimed continuous job-only memory coverage.

Warnings retained without repair:

- Sample16 original Service-status Open/file-not-found gap; valid Worker identity,
  later/terminal captures succeeded. Memory diagnostics partial:374 observations,
  2 unavailable, not continuous full coverage. Actual Parser/Governor peaks are
  unavailable in current operational receipts.
- Two inherited TASK-110 historical errors are separately explained; current
  original_error=null. Original receipts remain intact.
- Partial work/cache/environment and combined source changes prohibit exact
  regression ratios, isolated TASK-112 gains and linear completion forecasts.
  Validation/publication tail was not reached and remains unknown.

Verifier performed read-only administrative/evidence checks: no edit, SDK/build/
test, product control, private-resource/SQL read or expanded code audit. Native
main model/reasoning inheritance, no override; actual metadata unavailable.
Both roles stopped; no automatic repair, tuning or rerun follows.

Completed: authorized delivery/diagnostic/review; no pending finding.
Next actor: User/Planner
Next action: discuss why increased CPU did not produce observed throughput gains.

## Next

- Actor: User/Planner
- Action: Return to structural attribution before selecting another optimization
  or operation. Full-index and <=600s goals remain unmet separately.
