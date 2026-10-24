# TASK-114: Provider scaling attribution

## Status

DONE — generated diagnostic Functional PASS / Evidence WARNING; independent review
complete, performance attribution INCONCLUSIVE. No remaining finding or rerun.

- Parent task: `none`; follows TASK-112 implementation and TASK-113 diagnostic.
- User agreed to the two-by-two attribution design on 2026-10-17. The preceding
  proposal explicitly kept this discussion outside code changes and execution.
  This card makes the next implementation and generated-input diagnostic concrete;
  it does not record an implementation, SDK/run, agent-start or operational grant.
- Execution grant: User said "继续" after reviewing this prepared task. This
  authorizes the declared sole Coder, bounded generated-input development/checks
  and subsequent stable-result read-only Verifier, including their subagent
  starts. No external operation or scope expansion is included.
- Active actor: none. Sole Coder and independent Verifier have stopped; Parent
  archived the returned review. Further input or measurement needs a new decision.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: registered `gpt-6.1-sol`; prefer native main-model/reasoning inheritance.
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: isolate concurrency scaling from pipeline coupling, preserve
  per-resource equivalence, and review cross-process measurement boundaries.
- After an explicit execution grant, one sole-writer Coder implements and performs
  bounded self-checks, followed by one read-only Verifier on the stable result.
  Parent relays results without inspecting changing code or directing repairs.
  Report unavailable actual model/reasoning metadata honestly.

## Objective

Decide whether ordinary-resource parallelism merits further investment by
distinguishing Provider scaling loss from downstream coupling. This task is a
generated-input diagnostic, not an optimization implementation or proof of ZT
performance. A sound INCONCLUSIVE result satisfies evidence honesty; do not tune
until a favorable measurement appears.

Strategy: establish where equal-work scaling is lost before changing architecture.
Hypotheses: (A) Provider scales but publication/Writer coupling erases the gain;
(B) Provider itself slows under overlap through allocation/GC, computation, shared
resources or contention; (C) this experiment cannot distinguish them.

Source facts: two bounded ordinary routes are admitted; Parser, Reader, consumer
and Bridge state are resource-local. Bridge synchronously waits for queue
acceptance, not database commit. Identity/deferred/V4 records drain ordinary work.
No application-level whole-parser shared lock was found in the inspected path;
this does not exclude dependency/runtime contention.

Measured TASK-113 facts: preparation163.368529s is nested in candidate705.703158s;
their residual is542.334629s, not an isolated parser timer. Ordinary-route
cumulative1015.818340s/residual is about1.87, a coarse overlap indicator, not
Parser peak or useful CPU utilization. Provider core912.383594s excludes Bridge
callbacks; Bridge publication52.185382s and synchronous wait49.621667s overlap.
Partial TASK-110/113 workloads are not equivalent causal A/B evidence.

## Scope

### S1 — Harness-only diagnostic and fixed generated corpus

- Add `ProviderScalingDiagnosticContractTests.cs` and selector
  `focused-provider-scaling-diagnostic` in the existing Project Service Harness.
  Reuse `OrdinaryRouteScheduling`, the production ordinary Provider/Reader path,
  existing v2 fixture/session and existing guarded limits controls where suitable.
  TASK-112's approximately471KiB corpus remains functional evidence only.
- Generate32 source/meta pairs: four shapes (scalar-heavy/sparse references,
  dense references, multiple Unity documents, nested mixed containers), two size
  classes, four variants each. Small sources are bounded by64KiB, large by2MiB;
  total source/meta bytes <=64MiB. Use deterministic seeds, valid Unity YAML and
  known GUIDs. Keep all resources ordinary; no private Assets/Packages reads.
- Freeze generator identity, exact file lengths/hashes, canonical logical order,
  source/meta bytes and known semantic expectations before timed observations.
  Never resize or reorder the corpus in response to a result. Record workload
  distributions so generated results cannot be mislabeled representative.
- Use owned validation roots below `<repository-root>/.codex-artifacts/` and the
  existing validation workspace. Preserve FixtureProject configuration/Assets;
  no asset import or Unity project creation. Generated inputs are immutable
  throughout the matrix; database/output roots are separate and owned per case.

