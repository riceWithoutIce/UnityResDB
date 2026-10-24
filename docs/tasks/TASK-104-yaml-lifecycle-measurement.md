# TASK-104: YAML lifecycle representative measurement

## Status

DONE

- Parent task: TASK-103, source/generated DONE with User acceptance of
  Functional PASS / Evidence PARTIAL and its recorded limitations.
- Consumer: `F:\work\ZT\Client`.
- User authorized local release/install and one bounded measurement on
  2026-10-16 with "同意授权". Human close/reopen/Start/Cancel remain explicit.
- Active actor: none; independent operational review PASS / WARNING on
  2026-10-16. The diagnostic task is complete; Full Rebuild remains cancelled,
  incomplete and not published. Initial readiness failure and human recovery
  remain retained below.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: source/release identity, consumer installation, command
  lifecycle, nested performance and memory evidence require cross-layer review.
- One sole-writer Coder, followed by independent read-only Verifier after a
  stable result. Parent waits through human handoffs and terminal completion.

## Objective

Publish and install the accepted TASK-103 implementation, then measure one
human-started ZT Full Rebuild with existing diagnostics. Compare ordinary YAML
Provider/Bridge/Writer work, preparation, progress and memory with TASK-102.
Report valid diagnostic evidence separately from full-index publication and
the <=600s product target; a budget-cancelled run cannot satisfy that target.

## Frozen source and release

- Required runner source identity:
  `7baf61f4051531c5cf2bd3fd2a6efb690c4d9ca19e9c8e0fc86a528a2595ff6c`.
- Source/generated evidence: TASK-103 original run `20261016T023847329Z`,
  primary 16/16 with historical full-chain PARTIAL; repair run
  `20261016T025714461Z`, targeted 3/3 and zero-warning/error graphs.
- User accepted staged evidence and independent review; no additional source
  acceptance run or retrospective rewriting is needed for publication.
- Publish one workspace-local release under `dist/<version>-<release-id>/`.
  Verify release/package/runtime inventories and hashes from the accepted
  source using existing guarded publishing tooling. Preserve older releases.

## Scope and sequence

1. Prepare one local release without modifying implementation/config policies.
   Verify source identity before/after publication, exact manifest inventories
   and installed entry-point provenance. Capture original failures.
2. Only after human ZT-closed confirmation and no attributable target-owned
   active Service/Worker/index operation, install/activate that same release.
   Change only ResDB package reference, matching lock and project-local Runtime
   pointer through existing installer; retain exact backups/deltas and data.
3. Ask human to reopen ZT, wait for clean compilation, then perform read-only
   binding/config/profile/Service/Runtime identity checks. Human Service Retry
   may be requested if required; do not execute Initialize/reset implicitly.
4. Prepare the existing bounded observer before human Start. Observer readiness
   must be explicit, and admission time must accommodate the human response;
   do not consume the run budget before durable command ClaimUtc. Bind exactly
   one command/launch. Do not silently leave a real run unobserved.
5. Human starts exactly one First Full Index/Full Rebuild with `750000ms` stop
   budget. Preserve v2 scope, exclusions, large-YAML deferral, scheduling,
   capacity, memory policy and current UI. No parameter tuning in this task.
6. Observe to safe terminal and cleanup. Capture original command ClaimUtc and
   deadline, preparation spans, candidate progress/workload, ordinary Provider
   core/Bridge/finalization, Writer/commit/queue intervals, memory, terminal
   reason, publication/active state, ack/command closure and Worker exit.
   If budget expiry requires human Cancel, ask at the boundary. Unavailable
   Cancel or unresolved cleanup returns to User without forced termination.

## Constraints and non-goals

- One release/install attempt and one real run only; stop on first relevant
  publication/install/readiness failure, source/identity drift, ownership
  uncertainty, protected-state impact, terminal failure/crash/cancellation or
  unusable evidence. No automatic retry or replacement run.
