# TASK-111: Production preparation attribution and bounded meta buffering

## Status

DONE — User accepted limited source/generated attribution and allocation reduction;
real-project performance and elapsed non-degradation remain unproven/deferred.

- Parent task: `none`; follows TASK-109 source/generated acceptance and
  TASK-110's frozen, incomplete operational measurement.
- User agreed to continue preparing the next preparation-attribution step on
  2026-10-17 ("ok 我们继续"). This card records that concrete proposal; it does
  not assert authorization for source implementation, SDK/tests or agent starts.
- Active actor: none. Coder and independent Verifier have stopped.
  User accepted the retained 4 KiB implementation for its demonstrated allocation
  reduction and functional correctness, with the disclosed timing uncertainty.
- Execution authorization: User explicitly granted "同意授权" on 2026-10-17.
  This covers the declared serial Coder, bounded development/self-check and
  stable-result read-only Verifier chain, including both agent starts. External
  delivery, Unity and real-project runs remain excluded.
- Governing contract: `docs/contracts/fast-full-rebuild-v2.md`, sections 5.3–5.6.
- Preserve TASK-109's accepted Result and all TASK-108/110 evidence and verdicts.
  TASK-110's full-index/performance disposition remains separate.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: registered `gpt-6.1-sol`
- Reasoning: inherit main session at each role's dispatch
- Selection reason: distinguish filesystem/identity observations, content
  acquisition and parser costs across the actual Inventory-to-Manifest chain.
  Profile names impose no reasoning override. Report an unavailable actual
  reasoning value explicitly rather than assuming a level.
- After an explicit execution grant, one sole-writer Coder performs the bounded
  development/check chain, followed automatically by one independent read-only
  Verifier on an admitted stable Result. Parent waits for terminal handoffs;
  it does not inspect changing code or add work during Coder execution.

## Objective

Explain the remaining preparation cost using generated inputs through the real
production entry chain, and determine whether meta-specific decoding buffers
can reduce fixed allocation without changing semantics or degrading measured
workloads. Attribution is the required outcome; optimization is conditional on
evidence. A complete diagnosis that rejects the candidate can satisfy this task.

TASK-110 preparation completed in 158.429976s, including 152.286259s grouped as
collection/classification/meta. This does not identify internal shares.
TASK-109's `preparation-full` experiment calls `ObservePath`; production calls
`EnumerateFromInventory` with pre/post Inventory identity validation, then
`ReconcileManifestStore.Publish`. The prior experiment remains valid for its
declared scope; it does not time this complete production chain.

Current meta parsing uses `StableFileReader.BufferSize` (64 KiB) in a new
`StreamReader` per parse. Generated simple meta inputs are only 60 bytes.
Production already wraps its captured byte array without copying, borrows the
strong-identity content handle, and avoids ordinary conflict-text materialization.
Do not relabel those completed reductions as new work.

## Scope

- S1: Add one Harness-only suite `PreparationAttributionContractTests.cs` and
  selector `focused-preparation-attribution` under the existing Project Service
  validation infrastructure. Exercise actual `EnumerateFromInventory` followed
  by actual `ReconcileManifestStore.Publish` and readback, with one generated
  initial Inventory per invocation; retain the independent observation times.
- Separate preparation-only wall time from initial Inventory capture, fixture
  generation, assertions and cleanup. Full-chain correctness is required even
  where isolated layer experiments omit receivers. Report grouped costs for
  Inventory validation/path observations, meta content acquisition, meta
  decode/parse/projection, source prefix/classification, and Manifest persistence/
  readback where measurable. Explicitly name any inseparable remainder.
- Reuse `ManifestPreparationMeasurement` without changing its production
  semantics. Necessary bounded aggregate profiling helpers may touch
  `ProductionManifestScanner.Path.cs`, observation/ReadMeta helpers in
  `ProductionProjectService.cs`, `MetaYamlAdapter.cs`, or directly invoked
  identity helpers only behind the existing Harness compilation guard.
  No per-character/node logging or production timing schema is introduced.