### S2 — Four equal-work cells in one frozen Harness build

| Cell | Width | Measured execution |
| --- | --- | --- |
| P1 | 1 | Isolated production Provider chain with bounded validation receiver |
| P2 | 2 | Same isolated chain and receiver |
| F1 | 1 | Existing complete v2 production pipeline on generated input |
| F2 | 2 | Same complete pipeline |

- P retains source identity/read/hash/decode, envelope, actual syntax/reference
  extraction and production Fact batching. Replace only the downstream Bridge/
  SQLite receiver with a route-local bounded validating sink. Explicitly list
  omitted preparation/meta/publication work and included sink cost. Do not copy
  a simplified parser or substitute an unbounded in-memory fact collector.
- F retains Inventory/Manifest preparation, Governor, Reader, Provider, Bridge,
  queue, single Writer, finalization/validation and owned candidate publication.
  This publication is generated-fixture validation only, never a real consumer
  or distributable release. Report full lifecycle wall time separately from
  preparation and route-union wall time; comparisons use matching boundaries.
- Same built artifact and corpus across all cells. Within each P/F pair only
  width differs; keep open Attempts4, queue16, Fact batch512/524288bytes,
  Writer32operations/4MiB, producer batching off, CPU budget unlimited and
  memory budget2GiB. Declare unavoidable P/F boundary differences; compare
  width speedups within P and F, not raw P-versus-F duration as an additive cost.
- No artificial delay, synchronization hold, forced GC, priority/affinity change,
  GC-mode tuning, queue tuning or production behavior optimization.
- Each observation owns a fresh child process, one untimed warm-up on the exact
  corpus and one measured pass, with separate output roots. No competing cells.
  Warm-up, fixture generation, post-run database inspection, assertions and
  cleanup are outside measured passes; F candidate validation/publication remains
  inside F full-lifecycle timing. Do not claim controlled cold filesystem cache.
- Three rounds, fixed order: `P1 P2 F1 F2`, `F2 F1 P2 P1`, `P2 P1 F2 F1`.
  Maximum12 timed observations; no replacement of failed/slow/noisy observations.

### S3 — Correctness, observability and interpretation

- Use bounded per-resource counts and canonical semantic digests, independent of
  cross-resource completion order. Compare YAML Facts across all four cells;
  compare identity/meta Facts, terminal outcomes, coverage and final candidate
  semantics between F1/F2. Include source hash, multiplicity, evidence coordinates
  and relation/target values. Exclude scheduling IDs and elapsed diagnostics.
  No whole-corpus Fact retention or cross-mode comparison that silently drops meta.
- Record process CPU deltas, process-wide allocated-byte deltas, Gen0/1/2
  collection deltas and cumulative GC pause delta over each measured pass, using
  built-in runtime APIs where available. Include runtime version, actual GC mode,
  effective processor count/available affinity and metric availability. These
  observations do not prove physical-core placement or identify hot stacks.
- Record wall durations, actual bounded route/Provider overlap, completion counts,
  existing Provider/Bridge/queue/Writer costs, and clearly defined sampled/lifetime
  memory peaks. Do not call cumulative attempt time CPU or add nested timers.
  Process metrics include Writer/sink/instrumentation; avoid thread-local
  allocation counters across asynchronous continuations.
- Prefer existing counters and guarded aggregate hooks. No per-character/scalar
  logging, permanent production schema, new package/profiler dependency or always-on
  instrumentation. Pause/CPU deltas alone cannot identify GC as the main cause.
- Emit immutable raw observations plus a comparison retaining every round, ranges,
  medians, matching output bindings, CPU/allocation cost per identical workload,
  P/F width speedups and limitations. A numeric speedup requires completed equal
  work; cancellation or mismatched results invalidate that comparison.
- Treat a timing direction as a generated-input signal only if all three paired
  rounds agree, each measured cell lasts >=1s, and median improvement exceeds
  both10% and twice the largest within-cell relative range. This conservative
  diagnostic rule is fixed before execution, not a product release threshold.
  Otherwise retain INCONCLUSIVE; do not automatically enlarge/repeat the matrix.