- Human owns Unity close/reopen and Start/Cancel; agents do not launch Unity,
  BatchMode, click controls, submit equivalent indexing commands, terminate
  processes, or reconnect/reconfigure MCP. A read-only process identity check
  is permitted; unrelated processes do not become admission blockers.
- No production/test/tooling implementation changes, new instrumentation,
  metrics semantics, schema/route/exclusion/resource/concurrency changes, UI,
  SQL/private resource/Dataset scans, or AIServer Memory/Wiki. Existing
  project-local settings/status/command/receipt/metrics are allowed bounded
  operational evidence, not permission to enumerate Assets or resource bodies.
- No clearing databases, queues, historical evidence, older releases or
  FixtureProject/local Codex state. No persistent environment/PATH writes.
  No Git stage/commit/push or full regression. Preserve all existing dirty work.

## Acceptance and Gate Classification

- Diagnostic verdict covers release/install binding, attributable run and
  retained metrics, terminal/cleanup evidence and independent review.
- Separately report Full Rebuild as COMPLETE/PUBLISHED, CANCELLED, FAILED,
  INCOMPLETE or UNRESOLVED. Counts/Manifest completion are not publication.
- Compare TASK-102's preparation `173.878288s`, collection `163.225597s`,
  65981/133989 progress and ordinary Provider core `451.988926s`, Writer
  `119.309566s` with explicit workload/order/cache/load/partial-run limitations.
  Nested and parallel times must not be summed; source_read excludes wrapper
  hashing/decoding CPU and Provider core is not isolated YAML parser CPU.
- Report byte throughput as well as resource counts and separate peak memory
  scopes. Do not extrapolate exact completion ETA or assert a performance PASS
  from partial processing. <=600s requires actual correct atomic completion.
- Functional verdict: PASS / FAIL / BLOCKED / INCONCLUSIVE.
- Evidence status: COMPLETE / WARNING / PARTIAL / DEFERRED.
- Missing external readiness is scoped admission status, not proof of a new
  product defect. Original failures and partial evidence remain immutable.

## Verification