- S2, conditional: if S1 demonstrates avoidable allocation on the actual meta
  path, adjust only meta-specific decoding buffer sizing/ownership in
  `MetaYamlAdapter.cs` and a directly necessary meta caller. Compare bounded
  candidate behavior in Harness before selecting a production change. Do not
  lower the shared `StableFileReader.BufferSize`, pool whole-project content,
  add a reader framework, or optimize filesystem checks under this grant.
- S3: Focused correctness, changed-boundary and evidence validation; retain the
  baseline before optimization and final evidence before adjacent regression.
- `Program.cs`, affected `.csproj`, `Run-Contract-Tests.ps1` and
  `ProjectService.Common.ps1` may change only for this suite, selector, baseline
  option, source/build identity, evidence retention and guarded cleanup. Reuse
  existing shared tooling; preserve historical selector behavior.
- Coder appends its Result here. Parent appends the returned Verifier report.
  Planner owns this task's roadmap receipt; no product-contract change is planned.

## Measurement contract

- Use deterministic generated source/meta pairs only: simple GUID meta,
  externalObjects, nested unknown importer content, and valid sizes around the
  proposed buffer boundaries, including larger ordinary meta. Include relevant
  YAML-candidate, identity-only and opaque source classification cases.
- At most 256 pairs, 16 MiB total and 1 MiB per file, also within actual
  production limits. Capture a content manifest, generation parameters, exact
  counts, deterministic order, independent expected outputs and protocol before
  collecting the formal baseline. Do not read private resources for the corpus.
- One excluded warmup and five retained measured repetitions per workload/mode.
  Warm all compared modes before measured rounds; use a documented deterministic
  rotation of layer/mode order across rounds. No timing retries or sample removal.
- Report every sample, median/range, work counts and
  `GC.GetAllocatedBytesForCurrentThread` scope for synchronous measured work.
  If a scope crosses threads, use an appropriate declared measurement or mark
  allocation unavailable; do not mislabel it as current-thread coverage.
- Label profiler/assertion/receiver overhead and overlapping scopes. Separate
  layer experiments and their differences are not exact additive CPU shares.
  Warm generated measurements do not establish cold-disk or real-project shares.
- Baseline collection follows stabilized Harness wiring and precedes any
  production optimization. Freeze its source definition/digest, complete Harness
  and Production build identities, inputs/protocol, and original artifact hash.
  Final evidence explicitly links that baseline and unchanged input/protocol.
- New baseline option: `-PreparationAttributionOperation CollectBaseline`, with
  default `Accept`. Use task-owned baseline run ID `task111-baseline`; preserve
  existing baseline selection for other selectors. Freeze the exact primary
  fixture names/counts and invocation before baseline, without a second planning
  round for routine wiring choices.
- Reuse identical logical inputs before/after. OS file identities and temporary
  roots are run-local: validate each against its actual files, not equality of
  unrelated handles across runs. Compare semantic records/projections against
  independent expectations, including GUID/external objects/digests/byte counts.
- Source/build identities may remain identical if the candidate is rejected and
  no production change is made. Do not manufacture a change to satisfy a digest
  difference or reconstruct baseline by resetting sources.

## Constraints

- Keep one zero-content initial Inventory and actual production enumeration.
  Preserve pre-Inventory/read-start/post-read observations, path-to-handle and
  before/after identity, reparse/presence checks, content digests, bounded source
  prefixes, byte limits, cancellation, failure precedence and cleanup ownership.
- Preserve strict UTF-8/BOM, structured YAML validation, duplicate/alias/merge
  rejection where currently enforced, unknown-node traversal, exact GUID and
  externalObjects projection, recognized conflict/overflow/missing-meta policy.
  No text-search substitute, accepted-syntax change or skipped unknown subtree.
- Captured content remains bounded and observation-owned. Preserve ownership of
  caller streams, identity leases and buffers on success, error and cancellation.
- Keep production metric schemas/meaning, scheduling, parser engine, Provider,
  Writer, queue/batch/memory budgets and publication behavior unchanged.
- Harness-only instrumentation, helpers and dispatch share the existing build
  guard; no test dependency or profiling work may enter normal production paths.