- Return a supported decision: investigate pipeline coupling, investigate
  Provider/resource costs, or stop at a named evidence gap. Synthetic scaling,
  even if positive, does not establish TASK-113 causality or ZT speedup.

Allowed source surface: new Harness files; `Program.cs`, affected `.csproj`,
`Run-Contract-Tests.ps1` and existing common wrapper only for selector/child mode,
source/build bindings and bounded owned-process cleanup; minimal
`RESDB_PROVIDER_VALIDATION_HARNESS` hooks in directly used session/route/metrics
files if necessary. No production execution depends on Harness code. Coder
appends Result; Parent appends review and ROADMAP after roles stop.

## Constraints and non-goals

- Preserve all dirty/untracked/protected state, earlier task evidence and errors.
  No commit, push, checkout reset, release, installation, Observer or real rebuild.
- No Unity/MCP/BatchMode, target project controls, private source/dataset/SQL reads,
  external process termination, AIServer Memory/Wiki or new dependency adoption.
- No parser replacement, algorithm/allocation optimization, asynchronous Bridge
  redesign, Writer/queue adjustment or wider concurrency under this task.
- Child cancellation/cleanup must join all owned work before disposal. Follow
  existing identity-bound process ownership; never terminate by process name.
- Every future SDK entry explicitly sets
  `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before even a version probe; use existing
  persistent-environment comparison/restoration and owned cache/temp handling.
- Complete-index performance, <=600s and representative-resource acceptance remain
  separate. A future real-resource stage requires its own input/access/run scope.

## Acceptance Criteria

- [x] Frozen bounded corpus and same-build four-cell matrix with retained rounds.
- [x] Cross-width/cross-mode YAML semantic equality and complete F1/F2 invariants.
- [x] P/F boundary descriptions, nested-time semantics, actual overlap observations
  and CPU/allocation/GC/memory availability are explicit and correctly attributed.
- [x] No semantic mismatch, leaked owned work, production Harness dependency or
  protected-state/persistent-environment mutation.
- [ ] Independent stable-result review checks declared source and evidence only;
  findings returned together to User/Planner, without a new broad audit.
- [x] Decision or INCONCLUSIVE names remaining evidence gaps; no representative
  speedup, GC causality or completion forecast claimed from generated observations.

## Gate Classification

- Functional hard gates: semantic equality, bounds, joined cleanup, Harness
  isolation and the task-scoped/adjacent checks.
- External prerequisites and scope: explicit task execution grant; no real input
  or consumer/runtime operation is included.
- Evidence warnings: short/noisy observations, unavailable metrics and generated
  workload limitations. Performance diagnosis may remain INCONCLUSIVE while
  correctly implemented facilities pass functional checks.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Planned command after selector implementation and execution grant:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -RunId task114-final -Selector focused-provider-scaling-diagnostic -HardTimeoutSeconds 600`.
- Adjacent regression: `focused-ordinary-route-concurrency`, once on the stable
  implementation. Build/check the applicable Harness and Production graphs using
  existing source-input/build evidence handling; no full regression.
- Development and final observations remain separately named. Bounded routine
  wiring/compile/correctness self-checks may be repaired within the future grant;
  do not treat development observations as final performance evidence.
- Expected combined build, focused final matrix and adjacent validation <=10min.
  Pass the remaining budget to child operations; stop admission and cooperatively
  close owned children at expiry. No expanded matrix or new final attempt after
  a frozen run fails/times out without a new decision. Preserve original errors.
- Verifier admission: sole Coder stopped; stable source/build binding, task Result,
  exact commands/exits, complete raw-run inventory and protected-state receipts
  available. Verifier does not rerun tests or change sources.

## Result

Preparation: real v2 fixture and guarded width controls are reusable; the existing
small correctness corpus is not performance evidence. Execution is now authorized;
Coder will append actual implementation, checks, observations and limitations.

### Coder stable Result — 2026-10-17

- Role: `resdb.coder.deep`, native main-session model/reasoning inheritance, no
  override. Registered model is `gpt-6.1-sol`; actual model/reasoning metadata is
  unavailable to the role, so no actual reasoning grade is asserted.