- One existing local publisher:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId <task104-unique-id>`.
- Existing `Verify-Distribution.ps1` on that release; use its real parameters
  from the script, recording exact command and exit. Existing packaged
  `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release> -ProjectRoot F:/work/ZT/Client -Activate`
  only at the closed-project gate.
- Use the exact existing TASK-102 read-only readiness/observer mechanism after
  inspecting its bounded direct script/parameters, recording exact invocation.
  Do not create another runner or start a new acceptance test chain.
- Release preparation checks expected <=10 minutes; notify if exceeded and
  do not broaden work. Real run is explicitly allowed up to750s plus existing
  bounded cancellation/cleanup grace. Human waiting is not permission for
  another operation or indefinite polling.
- Independent Verifier reviews stable release/operational evidence once,
  read-only, no rerun or new suite. Parent persists its report. Return findings
  to User rather than requesting Coder fixes during this operational attempt.

## Result

### Coder stage receipt — resdb.coder.deep — 2026-10-16 — publication/install

- One publisher invocation completed in 76.128s, exit `0`, through the existing
  operational `Stage.ps1 -Stage Publish`. Source identity before and after was
  the accepted `7baf61f4051531c5cf2bd3fd2a6efb690c4d9ca19e9c8e0fc86a528a2595ff6c`.
  Human had confirmed ZT closed; matching Unity/Sidecar processes and claims
  were absent, owner lease was stopped and historical command was completed.
- Release: `dist/0.3.0-preview.1-task104-zt-20261016a/`, Package `143` files,
  Runtime `244` manifest entries. `release.json` SHA-256:
  `1177681cafc0c89125730fb6e6e6769431d6dbe4f5710ed2592dc9495869faeb`;
  Runtime manifest:
  `9398b484cded9b99ff7fdbaa5b049ea17b397deaff5cefa20dd0da03eb75cd8f`.
  Explicit existing `Verify-Distribution.ps1 -RuntimeRoot
  dist/0.3.0-preview.1-task104-zt-20261016a/runtime/win-x64 -ExpectedVersion
  0.3.0-preview.1` also exited `0`; publisher performed its own staged check.
- Existing packaged installer ran once with `-ReleaseRoot <release>
  -ProjectRoot F:/work/ZT/Client -Activate`, exit `0`. The two Package/lock
  ResDB reference literals were changed separately because the existing
  installer owns Runtime only; `Stage.ps1 -Stage ValidateBindings` exited `0`,
  proved unrelated Package/lock JSON unchanged, verified 244 installed hashes,
  settings preservation, pointer and launcher `-ValidateOnly` provenance.
- Consumer changes: `Packages/manifest.json` and `Packages/packages-lock.json`
  now reference this release; active Runtime selects
  `releases/task104-zt-20261016a/win-x64`, pointer SHA-256
  `8ac4c4f92b39b6d093549e2560be7b918249bb9cbbf4ae678dbbd08b63be1db0`.
  Launcher remained byte-identical. Exact pre-install backups (manifest,
  lock, pointer, launcher, settings), before/after hashes, target gates and
  original command output are in `.codex-artifacts/task104-20261016a/`.
  All 16 older installed release directories remain; total is now 17.
- Operational scripts retain originals. Owned copies change only literal
  task/release/source/output bindings: TASK100 `Stage.ps1` and
  `Capture-Terminal.ps1`, TASK102 `Readiness.ps1`, `Observe.ps1` and unchanged
  `Observer.Common.ps1`. Observer readiness filename becomes `readiness.json`;
  timing, admission and sampling behavior are unchanged. No implementation,
  test, configuration policy, resource, SQL, Unity/MCP control or Git mutation.
- Persistent environment comparisons passed in all three Stage invocations.
  Measurement/readiness/Start and performance acceptance are **NOT RUN** at
  this receipt. Human reopen and clean compilation are the next prerequisite;
  Coder remains active for the authorized handoff and one bounded run.

### Coder readiness first-failure receipt — 2026-10-16 — immutable

- Human confirmed ZT reopened without errors. Exact invocation:
  `pwsh -NoLogo -NoProfile -NonInteractive -File
  .codex-artifacts/task104-20261016a/Readiness.ps1 -CaptureName readiness.json`,
  exit `1`. At `2026-10-16T03:38:21.8900603Z`, the exact project pipe status
  request timed out; response was null. Original error:
  `Exception calling "GetResult" with "0" argument(s): "The operation has timed out."`
- Immutable bounded capture is `7754` bytes, SHA-256
  `faecdcaea65f5ace88bd38e118c09d5d764f90e4cfd0eaa4b2689299dfe58820`.
  It binds matching Unity PID `8244`, session
  `7541f20c-8583-4708-b9a0-c1d428a8de0d`, project
  `6663851e-c6e9-434c-9e01-c28391c7d981`, instance
  `da717b61cbaa220e5eb97d6bbabf65479a07e537e99ea974327b3562dd37df07`,
  config `8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`,
  unchanged `development_validation` v2 profile and TASK104 active Runtime.
- Actual Service owner PID `13008` is absent and lease is `stopped`;
  `service_ready=false`, claims `0`, requests `0`. Prior TASK102 cancelled
  command in stale status remains historical evidence, not a TASK104 run.
  No Retry, Initialize/reset, Start, Cancel, process termination, Unity/MCP
  control or second readiness check was executed by Coder.
- Functional verdict: **BLOCKED** at scoped external readiness prerequisite;
  Evidence status: **PARTIAL**. This is not evidence of a new source defect.
  Observer is **NOT ARMED**; measurement, ClaimUtc/deadline, timings/memory,
  terminal/publication/cleanup, comparison and `<=600s` acceptance are **NOT RUN**.
  Original failure remains immutable. Coder stops further checks and waits for
  User/Planner to choose one visible human Retry Service and a separately
  bounded post-Retry readiness capture, or close this operational attempt.

### Coder human readiness recovery / observer admission — 2026-10-16

- Parent relayed human clicked Retry Service exactly once and confirmed ready;
  parent explicitly authorized one post-human-Retry read-only capture under
  scope step 3. No automatic Service retry or control submission occurred.
- `pwsh -NoLogo -NoProfile -NonInteractive -File
  .codex-artifacts/task104-20261016a/Readiness.ps1 -CaptureName
  readiness-post-human-retry.json` exited `0`. Capture SHA-256:
  `19685875b70e5367ca0635b5d7993d35ede86c9681a91e1779c05cdc5c4e0a3a`.
  Raw capture binds Unity `8244`, Service `50376` with process start identity,
  the installed TASK104 executable, unchanged project/instance/config/profile,
  `service_ready=true`, claims/requests `0`, actual named-pipe `ok=true` formal
  binding and `unavailable_reason=active_generation_missing`. This is Service
  readiness for the first rebuild, not completed-index availability.
- The inherited script's final `Select-Object` display shows null fields because
  its payload is an ordered dictionary; direct inspection of the immutable raw
  capture establishes the above values. No script semantics were changed.
- `pwsh -NoLogo -NoProfile -NonInteractive -File
  .codex-artifacts/task104-20261016a/Observe.ps1 -MaximumSamples 30
  -MaximumAdmissionPolls 120` printed `Observer armed; waiting for the single
  human command.` and remained live. Its only added literal binding change is
  the successful `readiness-post-human-retry.json` filename; first failure is
  preserved. Parent was notified of explicit readiness before requesting Start.
  Admission is at most 120 polls five seconds apart; run budget starts only
  from durable lifecycle ClaimUtc/handoff, not human reply or observer arm.

### Stable Coder Result — resdb.coder.deep — 2026-10-16 — one measured run

- Functional/diagnostic verdict: **PASS** for release/install provenance,
  attributable one-command observation, terminal receipts and owned cleanup.
  Evidence status: **WARNING**: first readiness timeout was recovered only
  after one explicit human Retry Service; memory sampling is partial, one
  transient Service-status record was absent, and inherited observer elapsed
  display requires the existing authoritative-deadline normalization below.
  Full Rebuild outcome: **CANCELLED / INCOMPLETE**, **NOT PUBLISHED**.
  The product `<=600s` target is **NOT MET** by this run.
- Human confirmed an explicit `750` second budget and clicked Start exactly
  once. Command `812f1051-a114-47fc-a1a5-d3925064b128`, job
  `job-812f1051a11447fca1a5d3925064b128`, Worker launch
  `8042ba22-5246-49cc-8e41-c2323824de4a`, Worker PID `33396` and Service PID
  `50376` bind the installed TASK104 executable. Lifecycle successful launches
  `1`, maximum concurrent Workers `1`, duplicate launch rejected `false`.
  Claim SHA-256 is
  `809e92549d66e00249d3949346d562695449a209bf822b4dbbff2fdb5d96ebdb`.
- Observer armed at `2026-10-16T03:40:44.784108Z`, before the human command.
  Durable ClaimUtc is `2026-10-16T03:41:29Z`; deadline Unix ms
  `1792122839000` is `03:53:59Z` / Beijing `11:53:59`. No run budget was
  consumed while waiting for the human. First sample is `928ms` after claim;
  26 original samples span `03:41:29.9284437Z` through
  `03:54:07.8749417Z` (last normalized elapsed `758874ms`), and Observer
  exited `0` with closure observed and no binding warnings.
- Existing observer JSON date conversion gives its original elapsed/admission
  fields a `+28800000ms` offset. Raw samples are immutable; those fields are
  not used as elapsed evidence. Existing `Capture-Terminal.ps1` produced
  `normalized-sample-elapsed.json`, derived from each raw observed timestamp
  and authoritative numeric deadline minus explicit `750000ms` budget, with
  original sample hashes. Numeric deadline/remaining-budget fields were valid.
  Sample `04` has one temporarily absent Service-status file (`exists=false`);
  no sample has `read_error`, and subsequent/terminal status is valid.
- Terminal result schema `full_rebuild_result_v4`: `outcome=cancelled`,
  `reason=stop_budget_expired`, `published=false`, elapsed `749325ms`,
  processed `65699/133989`, identities `65700`, facts `1231416`, database
  bytes `0`. Both active generations are empty. Initiating stage is
  `parsing_provider`, classification `timeout`, exception absent, secondary
  attribution empty. Candidate validation and publication were unentered.
  The configured deadline, rather than memory pressure, caused cancellation.
- Lifecycle and matching cancelled ack completed at `03:53:59Z`; claim is
  retired, Worker PID `33396` is absent, Service is idle with
  `command_completion=completed` and `command_publication=not_published`.
  Both worker `fast-staging` and `staging` roots exist with `0` entries.
  Worker cancellation first observed at `749068ms` in `building_candidate`;
  Service cancellation at `749409ms` in `worker_wait`. No manual Cancel,
  termination, retry, second run, reset, or source/policy change was performed.
- One existing terminal collector invocation:
  `pwsh -NoLogo -NoProfile -NonInteractive -File
  .codex-artifacts/task104-20261016a/Capture-Terminal.ps1`, exit `0`.
  All 15 built-in digest/binding/one-launch/budget/ClaimUtc-origin checks are
  true. Result SHA-256
  `dd5ef5f460fe3f60d05fe622afdf1ccce792fb2abb8d26dc203f762bbe8780fa`;
  lifecycle `2df8c8901364933bb975564fef4179a26147a5b3f24d96d7b5808d5ce6b24948`;
  ack `47cc1033d329325e6b660f32901848c601c60d28733f37482cd5d0fd2d6780f3`.
  The top-level 60-file evidence inventory (715735 payload bytes, excluding
  the inventory itself and separately retained pre-install backup directory)
  has SHA-256
  `225231a213b1ee583775637936ce2a0847940dcbe74a4fade10c111a45f540ac`.

Candidate diagnostics are v3 and `partial=true`; preparation completed one
Publish invocation for the same `133989` observations. These are diagnostic
intervals with explicit owners, not mutually exclusive wall-time slices:

| Metric | TASK102 | TASK104 |
| --- | ---: | ---: |
| Manifest preparation total (s) | 173.878288 | 187.020691 |
| Collection/classification/meta (s) | 163.225597 | 179.256432 |
| Sorting/persistence (s) | 9.839279 | 6.554162 |
| Readback validation (s) | 0.813412 | 1.210096 |
| Ordinary YAML entered / completed | 56988 / 56987 | 56853 / 56852 |
| Ordinary YAML route source bytes | 6512340118 | 6352574055 |
| Ordinary YAML route inclusive (s) | 484.975923 | 473.527552 |
| Ordinary Provider core (s) | 451.988926 | 438.530812 |
| Bridge publication inclusive (s) | 18.098072 | 18.163711 |
| Bridge synchronous wait (s) | 13.678298 | 15.328730 |
| Identity/meta finalization (s) | 10.438783 | 11.525801 |
| Aggregator Writer (s) | 119.309566 | 119.399063 |
| Aggregator transaction (s) | 2.251490 | 2.200765 |
| Aggregator commit (s) | 19.184533 | 19.138180 |
| Aggregator queue wait (s) | 21.075073 | 24.560625 |
| Source-read bytes | 6511806848 | 6352222390 |
| Source-read measured interval (s) | 22.845287 | 20.827235 |
| Route bytes / route nested time (MiB/s) | 12.806103 | 12.793948 |
| Route bytes / Provider core time (MiB/s) | 13.740716 | 13.814962 |
| Read bytes / source-read interval (MiB/s) | 271.834753 | 290.866807 |
| Completed ordinary resources / route nested s | 117.504802 | 120.060596 |
| Total processed / observed Manifest | 65981 / 133989 | 65699 / 133989 |

- TASK104 identity-only route completed `8847` in `3.943832s`; large-YAML v4
  and deferred-large-YAML routes were zero in this partial run. Provider wrapper
  `parser_provider` measured `475.485256s`; this differs from Provider core by
  design. Writer batches `291236`, transactions/commits `37912`, queue waits
  `12872`, capacity waits `0`. Do not add nested route/core/wrapper/Bridge/
  Writer/commit/wait intervals or parallel totals as wall time. `source_read`
  excludes wrapper hashing/decoding CPU; Provider core includes reader and
  diagnostics and is not isolated YAML parser CPU. Bridge wait includes
  synchronous resumption rather than measuring queue-only delay.
- Worker timing is valid at `10000000Hz`: total `7493715298` ticks,
  bootstrap `845719`, Manifest baseline `489538654`, incomplete candidate
  build `7003327478`, terminal write/cleanup `3447`. Service/job total is
  `7499148061` ticks, Worker wait `7497115276`, convergence `309153`.
  Candidate-cost timing independently reports `7003773534` candidate ticks;
  its preparation total and detailed phases are nested in that owner interval.
- Baseline comparison limitations: source bytes and processed route/resource
  counts differ, and order/cache/system load were not controlled. Both runs
  stopped during ordinary YAML, before full validation/publication. TASK104
  Provider core absolute time is lower, while preparation is higher and Writer
  nearly unchanged; the similar per-byte route rates do not prove an end-to-end
  improvement. No exact completion ETA or performance PASS is inferred.

Memory scopes are retained separately; no continuous/global peak is claimed:

| Memory scope (bytes) | TASK102 | TASK104 |
| --- | ---: | ---: |
| Result/Worker process-lifetime peak working set | 540741632 | 523653120 |
| Incident sampled Worker working-set peak | 531566592 | 515608576 |
| Incident sampled Worker private peak | 574062592 | 528125952 |
| 30-second Observer sampled Worker working-set peak | unavailable | 318500864 |
| 30-second Observer sampled Worker private peak | unavailable | 274780160 |

- TASK104 incident evidence is `partial/unavailable_observations`, `374`
  samples with `2` unavailable (prelaunch Worker not bound and postexit Worker
  unavailable). Incident Unity WS/private peaks `4442443776/4227579904`,
  Service `74743808/36392960`; minimum system available physical
  `4978683904`, minimum commit headroom `7900008448`. Observer has 26 Unity/
  Service and 25 Worker process samples; Observer Unity WS/private peaks
  `4442034176/4227186688`, Service `67940352/27918336`, minimum available
  physical `5024149504`, commit headroom `8299843584`. These differing sample
  schedules and process-lifetime scopes must not be merged into one peak.
- Exact consumer backup/deltas, release/source inventories, unchanged settings,
  launcher/runtime hashes and persistent-environment checks are the retained
  publication/install receipts above. Older releases/data/history and dirty
  Fixture/local configuration were preserved; no implementation/tests/schema/
  policies or Git state were mutated by this operational work.
- **NOT RUN**: complete Full Rebuild, candidate validation/atomic publication,
  post-publication queries, Unity/MCP/device/visual acceptance, source test
  repeat, full regression, second release/install/run, performance PASS and
  independent Verifier review. Source/generated TASK103 PARTIAL acceptance was
  not rerun or retrospectively changed.

Completed: one local release/installation, explicit human reopen and Service
Retry, one live-observed human Start through cooperative budget cancellation,
bound terminal metrics and safe cleanup. Coder snapshot is stable.
Next actor: Verifier via parent.
Next action: one independent read-only review of frozen TASK104 release/install/
operational evidence only; no repair, rerun or scope expansion.

## Next

- Actor: User/Planner.
- Action: Discuss the retained diagnostic comparison and next attribution scope.
- Gate: No second run, repair, commit/push or complete-index/performance
  acceptance is implied. Future operations require their corresponding grant.

### Independent operational Verifier — 2026-10-16

Functional verdict: PASS for TASK-104 release/install, binding, diagnostic
observation and safe terminal. Evidence status: WARNING. No BLOCKER or finding
requiring current repair. Full Rebuild remains CANCELLED / INCOMPLETE,
NOT PUBLISHED; the <=600s product target is NOT MET.

- Independent read-only review verified all 331 frozen source file hashes,
  143 Package and 244 Runtime files. All 60 retained evidence files (715735
  bytes) match the evidence inventory. Five pre-install backups and installed
  bindings match receipts; manifest/lock differ only in the two authorized
  ResDB references. Launcher/settings remain unchanged; pointer selects TASK104.
- Human close, clean reopen, one Retry and one 750s Start are supported by
  direct original user text relayed from the parent thread. No independent UTC
  timestamps for those messages are claimed. Initial readiness timeout and
  successful post-human-Retry capture are separately retained.
- Command `812f1051-a114-47fc-a1a5-d3925064b128`, Worker `33396`, launch
  `8042ba22-5246-49cc-8e41-c2323824de4a` bind installed TASK104 executables.
  Successful launches and maximum concurrent Worker count are both one.
  ClaimUtc 03:41:29Z plus 750000ms equals 03:53:59Z / Beijing 11:53:59.
  Observer was armed before claim. All 26 sample hashes and normalized elapsed
  values were independently recomputed: 928ms through 758874ms. The original
  observer elapsed field has a uniform +28800000ms error; numeric normalization
  is valid and does not alter the command's budget. The display issue remains
  a FOLLOW-UP, not an invitation to change this operational attempt.
- All 15 terminal binding checks and retained-copy hashes match. Terminal
  outcome cancelled/stop_budget_expired, elapsed749325ms,65699/133989,
  published=false; candidate validation/publication were not entered. Matching
  ack/lifecycle closed, claim retired, Worker exited, both staging directories
  empty and Service idle. Frozen evidence suffices; no extra live check needed.

| Metric | TASK-102 | TASK-104 |
| --- | ---: | ---: |
| Preparation seconds | 173.878288 | 187.020691 |
| Ordinary Provider core seconds | 451.988926 | 438.530812 |
| Writer seconds | 119.309566 | 119.399063 |
| Ordinary route bytes | 6512340118 | 6352574055 |
| Ordinary route MiB/s | 12.806103 | 12.793948 |
| Processed / total | 65981 / 133989 | 65699 / 133989 |

Provider absolute time decreased with processed byte volume; preparation
increased, Writer was effectively unchanged, and ordinary-route byte throughput
was similar. Partial runs and uncontrolled order/cache/load do not establish
overall speedup, complete ETA or performance PASS. Provider/wrapper/Bridge/
Writer/commit/wait intervals are nested or parallel, not additive. source_read
excludes wrapper hashing/decoding and is not total read or parser CPU cost.

Evidence warnings: sample04 lacks Service status; all samples have no read_error.
Incident memory is partial (374 samples / two unavailable); observer contains
25 Worker process samples. Lifetime peak523653120 bytes, incident WS/private
peaks515608576/528125952, and observer peaks318500864/274780160 have different
scopes and cannot be merged into a continuous/global peak.

Verifier performed no writes, build/test reruns, new measurement, Unity/MCP,
SQL/resource scan or cleanup. Parent persisted this report. Diagnostic task is
closed; no user acceptance of a complete index or performance goal is claimed.