- Preserve all unrelated dirty state, FixtureProject, consumer configuration,
  installed releases and historical evidence. No reset/clean/stage/commit/push.
- Every SDK entry, including probes, forces
  `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` through existing environment guards;
  retain User/Machine before/after checks and process-variable restoration.
- No AIServer Memory/Wiki, Unity/MCP/BatchMode launch, private Assets/Dataset/SQL
  reads, publish/install, real index/rebuild, external-process termination or
  new dependency. Source/generated acceptance authorizes none of those stages.

## Non-goals

- Provider Fact-byte accounting, further envelope optimization, parser replacement,
  broad meta traversal refactoring, identity-check removal, general pooling,
  queue/concurrency tuning or new production timers.
- Repeating historical acceptance or proving a production speedup, continuous
  memory peak, complete index, publication or <=600s result.

## Acceptance Criteria

- [ ] Retained evidence covers the actual Inventory enumeration and persisted
  Manifest/readback path, and documents exactly which grouped costs are direct,
  nested, isolated or unresolved. Initial Inventory is separately accounted.
- [ ] Baseline/final bind frozen inputs/protocol, complete source/build identities
  and all five samples per workload/mode, with no selective timing retries.
- [ ] Independent expected records, projection/digest/read accounting and required
  observations pass on the actual production chain, not only a substitute loop.
- [ ] If changed, meta buffering demonstrably reduces targeted allocation/work on
  real changed entry points, with elapsed distributions and regressions exposed.
  If rejected, evidence states why and production remains unchanged. An unresolved
  material regression returns PARTIAL/INCONCLUSIVE rather than a forced PASS.
- [ ] Changed-boundary checks cover tiny/empty/truncated inputs, strict invalid
  UTF-8 and BOM, Unicode split across decoder reads, applicable size boundaries,
  malformed YAML, GUID/externalObjects, conflict recognition, and existing
  duplicate/alias/merge outcomes, plus stream/lease release on error/cancellation.
- [ ] Reuse all 12 `ManifestObservationReuseContractTests.RunFocused` cases as
  primary correctness coverage; no extra broad observation matrix is required.
- [ ] Harness and Production dependency graphs build independently with zero
  warnings/errors; primary and the named adjacent suite pass with source/build,
  environment and owned-cleanup receipts retained before read-only review.

## Gate Classification

- Functional hard gates: changed outputs/accepted syntax/exclusions, weakened
  observation or byte/identity evidence, invalid ownership/cleanup, unbounded
  retention, test leakage or failed task-scoped checks.
- Admission: explicit execution grant for this serial Coder/Verifier chain and
  stable baseline before any optimization. No optimization is itself required.
- Evidence limitations: generated workload representativeness, cold-disk effects,
  timing noise and unmeasured remainders stay explicit; no arbitrary speed ratio.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.
- Apply User's review severity boundary. Return findings once; do not request
  immediate repairs from an executing Coder or expand a repair recheck.

## Verification