- Functional verdict: **PASS**, scoped to Harness/source and generated-input
  facilities plus the declared adjacent checks. Evidence status: **WARNING**.
  Performance attribution: **INCONCLUSIVE** under the frozen rule. Independent
  acceptance remains pending; no Unity, consumer, representative or release gate
  was run or accepted.

Implementation surface is one new `ProviderScalingDiagnosticContractTests.cs`,
guarded selector/child dispatch in `Program.cs`, Production exclusion in the
Project Service `.csproj`, selector/evidence wiring in `Run-Contract-Tests.ps1`,
and a task-conditional owned SDK deadline path in `ProjectService.Common.ps1`.
No Provider, Reader, scheduler, queue, Writer or production algorithm was changed.
The ordinary wrapper path still uses its existing toolchain/environment guard.

The fixed generator `task114-shapes-v1-seed114-small16384-large524288` creates
32 pairs, four shapes x two sizes x four resource variants. Small sources are
16KiB, large sources512KiB; source/meta total8,659,712 bytes, YAML Facts73,760,
meta Facts32. All reference targets are the same known missing GUID, relations
are serialized-reference plus one external-object meta Fact per resource;
variants have distinct paths/GUIDs, while some shapes share source bytes. This
is deliberately a bounded synthetic distribution, not a representative corpus.
Input manifest digest after the development coordinate-expectation correction:
`6877afd3e7c5bc573b864ca3c25c360a2c1688f163e14ff1fbe9907e590755d2`.
No source/meta bytes, file sizes or order were changed in response to timing.

The corpus resides only in the existing runner's owned
`synthetic-project/Assets/task114-generated-corpus`. Existing Assets root binding
validation permits the same generated corpus with distinct child output/run
roots, without weakening the production root validator. This never opens private
Assets or FixtureProject sources. Full-pipeline candidate publication and SQL
inspection concern only this generated fixture. Per-resource streamed digests
include source/meta bindings, multiplicity, relation, target, document and evidence
coordinates; F separately verifies identity, meta, both completed Attempts, coverage,
target resolution, final logical candidate digest and integrity. YAML equality
holds across all24 warm/measured passes. All12 children exited; all pass route and
Provider counts are32, actual peaks are1/2 as selected, active counts end at0,
and production sessions/Governor/Writer close before a successful result.

P retains locked source identity/read/hash/prefix replay/decode and production
Provider/Fact batching. It omits Manifest/meta/Governor/Bridge/queue/SQLite and
uses a route-local synchronous bounded validating digest receiver. Receiver
validation/hash cost is inside P and separately timed; no added whole-corpus Fact
collector exists. F preserves the existing production candidate snapshot and
validation behavior. F full lifecycle includes candidate validation/publication;
post-run streamed SQL checks and digest assertions are outside its measurement.
Full lifecycle, preparation, route union and cumulative attempt costs are distinct
boundaries. Raw P and F times cannot be subtracted as additive stage costs.

Every final observation used one fresh child, exact-corpus warmup, one measured
pass, the frozen order, one unchanged build, and distinct output roots. Runtime
was10.0.8, workstation GC (`ServerGc=false`), processor count16 and available
affinity mask`ffff`; these do not establish physical-core placement. CPU,
process-wide allocation, collection and cumulative GC pause deltas are available.
Memory has20ms periodic/end-point samples plus separately labeled process-lifetime
working-set peaks, which include warmup. No forced GC/cache purge/affinity or
priority changes were made. P has bounded receiver/concurrency/input accounting;
its isolated process does not instantiate the omitted production resource guard.
Observed measured working-set peaks were below79MiB for P and387MiB for F, below
the declared2GiB budget. This is sampled/lifetime evidence, not a continuous proof.

