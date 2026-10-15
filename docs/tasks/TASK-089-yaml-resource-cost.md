# TASK-089: YAML resource sampling and buffer cost

## Status

DONE

- Parent task: `TASK-088-producer-critical-path-attribution`
- Active actor: `resdb.verifier.deep`
- Active writer: none
- Dispatch status: `accepted_pass`
- Date: `2026-10-12`
- Authorization: User explicitly authorized execution on 2026-10-12;
  bounded implementation/validation and serial Coder/Verifier are active.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: changes cross Reader/Worker resource ownership and must
  retain cancellation, file integrity, truthful telemetry and paired evidence.

## Objective

Implement the agreed first optimization of ordinary YAML processing: Worker
owns process/system resource protection; Reader avoids redundant hot-path
process queries; locked text completion avoids unconditional large allocations.
Complete implementation, correctness checks and same-input performance comparison
in one task, without further causal-instrumentation tasks or producer batching.

TASK-088 observed ordinary route totals of 17.94-20.18 seconds for 512 generated
YAML records, versus Provider intervals of 8.58-9.77 seconds. This difference
does not identify one cause. Source inspection identified repeated process
working-set queries across Reader and Worker, and an unconditional 65536-char
completion buffer (approximately 128 KiB) even after parser EOF. These are
concrete optimization candidates, not proven explanations of the whole gap.

## Scope

- `Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/StableFileReader.cs`
  and `LockedSourceTextSession.cs`, plus minimal directly required telemetry/
  reader helpers: remove redundant process queries from Worker-owned reads and
  allocate/reuse drain buffers only when unread decoded text remains.
- `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  and minimal direct production-route/session wiring: centralize Worker resource
  sampling and keep per-file input/cancellation checks cheap.
- Direct focused fixtures, Harness selector/report wiring and
  `Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`, plus minimal shared
  validation helper changes required for attributable baseline/optimized builds.
- Paths above are under `Packages/com.rice.unity-resdb/`. This task's Result,
  narrowly required resource/telemetry contract clarification and roadmap.
  Preserve unrelated dirty state and historical task cards/evidence.

## Frozen resource responsibilities

- Worker owns memory, working-set, CPU, disk and candidate-size enforcement.
  Reuse existing HeartbeatIntervalMilliseconds: production profile currently
  250 ms, generated production fixture 100 ms. Do not change those intervals,
  budgets, heartbeat semantics or introduce user settings in this task.
- Startup, pre-publication and existing required terminal boundaries may force
  an immediate sample. Periodic/elapsed-time-gated sampling performs expensive
  system queries; per-file checkpoints observe cancellation, recorded failure
  and arithmetic input/size admission without unconditionally resampling.
- Resource detection is sampled, with nominal delay governed by that interval
  plus scheduler/query latency; no hard scheduling guarantee or instantaneous
  peak guarantee. Once a failure is recorded, checkpoints fail promptly with
  the original reason. A sampling failure must not silently disable protection.
- Reader owns content consumption, UTF-8 validity, hashing and file identity;
  Worker-owned source and meta reads must not independently query process
  working set at every start/EOF/chunk boundary. Standalone Reader diagnostics
  may explicitly retain their existing observation mode where required; no
  production user-facing legacy branch or duplicated protection controller.
- Do not report unsampled per-file peaks as exact zero or claim a Worker-wide
  observation belongs to one file. Preserve current consumers' meaning, or
  document availability/sampling semantics on the directly affected telemetry
  surface. An incompatible shared schema change returns to Planner.

## Frozen completion behavior

- EOF already observed by the decoded reader must not allocate an unconditional
  65536-char drain buffer. When decoded text remains, acquire a bounded reusable
  buffer and return it on success, failure and cancellation; no source reopening,
  second full pass or retained full content.
- Preserve prefix replay, UTF-8 decoding, complete content hash, full-length
  verification, source/meta handle and path identity checks, initial/final
  fingerprint checks, partial-reader drain, cancellation and existing outcomes.
  Raw stream EOF is not proof that decoded buffered characters were consumed.
- No removal/consolidation of correctness or reparse checks, parent-directory
  caching, parser/route concurrency change, SQLite policy change, producer/writer
  batching/default activation or large-YAML strategy change in this task.

## Acceptance Criteria

- [ ] Resource probes have one Worker enforcement owner; generated checks prove
      periodic sampling still occurs, checkpoints react to recorded failure,
      forced boundaries sample, and cancellation/input checks stay prompt.
- [ ] Worker-owned Reader paths avoid duplicate process probes; telemetry is
      truthful about sampled/unavailable peaks and direct consumers remain valid.
- [ ] Completed and partially consumed readers retain identical canonical content,
      strict UTF-8/hash/identity/length outcomes. EOF avoids the unconditional
      buffer; partial drain/cancellation/failure returns reusable buffers.
- [ ] Both locked Harness and Production Release graphs build with zero warnings/
      errors and existing output checks pass; test dispatch remains Harness-only.
- [ ] Baseline and optimized comparison uses the same immutable generated 512
      ordinary YAML + 64 identity-only workload with producer batching disabled
      for all samples. ABBA is original/optimized/optimized/original, with fresh
      candidates, equal canonical/count results and equal diagnostics settings.
- [ ] Durable report retains candidate and route wall times, CPU, allocated bytes,
      GC counts, resource sampling frequency/availability and measurement limits;
      paired/aggregate deltas survive owned cleanup and bind exact source/builds.
      Fewer probes or allocations alone is not a performance acceptance claim.

## Verification

Proposed focused entry (implement within existing wrapper):

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-resource-cost -RunId task089-initial-20261012 -HardTimeoutSeconds 600`