- Intended frozen command after selector wiring:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-attribution -HardTimeoutSeconds 600`.
- Baseline uses the same entry with
  `-PreparationAttributionOperation CollectBaseline -RunId task111-baseline`.
  Commands are specified for future authorized execution; neither ran at planning.
- Development allowance: 45 cumulative minutes of affected build/baseline/focused
  execution, at most 10 minutes per invocation. Routine in-scope compilation,
  Harness wiring and fixture corrections are included; preserve original errors.
- One frozen acceptance chain after development stabilizes, at most 10 minutes.
  Stop on its first failure; no frozen retry without new authorization.
- Adjacent suite only: all nine
  `ManifestPreparationCostContractTests.RunFocused` cases, run after primary
  evidence is retained. Do not run historical Provider/Writer/full regressions.
- Verifier admission: Coder stopped; stable Result, changed-file disclosure,
  baseline/final identities, primary/adjacent evidence, both build graphs and
  environment/cleanup receipts available. Verifier remains read-only and does
  not rerun SDK/tests. Missing evidence is reported, not manufactured.

## Result

Planning completed and User execution authorization received. No implementation,
SDK/test execution or external operation has occurred at this dispatch receipt.

### Coder protocol freeze — 2026-10-17, before formal baseline

- Sole Coder uses native model/reasoning inheritance, without override. Actual
  runtime model and reasoning are not exposed by this agent interface.
- Stabilized Harness wiring passed development runs `task111-dev01` and
  `task111-dev02`; no SDK/compiler/test failure occurred. Read-only inspection
  initially encountered absent standalone files and a Windows wildcard-path
  lookup error; subsequent bounded directory-scoped reads resolved those paths.
- Frozen source definition is the existing shared validation source inventory,
  now 363 files, including this suite, guarded production helpers, both affected
  project files and runner. Pre-optimization source SHA256:
  `af4ccceae78c358aaed8e9eb092c46a7fafc8e738cd9b49514b9e2f030dd22a9`.
- Frozen generated corpus: 40 source/meta pairs (8 each of `simple`, `external`,
  `unknown`, `buffer-boundaries`, `large`), 2,302,925 total bytes, largest file
  262,144 bytes. Meta boundary sizes: 1023/1024/1025/4095/4096/4097/65535/65537.
  Sources cycle code-target `.cs`, YAML-candidate `.asset`, opaque `.custom`.
  Exact content manifest, independent semantic expectations and generation
  definition are retained in the primary artifact and hashed source inventory.
- Input SHA256:
  `7ef3d6b29b3ff4bada40cb5fcb30dd545388bfde7ce11b3c6bf2b7a439ed7a6d`.
  Protocol SHA256:
  `32ec0049e8750a796cc2f6c4169bc1882b2e04b887aa9a6683681296a8c6935a`.
- Modes: production default, explicit meta-only 65536/4096/1024-byte decoder
  buffers; warm every mode once per workload before measured rounds, then five
  rounds with mode index `(position + round - 1) % 4`. Exactly 100 retained
  samples. No timing retry or sample removal. Each invocation captures exactly
  one zero-content initial Inventory, separately from measured preparation.
- Exact 18 primary names: `simple`, `external`, `unknown`, `buffer-boundaries`,
  `large`, `meta_changed_boundaries`, followed by the existing 12 names in
  `ManifestObservationReuseContractTests.RunFocused`, frozen explicitly in
  `PreparationAttributionContractTests.ObservationNames` and primary protocol.
  Adjacent is exactly the nine existing ManifestPreparationCost cases, after
  primary retention in final Accept only.
- Formal baseline invocation is the card's frozen command with
  `-PreparationAttributionOperation CollectBaseline -RunId task111-baseline`.
  Normal production still uses the original 64 KiB decoder at this freeze.

### S1 baseline and S2 candidate decision — before production change

- `task111-baseline` succeeded in 43,227 ms. Its original primary artifact SHA256
  is `0a3f0773a4b93f7e482302c35906435de70a8f30789f10d03c0558f8bebe0a0d`.
  Both complete graph inventories and the 363-source definition are retained
  beside it; baseline source SHA256 equals the protocol-freeze value above.
- On the actual production entry chain, explicit 4 KiB decoding reduced simple
  eight-file preparation allocation from median 3,514,256 to 2,038,104 bytes;
  the directly nested decode/parse/projection scope removes exactly 1,474,560
  bytes (184,320 per parse) on simple and external samples. Other scopes and
  whole-preparation figures include profiler/receiver/persistence overhead.
- Baseline whole-preparation median ms, production / 4 KiB: simple 8.972 / 9.014;
  external 11.330 / 10.590; unknown 30.550 / 29.748; boundaries 11.691 / 11.457;
  large 34.891 / 35.821. Large ranges overlap (33.788–40.172 vs 34.016–45.579),
  with an exposed slower 4 KiB tail; this does not establish a throughput win.
- Select the bounded 4 KiB meta-only candidate for final comparison: it removes
  the proven fixed allocation, while the 1 KiB candidate saves only another
  73,728 bytes per eight simple files and has no consistent elapsed advantage.
  No parser/identity/content-ownership or shared StableFileReader buffer change.
  Final evidence must expose all distributions; a material unresolved regression
  would remain INCONCLUSIVE rather than be hidden or retried.

### S3 frozen acceptance admission

- Final-source development run `task111-dev03` succeeded: both real dependency
  graphs zero warnings/errors, primary 18/18 with all 100 samples, and adjacent
  9/9. No source change follows this development result.
- Stable final source SHA256:
  `13bb023ab3ac4e8c534e6cd67abeb17e0743ad59e27df7e4ec9485aeda75b848`.
- Freeze one acceptance invocation, `-Selector focused-preparation-attribution
  -RunId task111-final -HardTimeoutSeconds 600` (default operation `Accept`).
  Stop on its first failure; do not retry this frozen chain under this grant.

### Coder stable Result — 2026-10-17

- Coder is stopped after this handoff. Actual model/reasoning remain unavailable
  from the runtime interface; dispatch used native inheritance without overrides.
- Functional correctness/build checks: **PASS**. Overall task Functional verdict:
  **INCONCLUSIVE**; Evidence status: **PARTIAL** for the elapsed non-degradation
  condition, with all required raw samples/identities present. This is not a
  failed syntax, observation, ownership, build or cleanup check. Do not relabel
  the 4 KiB candidate as performance-accepted or claim a production speedup.
- Review admission: **YES**. Stable code, baseline/final evidence, both graphs,
  primary/adjacent and environment/cleanup receipts are available. Independent
  Verifier may review the frozen source/generated scope read-only, without
  rerunning SDK/tests. User/Planner owns disposition of the timing caveat and
  the retained 4 KiB candidate; Coder did not revert or retry after freezing.

#### Actual implementation and ownership

- Added only `PreparationAttributionContractTests.cs` for the generated suite,
  synchronous aggregate profiler, independent expected records and exact input/
  protocol definitions. The actual initial Inventory has no content reads; every
  measurement then enters `EnumerateFromInventory`, actual `Publish` and its
  existing `Open` readback. Persisted JSONL is compared against independently
  constructed records, GUIDs, external-object coordinates/fields, SHA256, bytes,
  filesystem fingerprints and actual run-local identity digests outside timing.
- `ProductionManifestScanner.Path.cs` adds guarded aggregate scopes around path
  resolution, both Inventory identity validations and all three presence/reparse
  observations. `ProductionProjectService.cs` adds guarded scopes around source
  prefix/classification, meta acquisition and meta decode/parse/projection.
  No production timing schema or altered observation boundary was introduced.
- `MetaYamlAdapter.cs` selects a local 4096-byte decoder buffer in production;
  Harness alone exposes the nullable size override for comparisons. The shared
  `StableFileReader.BufferSize` remains 65536. Existing strict decoding, parser,
  unknown-node traversal, leases, captured arrays and leave-open semantics remain.
- Guard wiring: `stable-reader-poc/.../UnityResDB.StableReader.Poc.csproj` defines
  the existing Harness symbol only under `ResDBValidationHarness=true`;
  `project-service-poc/.../UnityResDB.ProjectService.Poc.csproj` excludes this suite
  from Production. `Program.cs` registers only the guarded selector.
- `Run-Contract-Tests.ps1` adds the task-owned selector/baseline option and reuses
  source/build inventories, both graphs, environment guards, bounded artifact
  copying and owned cleanup. Historical selectors and TASK-109 baseline routing
  remain intact. `ProjectService.Common.ps1` was already dirty and was not edited
  by this Coder. This task card is the ninth changed/added task-owned file.
- ROADMAP, protected FixtureProject/config, consumer files, earlier task Results,
  evidence, Provider Fact accounting, Writer and shared buffer were not edited.
  No dependency, VCS mutation, private-content read, Unity/MCP, delivery/install,
  real index/rebuild or external-process termination occurred.

#### Baseline/final bindings and retained evidence

Evidence roots are repository-relative:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task111-baseline/`
and the sibling `task111-final/`. Each retains `source-inputs.json`, complete
`build-outputs.json`, four original SDK logs, the bounded full transcript, primary
JSON and `result.json`; final additionally retains adjacent JSON before cleanup.
Source inventories contain 363 inputs; graph inventories contain Harness 52 and
Production 90 output files (DLL/EXE/JSON, including dependency/runtime files).