| Cell | Wall range seconds | Wall median seconds | CPU median ms | Allocated median bytes | GC pause median ms |
| --- | --- | --- | --- | --- | --- |
| P1 | 0.5999713–0.6419881 | 0.6189250 | 828.125 | 484,782,400 | 38.889 |
| P2 | 0.5751003–0.7444121 | 0.5752105 | 1,718.750 | 484,646,688 | 55.386 |
| F1 | 7.3362427–7.8718027 | 7.5362896 | 9,796.875 | 1,589,946,512 | 359.857 |
| F2 | 7.4639428–7.8179884 | 7.5150602 | 9,375.000 | 1,596,684,176 | 369.119 |

P paired width ratios are0.8314/1.0430/1.1163 and F ratios are
1.0475/0.9640/0.9829; all work completes equally, but neither three-round direction
agrees. Every P cell is shorter than1s; largest relative within-cell range is
29.43%, so neither mode passes the duration/direction/noise/improvement rule.
The numeric median ratios1.0760(P) and1.0028(F) are raw descriptive ratios, not an
accepted scaling signal. Do not infer GC causality from the reported pauses or
claim a Provider speedup erased by Writer coupling. F route unions are roughly
1.13–1.21s while full lifecycle is7.34–7.87s; its existing publication-stage timer
also includes validation and overlaps other stages, and is not pure Writer time.
This generated completion tail was absent from TASK-113's parsing-stage cutoff.