One serial chain runs the meaningful focused resource/reader correctness cases,
the unchanged 11 Candidate Cost adjacent cases, then the four comparison samples.
Coder records the exact primary case list/count before running; do not assert
historical producer case counts prove the newly changed Reader behavior.

Use a frozen pre-edit baseline build or a scoped Harness-only comparison control
to retain original behavior faithfully. No fake delays, synthetic parser,
historical timing substitution, direct SDK bypass or production user mode.
Capture attributable build/source identities; clarify method in Coder Result.
No independent overhead experiment or extra production run is required.

Proposed allowance: one initial and at most one in-scope compile/wiring/fixture
corrective chain, each hard 600 seconds, cumulative 1200 seconds. Corrective id:
`task089-corrective-20261012`. Stop each chain on first actual failure, timeout,
drift, ownership/evidence/cleanup/environment failure. Semantic conflicts,
incompatible telemetry or exceeded scope return to Planner; no third chain,
blind retry or success rerun. Preserve immutable receipts and report prefixes.

Stable complete Coder PASS and released writer admit independent read-only
Verifier under one execution grant. Negative/inconsistent performance is a
complete result if correctness and evidence gates pass; explicitly distinguish
functional PASS from demonstrated benefit and any deployment recommendation.

## Constraints and Gate Classification

- Generated validation only. No Unity/MCP/BatchMode, FixtureProject/ZT/private/
  real resources, Runtime publish/install/activation, Dataset capture, real Full
  Rebuild, full regression, external-process termination, persistent User/Machine
  environment/PATH writes, Git add/commit/push or AIServer Memory/Wiki.
- Functional hard gates: preserved content/correctness, resource/cancellation
  ownership, truthful metrics, build separation and attributable evidence.
- Evidence limits: process-wide allocation/GC/CPU and sampled resource peaks;
  two fixed generated pairs do not accept real Full Rebuild <=600s.
- Functional verdict: PASS | FAIL | INCONCLUSIVE | BLOCKED.
- Evidence status: COMPLETE | WARNING | PARTIAL.
- Producer batching remains DO NOT ADOPT and disabled throughout.

## Result and Next

Not executed. Coder appends exact changes and before/after source/build hashes,
commands/exits/case counts, artifact/receipt hashes, paired cost/allocation/GC
table, original errors, resource sampling policy and limits, cleanup/environment,
NOT RUN, production recommendation and next_handoff. Planner persists the
independent Verifier report without duplicate review.

Next actor: resdb.coder.deep. Next action: implement the frozen sampling/buffer
changes and run the authorized generated comparison.

## Execution authorization - 2026-10-12

User authorized TASK-089, including serial deep Coder and independent read-only
deep Verifier after a stable complete PASS and writer release. One initial and
at most one eligible compile/wiring/fixture corrective chain, each hard 600
seconds and cumulative 1200 seconds. Run ids: `task089-initial-20261012` and
`task089-corrective-20261012`. First actual failure ends its chain; preserve
immutable receipts. No third chain, success rerun, direct SDK bypass or automatic
semantic expansion.