| Binding | Baseline | Final |
| --- | --- | --- |
| Source SHA256 | `af4ccceae78c358aaed8e9eb092c46a7fafc8e738cd9b49514b9e2f030dd22a9` | `13bb023ab3ac4e8c534e6cd67abeb17e0743ad59e27df7e4ec9485aeda75b848` |
| Harness graph SHA256 | `20d7f826712e0db3d1e54879a42d022e414bef281cc000b074d406cf3a75c217` | `34554137aff241c3d7f6a1f1ac75e975d632ee70a6a6f1a5ddb25ba8a1b4f9e9` |
| Production graph SHA256 | `74f6150d57f31e278c5b93d81769312f58ca11867d282f9de586e9d9c5d0f001` | `da512929da97d0d9bc3420cc2695c6e7133d164a19add3567a20d1bb13793083` |
| Primary original SHA256 | `0a3f0773a4b93f7e482302c35906435de70a8f30789f10d03c0558f8bebe0a0d` | `d4385b3be58886fc9b8315ad9850a17b1c3b57dc6057a970fb0647f272ee8a32` |

- Input/protocol hashes equal the pre-baseline freeze above; final explicitly
  links the original baseline artifact, source and both graph digests. No source
  reset or baseline reconstruction occurred. The sidecar EXE hash is unchanged
  (`98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`), while the
  complete Production graph changes because its StableReader dependency changed.