Commands and original errors, all through the existing isolated SDK/caches and
persistent-environment guard (`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before every
probe/entry), were retained separately. Each listed command is
`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-scaling-diagnostic`
with the following arguments/environment:

| RunId | HardTimeoutSeconds | Development environment | Exit | Outer elapsed ms | Original outcome |
| --- | --- | --- | --- | --- | --- |
| task114-dev01 | 600 | `RESDB_PROVIDER_SCALING_DEVELOPMENT=wiring` | 1 | 21,079 | CA1416 affinity access lacked platform guard; guarded access repaired |
| task114-dev02 | 578 | same wiring mode | 1 | 48,818 | F shared synthetic source failed existing per-RunRoot physical binding; moved only generated root to the wrapper-owned Assets binding |
| task114-dev03 | 529 | same wiring mode | 1 | 57,735 | Harness meta coordinate expectation differed from existing `PublishMetaFacts` mark+1 convention; corrected Harness expectations only |
| task114-dev04 | 471 | same wiring mode | 0 | 65,326 | P1/F1 development wiring and independent expectations pass |
| task114-final | 406 | absent | 0 | 194,351 | One final12-observation matrix and once-only adjacent42/42 pass |

The final same-build adjacent invocation calls the actual
`OrdinaryRouteConcurrencyContractTests.Run` entry behind
`focused-ordinary-route-concurrency`, using its own RunRoot, once after the
matrix. It passes18 primary +12 Governor +3 meta coverage +9 single-stream cases.
No second wrapper/build or further matrix was run. Both final Harness and
Production graphs build with0 warnings/errors. Combined outer SDK/check command
time is387,309ms, conservatively including all development failures, below600s;
coding time is not counted. Every wrapper result records unchanged persistent
environment and removed owned workspace; no final failure/retry occurred.

Stable bindings:

- Source366-input digest:
  `b0e3e6215d6770d544fd4c2a0adb992154a481ff66e8315a4135dc1777cc0a32`.
- Harness entry assembly SHA256:
  `9f81c88a101ca3a48b91af17e8eaffe0ce523e341217cf1712508ac9c571e54d`.
- Production sidecar SHA256:
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.
- Harness graph SHA256:
  `eb5cb9cce17da2bc834a2c6ff4a620f2956e415c3aa07af95d36b1cf30a6a09f`.
- Production graph SHA256:
  `70572298e704aeefa489f19c68a4875e938e328b248a84405f47aa48c068ce6c`.
- Final raw records:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task114-final/`
  (`source-inputs.json`, `build-outputs.json`, full logs/transcript/result,
  `provider-scaling/{corpus,protocol,comparison}.json`, each child observation,
  identity owner and stdout/stderr, plus adjacent result).
- Development errors and logs remain in the matching `task114-dev01` through
  `task114-dev04` evidence directories. Administrative command/preservation/boundary
  extracts and the immutable raw evidence inventory are below
  `.codex-artifacts/task114-development/`. All366 current source input hashes
  were rechecked after completion. Six named protected configuration/bootstrap
  files match the before receipt; no older TASK-108–113 evidence, unrelated dirty
  state, FixtureProject inputs or ROADMAP was edited. Scoped `git diff --check`
  and PowerShell parser checks pass. Stable handoff records the task-card hash
  after this Result, separately from later Parent review text.

Decision: stop at the short/noisy generated Provider workload evidence gap.
Neither hypothesis A nor B has been established. Keep the existing bounded
parallel capability; this task does not authorize optimization, another matrix,
larger corpus, representative input access or any operational run. The next actor
is the independent read-only Verifier on this stable source/evidence snapshot.

### Independent read-only review — 2026-10-17

Functional **PASS** / Evidence **WARNING** / attribution **INCONCLUSIVE**.
No actionable finding or BLOCKER; stop this review and archive without adding a
run or enlarging the matrix. Parent appends after both roles have stopped;
the original Coder card SHA below refers to its pre-review snapshot.

Independently confirmed:

- Stable card SHA
  `b27f893b8e2904a04fc9ce1ed07bbfb0a6a0da30d1fd0a8d12fbb7c6679aad4d`
  and135-file inventory SHA
  `e8b4e05304003166554f8db3bb3ed27752f25b989ba9aac76467f1421be79519`
  match review admission. All archived file lengths/hashes and366 current source
  inputs match the frozen snapshot. Observations use the declared source/build
  binding; Harness/Production lists and logs agree.
- Fixed32 pairs/8,659,712 bytes,24 warm/measured passes and73,760 YAML Facts per
  pass match independent per-resource expectations and source/meta bindings.
  F additionally checks32 meta Facts,64 completed Attempts, identity/coverage,
  target state, logical candidate digest and database integrity. Comparisons do
  not silently omit resources or change work across widths.
- P uses actual locked source and Provider/batching implementation, with bounded
  validation receiver cost included. F uses existing fixture -> coordinator ->
  complete v2 candidate chain. Post-run SQL checks are outside F measurement;
  nested preparation, route/provider union and full lifecycle remain distinct.
- Process CPU/allocation/GC increments include Writer/receiver/observation work.
  Memory samples and warmup-inclusive lifecycle peaks are separately labeled.
  Actual route/Provider peaks match1/2; all32 resources complete and active counts
  end at0/joined. All12 process owner identities match observations and fixed order.
- New code is Harness-only and excluded from Production. No production algorithm,
  queue or Writer change. Both graphs report0 warnings/errors; same-build adjacent
  regression42/42 passes. Original development errors are retained. All wrapper
  receipts report unchanged persistent environment and removed owned workspace;
  combined SDK/check outer time387,309ms <600,000ms. Six protected-file hashes match.

Warnings retained without repair:

- Every P measurement is below1s; both P/F paired directions disagree across the
  three rounds. Ratios1.0760/1.0028 are descriptive medians, not accepted scaling.
- Synthetic inputs, one warmup, uncontrolled cache, P receiver cost and F complete
  validation/publication tail limit relevance to TASK-113's parsing cutoff. No
  Provider speedup, Writer masking, GC cause or resource-contention cause is proved.
- Built binaries and generated databases were removed with owned workspace.
  Review verifies frozen build lists/logs and observations, not a new binary run
  or database query. No claim of retained executable-byte verification is made.
- Both roles used native main model/reasoning inheritance without override;
  actual runtime model/reasoning metadata was unavailable.

Verifier was strictly read-only: no edits, SDK/build/test, Unity/MCP/product
operation, private input or request for Coder repair. No additional audit follows.

Completed: generated diagnostic implementation, bounded checks and independent
review; performance attribution remains INCONCLUSIVE.
Next actor: User/Planner
Next action: decide whether another bounded input/measurement stage is worthwhile;
do not automatically run, resize, optimize or publish.

## Next

- Actor: User/Planner
- Action: Discuss the remaining short/noisy-workload evidence gap. Keep the
  existing bounded parallel capability; any new corpus, measurement, production
  optimization or representative-resource operation is a separate scope decision.