Dispatch HEAD: `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty.
Coder is sole writer; preserve historical dirty/protected state and prior
evidence. Producer batching disabled in every comparison sample. No Unity,
real resources, Runtime publication/activation, real Full Rebuild, Git commit
or push is authorized. Parent waits through the serial execution and review.

## Immutable Coder Result - 2026-10-12

- Functional verdict: PASS
- Evidence status: PARTIAL. The generated Harness/Production graphs and focused
  selector passed at corrective source snapshot
  `0514af86be40e11bf62f0e49e0489de6c97394bd9d85386e470f9aaf72599df4`.
  A final in-scope static review then found Worker-owned pair seal
  revalidation still used the standalone default WorkingSet observation. The
  observation flag was propagated through `ValidateSealAsync`; the resulting
  Harness graph compiled with `0` warnings/errors, but the two-chain budget was
  exhausted and no third frozen selector run is authorized.
- Changed files: StableReader models/reader/session/coordinator/identity reader, IndexWorkerRuntime, Program, AggregatorProducerBatchContractTests, and Run-Contract-Tests selector wiring. Current final SHA-256 includes `StableFileReader.cs` `b34cedcebf2f1e4ae277a3829c4f020eb451aaf33ebfb05a550bed084d547260`, `MetaFirstCoordinator.cs` `2c704296dcee5471278d6e5cab9cfb0c192e61ab07095f614766306f822a8bd0`, and `IndexWorkerRuntime.cs` `0270502f2f06d6690765aa09698e8728529707d793569d33e3beef7dc596a437`.
- Implementation: Worker resource enforcement samples at startup, periodic interval, required publication/terminal boundaries and interval-gated checkpoints; checkpoints first observe cancellation, recorded failure and arithmetic/input admission. Worker-owned Reader paths disable duplicate process WorkingSet probes while standalone Reader defaults retain observation and expose availability. Locked completion probes decoded text first and rents/returns a bounded `ArrayPool<char>` buffer only when unread characters remain; cancellation, failure and success return the buffer.
- Selector/baseline: added Harness-only `focused-yaml-resource-cost`. Same generated immutable 512 ordinary YAML + 64 identity-only workload, fresh candidate each sample, original/optimized/optimized/original; producer batching disabled in all four samples. The original control toggles only legacy checkpoint/reader sampling/unconditional completion buffer behavior inside Harness.
- Commands/exits: initial frozen command with `task089-initial-20261012` exited `1` on the first primary sample because selector fixture initialization was missing. Corrective frozen command with `task089-corrective-20261012` exited `0`; no third run or blind retry.
- Receipts: initial result `.codex-artifacts/unityresdb-validation/evidence/project-service/task089-initial-20261012/result.json` SHA-256 `43f6af016f321ba39821ca14aedf21169e6b8e439dc69b176f8f53058c07698c`; corrective result `.codex-artifacts/unityresdb-validation/evidence/project-service/task089-corrective-20261012/result.json` SHA-256 `7c1dda785b83ff6de780c27fd485d781e893cda1727c15984620cd877a9bb1e5`.
- Corrective checks: Harness and Production graphs each built with `0` warnings and `0` errors; primary `1/1`; unchanged Candidate Cost adjacent `11/11`. All samples retained logical content SHA-256 `285b1406509ed1c6224340e8fef593c298ac9465156d5695b8a27a5afe36256d`, `assets=576`, `edges=512`, `identity_routes=64`, `ordinary_routes=512`. Candidate/end-to-end microseconds were original `18,909,516/19,299,004`, optimized `2,004,684/2,344,525`, optimized `2,090,770/2,403,539`, original `18,588,827/18,902,379`; allocations were `655,523,896/567,248,632/567,363,416/655,076,128` bytes and Gen0/1/2 were `131/131/131`, `110/110/110`, `110/110/110`, `131/131/131`.
- Resource evidence is process-wide sampled telemetry. Nominal sampling delay is interval plus scheduler/query latency with no instantaneous-peak guarantee; process-wide peaks are not attributed to one file. Wrapper reported `cleanup_outcome=removed`, `cleanup_error=none`, `persistent_environment=unchanged`.
- NOT RUN: Unity/MCP/BatchMode, private or real resources, Runtime publish/install/activation, Dataset capture, real Full Rebuild, full regression, external process termination, persistent PATH/environment writes, Git add/commit/push, AIServer Memory/Wiki. Generated ABBA is not real-project or release acceptance and producer mode remains DO NOT ADOPT.

Completed: TASK-089 implementation and the authorized two-chain evidence are
preserved, but the final seal-revalidation ownership correction is newer than
the successful receipt; writer is released with Evidence PARTIAL.
Next actor: Planner
Next action: ask the User to choose whether to accept the compile-only final
ownership correction as residual evidence or authorize one narrow frozen
selector recheck before independent Verifier admission.

## Immutable Recheck Result - 2026-10-12

- Functional verdict: PASS
- Evidence status: COMPLETE for the final source snapshot within the newly
  authorized narrow recheck. No implementation, fixture, wrapper or contract
  changes were made for this recheck.
- Command: `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-resource-cost -RunId task089-recheck-20261012 -HardTimeoutSeconds 600`; exit `0`; elapsed `95357 ms`.
- Final source snapshot SHA-256: `e6044ecceed4a363746eb4fe1c79d9c2d1e9d37c8b9f9c27ae441f9aadb9e846`.
- Recheck receipt: `.codex-artifacts/unityresdb-validation/evidence/project-service/task089-recheck-20261012/result.json`; SHA-256 `98aa3d3baf77a71dc3879238a0472dd89f81f4ff9b68eea4bc36c95578bfec94`.
- Graph checks: Harness and Production graphs both built with `0` warnings and
  `0` errors; primary focused YAML resource-cost `1/1`; unchanged Candidate
  Cost adjacent `11/11`.
- ABBA: original/optimized/optimized/original, fresh candidates, producer
  batching disabled for every sample. All four samples retained canonical
  SHA-256 `1dbb8cff493b5195015db25859c97becf89b748c7bc794553acb334ac0962d57`,
  `assets=576`, `edges=512`, `identity_routes=64`, `ordinary_routes=512`.
  Candidate/end-to-end microseconds: original
  `18,800,176/19,154,267`; optimized `2,005,236/2,363,267`; optimized
  `1,977,679/2,291,687`; original `17,605,390/17,905,498`. Allocated bytes:
  `653,105,328/564,939,008/565,022,176/652,440,344`; Gen0/1/2:
  `131/131/131`, `110/110/110`, `110/110/110`, `131/131/131`.
- Resource limits: telemetry remains process-wide sampled evidence; nominal
  sampling delay is interval plus scheduler/query latency and has no
  instantaneous-peak guarantee. No per-file attribution of process-wide peaks.
- Cleanup/environment: `cleanup_outcome=removed`, `cleanup_error=none`,
  `persistent_environment=unchanged`. No Unity/MCP/BatchMode, real resources,
  Runtime publication, Dataset, real Full Rebuild, external termination,
  persistent PATH/environment writes, Git operations or AIServer Memory/Wiki.

Completed: final source snapshot passed the newly authorized narrow frozen
recheck; TASK-089 evidence is complete and the writer is released.
Next actor: Verifier
Next action: perform the independent read-only TASK-089 acceptance review using
the final source snapshot and recheck receipt; do not rerun the selector.

## Immutable Verifier Result - 2026-10-12

- Verdict: `PASS`; evidence status: `COMPLETE`; findings: none.
- Independent read-only review confirmed the final recheck receipt SHA-256
  `98aa3d3baf77a71dc3879238a0472dd89f81f4ff9b68eea4bc36c95578bfec94`,
  final source snapshot `e6044ecceed4a363746eb4fe1c79d9c2d1e9d37c8b9f9c27ae441f9aadb9e846`,
  selector exit `0`, Harness/Production `0` warnings and `0` errors, primary
  `1/1`, and Candidate Cost adjacent `11/11`.
- Frozen ABBA semantics were preserved: original/optimized/optimized/original,
  fresh candidates, producer batching disabled, equal canonical/count results
  (`assets=576`, `edges=512`, `identity_routes=64`, `ordinary_routes=512`).
- Static review confirmed Worker-owned startup/periodic/forced resource samples,
  cheap cancellation/failure/input checkpoints, `ObserveWorkingSet=false` on
  Worker production reader paths including pair-seal revalidation, standalone
  diagnostic availability semantics, and decoded-first conditional `ArrayPool`
  completion buffering with return on success/failure/cancellation. Hash,
  UTF-8, identity and length checks remain intact.
- Cleanup was removed with no cleanup error and persistent environment unchanged.
  Unity/MCP, real resources, Runtime/Dataset publication, real Full Rebuild,
  full regression and release acceptance remain `NOT RUN` by contract. The
  generated ABBA timing is evidence of this Harness scope only; it is not a
  real-project performance or adoption claim.
- Non-blocking follow-up: the focused receipt exposes the aggregate primary and
  adjacent counts rather than independently listing every forced resource-failure
  and cancellation boundary case. This does not invalidate the frozen acceptance.

Completed: TASK-089 final frozen recheck and independent read-only review passed.
Next actor: Planner/User. Next action: preserve the PASS and decide any separate
real-project or deployment/performance gate; do not infer real Full Rebuild
acceptance from this generated evidence.

## Narrow final-snapshot recheck authorization - 2026-10-12

User authorized one additional validation-only frozen chain for the final
Worker-owned seal-revalidation observation correction. Previous initial and
corrective Results and receipts remain immutable; this does not retroactively
change their coverage. No implementation, fixture, contract or wrapper edits
are authorized in this recheck.

Command: `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-resource-cost -RunId task089-recheck-20261012 -HardTimeoutSeconds 600`.

One invocation, hard 600 seconds; stop on first failure/drift/timeout/ownership,
evidence, cleanup or environment error, with no repair or retry. Bind the full
final source snapshot and preserve existing receipts. Use the existing focused
Reader/resource checks, unchanged 11 Candidate Cost adjacent checks and ABBA
comparison; producer batching remains disabled. Append the exact coverage,
commands/exits, evidence hashes and measurement limits to this card, then
release writer ownership. Stable complete PASS automatically admits the
declared independent read-only deep Verifier under this grant. Parent waits
through both stages. Prior NOT RUN and protected-state exclusions remain.