- Final adjacent original SHA256:
  `125ff8cbf5215e826bb0b9d3f28da848266501a808f1a9be8cb13ecb91600284`.
- Both frozen chains build Harness and Production independently through their
  real references, locked restore, no-incremental Release/win-x64, max CPU 1,
  shared compilation/build servers disabled: zero warnings/errors on both.
- Primary 18/18 (including all 12 existing observation cases), 100/100 samples,
  five repetitions for each of 5 workloads × 4 modes, without omission. Final
  primary was saved before adjacent; named adjacent 9/9. Changed boundaries cover
  tiny/empty/truncated YAML and UTF-8, UTF-8/16/32 BOM, one-byte fragmented Unicode,
  decoder size edges, duplicate/alias/merge rejection, exact external objects,
  actual conflict/overflow/missing-meta policies, caller streams on success/error,
  initiating I/O error and actual lease release/cancellation via the 12-case suite.

#### Measured result and remaining uncertainty

Each row is eight source/meta pairs; elapsed is whole preparation (ms), median
[min, max]. It excludes initial Inventory, generated-file creation, expected
records, post-readback assertions and cleanup. It includes instrumentation,
content-read receiver and persistence/readback. Allocation is synchronous current
thread cumulative bytes, not a memory peak or GC-pause measurement.

| Workload | Baseline production 64 KiB ms | Final production 4 KiB ms | Allocated bytes median, baseline → final |
| --- | --- | --- | --- |
| simple | 8.972 [8.616, 11.431] | 9.730 [9.286, 11.183] | 3,514,256 → 2,037,280 |
| external | 11.330 [10.929, 12.085] | 10.768 [10.283, 11.601] | 3,601,360 → 2,125,464 |
| unknown | 30.550 [29.823, 32.530] | 40.229 [38.544, 46.764] | 7,769,264 → 6,293,976 |
| buffer-boundaries | 11.691 [11.566, 12.105] | 12.600 [12.540, 17.815] | 4,228,304 → 2,750,960 |
| large | 34.891 [33.788, 40.172] | 33.710 [32.269, 35.791] | 13,557,776 → 12,077,776 |

- Targeted fixed allocation is confirmed: nested simple/external decode/parse/
  projection medians each remove exactly 1,474,560 bytes per eight parses,
  184,320 bytes per parse. Whole-chain allocation falls in every workload.
- Elapsed non-degradation is **INCONCLUSIVE**. Unknown-meta crossed from baseline
  30.550 ms to final 40.229 ms (+31.68%, non-overlapping across-run ranges), while
  unchanged explicit 64 KiB control also rose 31.072 → 38.496 ms (+23.90%). In
  the final run, production 4 KiB is 40.229 [38.544,46.764], explicit 4 KiB is
  39.095 [38.538,42.398], and explicit 64 KiB is 38.496 [38.086,41.528]. Thus
  machine/order/cache noise affects the comparison; it neither isolates a
  candidate-caused regression nor proves its absence. The slower boundary tail
  is also retained. Do not selectively use development timing or rerun a formal
  sample to obtain a preferred verdict.
- Direct final production medians (ms) for initial Inventory / Inventory
  validations / meta acquisition / meta decode-parse-projection / source evidence:
  simple 0.712 / 1.274 / 0.568 / 0.691 / 0.212;
  unknown 0.679 / 1.293 / 0.583 / 31.285 / 0.245;
  large 0.685 / 1.328 / 0.894 / 24.023 / 0.238.
  These show generated workload sensitivity, not the real project's 152s shares.
- Production measurement is unchanged. Final collection / sorting-persistence /
  readback medians (ms): simple 3.170 / 5.214 / 1.048; unknown 33.800 / 5.944 /
  1.040; large 27.145 / 5.416 / 0.996. Independently selected medians must not be
  summed as if they came from one invocation. Raw per-invocation spans retain the
  exact tick partition and all counts.
- `presence_reparse` overlaps `inventory_validation` and also includes read-start;
  do not sum both with collection or whole preparation. Meta parsing, projection,
  SHA256 and final lease identity remain one group. Collection remainder includes
  record/iterator/fingerprint/lease-disposal work, read-start observations outside
  Inventory groups and profiler bookkeeping. Profiler scope objects/dictionary
  updates and receiver work are retained overhead, not subtracted estimates.
- Warm generated data does not establish cold-disk cost, production distribution,
  a real-project speedup, continuous memory peak, full index/publication or ≤600s.

#### Execution, environment and cleanup receipts

| Invocation | Role | Elapsed ms | Outcome |
| --- | --- | ---: | --- |
| task111-dev01 | initial wiring development | 57,532 | success |
| task111-dev02 | stabilized boundary coverage development | 43,589 | success |
| task111-baseline | pre-optimization formal baseline | 43,227 | success |
| task111-dev03 | final-source development | 44,941 | success |
| task111-final | sole frozen acceptance chain | 45,626 | success, no retry |

- Development/build/baseline cumulative 189,289 ms of 2,700,000 ms allowance;
  frozen chain 45,626 ms of 600,000 ms. Largest invocation 57,532 ms. Original
  SDK/compiler/test errors: **none**; no failing sample removed or timing retried.
- Every invocation reports `persistent_environment=unchanged`, `original_error=
  none`, `cleanup_outcome=removed`, `cleanup_error=none`. Existing guarded SDK
  probes and SDK entries force `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, compare
  User/Machine before/after and restore per-process values in their finally
  boundaries. No persistent variable or PATH edit was made.
- Owned work/artifact trees were removed by the existing validation workspace
  cleanup, preserving the bounded evidence roots above and all earlier evidence.
  No external process was stopped to achieve cleanup or admission.

### TASK-111 独立只读 Verifier 报告

**功能正确性与构建证据：PASS。整体任务：INCONCLUSIVE；证据状态：PARTIAL。** Coder 对未解决耗时退化的披露与保留数据一致，不能将当前 4 KiB 候选标记为性能验收通过。

**新增 actionable findings：无；BLOCKER：无。** 已披露的性能条件尚未关闭，由 User/Planner 决定候选去留或下一步验证，不构成要求 Coder 立即修复的新 finding。

已核实：

- 当前 363 项源码输入逐文件哈希均匹配冻结最终清单。清单摘要重算正确：`13bb023ab3ac4e8c534e6cd67abeb17e0743ad59e27df7e4ec9485aeda75b848`。
- 基线摘要为 `af4ccceae78c358aaed8e9eb092c46a7fafc8e738cd9b49514b9e2f030dd22a9`。基线至最终的输入清单仅 `MetaYamlAdapter.cs` 哈希变化；与先冻结 Harness、再修改生产缓冲区的记录一致。
- 原始 primary 文件哈希、相同 input/protocol 哈希、最终对基线源码及两个构建图的绑定全部一致。Harness 52 项与 Production 90 项构建图摘要重算正确。
- 两份 primary 均保留 18/18 正确性结果和 100 个样本；每种 workload/mode 恰有五次，顺序符合冻结轮换协议。最终 adjacent 9/9；两条构建图日志均为零警告、零错误。
- 测量确实调用实际零内容 Inventory → `EnumerateFromInventory` → `ReconcileManifestStore.Publish`，后者包含实际 `Open` 回读。独立预期记录、投影、身份摘要、字节数及观察次数均在计时外校验。
- 归因代码、比较 override、selector 和测试类具有一致的 Harness 编译边界；Production 排除新 suite。生产缓冲区改动局限于 meta 解码，未改共享 `StableFileReader.BufferSize`、解析规则、观察边界或内容所有权。未发现本次改动引入的直接功能回归。
- 边界用例覆盖严格 UTF-8/BOM、截断、碎片化 Unicode、缓冲边缘、重复/alias/merge、流所有权及原始 I/O 错误；复用的 12 项观察测试覆盖实际身份稳定性、排除、失败/取消和清理。

**已成立的收益仅是固定分配减少。** simple 的嵌套 decode/parse/projection 累计分配中位数从 1,676,800 降至 202,240 字节，即八次解析减少 1,474,560 字节、每次 184,320 字节。此值不是内存峰值或 GC 暂停收益。

**耗时非退化仍未证实。** unknown 生产路径中位数为 30.550 → 40.229 ms，跨运行区间不重叠；未改变的显式 64 KiB 对照也从 31.072 → 38.496 ms。它说明跨运行条件存在明显变化，不能据此隔离候选造成的退化，也不能证明没有退化。Coder 保留所有分布并返回 INCONCLUSIVE/PARTIAL 的处理正确。生成数据的组内计时不能外推真实项目约 152 秒的成本占比。

执行与停止状态：

- 本 Verifier 仅阅读源码、契约和冻结证据并重算哈希；未编辑任何文件，未运行 SDK/build/tests、Unity/MCP、私有资源读取、发布安装或进程终止。
- Coder 已终止；基线与最终 `result.json` 均记录成功、无原始错误、持久环境未变、清理完成；对应 owned run 目录现已不存在。
- 派发采用原生模型／推理继承，无 override；接口未暴露实际运行模型或推理等级，无法独立确认具体值。
- 当前审核终止。下一 actor 为 **User/Planner**，处理保留的 4 KiB 候选及未关闭性能条件；本报告不授权重跑、修复、交付或真实项目验收。

### User disposition — limited source/generated acceptance, 2026-10-17

User agreed ("嗯 同意") to the combined proposal to retain 4 KiB, accept its
demonstrated allocation reduction and verified functional correctness, close
this task's source/generated scope, and defer real-project performance. This
explicitly accepts the unresolved risk of elapsed regression; it is not proof
of elapsed non-degradation or a new numerical tolerance inferred from samples.

Task status is DONE for this limited accepted scope. Original Coder and Verifier
INCONCLUSIVE / PARTIAL verdicts and every raw sample remain immutable. No new
test, independent recheck, source modification or performance PASS is claimed.
There is no requirement to repeat this microbenchmark solely to obtain a better
verdict. A reproducible attributable regression remains grounds for follow-up.

No delivery/install, Unity/real rebuild or new implementation task is authorized
by this disposition. Subsequent architecture/bottleneck discussion is read-only.

## Next

- Actor: User/Planner
- Action: evaluate remaining architectural/algorithmic costs and optimization
  headroom read-only before choosing another implementation scope.
- Completed: accepted limited source/generated task; no pending finding or owned
  activity. Separate unproven gates: elapsed non-degradation, representative
  performance, complete index/publication and <=600s.
