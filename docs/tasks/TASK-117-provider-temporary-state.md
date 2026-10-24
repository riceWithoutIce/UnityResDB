# TASK-117: Provider temporary reference state

## Status

VALIDATION AND REPAIR REVIEW COMPLETE / RETENTION PENDING — Attempt2 and F1-only
independent review completed on 2026-10-19. Functional PASS / Evidence COMPLETE
with allocation tradeoff WARNING; F1 CLOSED, no pending finding. Original failed
attempt remains unchanged. Allocation retention decision remains with User/Planner.

- Parent task: `none`; follows the Route1 alignment recorded in `docs/ROADMAP.md`.
- Governing contract: `docs/contracts/fast-full-rebuild-v2.md`, sections 5.4/5.5.
- Current authorization covers the declared implementation, bounded self-checks
  and subsequent stable-result independent read-only review. No delivery or
  real-project run is included.
- Preserve TASK-103/105 accepted behavior, TASK-115 attribution limits and
  TASK-116's Harness-only sizing candidate/unchanged production sizing decision.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model/reasoning: native main-session inheritance at each dispatch; no override.
  Registered model is `gpt-6.1-sol`; disclose unavailable actual runtime metadata.
- Selection reason: representation, coordinates and output lifetimes cross the
  Consumer/Normalizer boundary. One sole writer, then one independent read-only
  reviewer after a stable stopped Result. No further delegation by either role.

## Objective

Strategic direction: reduce per-resource work and allocation before pursuing more
ordinary-route concurrency. Route1 removes independent temporary representations;
Route2 may later reuse remaining parse-session container state.

Confirmed source structure: each retained reference scalar has a ScalarCapture
wrapper; a recognized reference then constructs an occurrence and result wrapper.
Only one selected source position is consumed, with GUID-value priority over
fileID-value priority. Normalization and output callbacks execute synchronously
before Mapping pop. Existing immutable outputs can outlive that Mapping.

Hypothesis: combine scalar text/position state and use readonly value handoff
objects to reduce temporary allocation without changing semantic responsibilities.
MappingFrame grows even for ordinary mappings; value copies and existing parser,
string, output and serializer allocations remain. Net allocation and CPU/GC/wall
benefit are not established. Measure the complete synchronous Provider boundary
on fixed generated shapes, not a hand-written approximation of removed wrappers.

## Scope

- Production: `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlReferenceEventConsumer.cs`
  and `ReferenceNormalization.cs` in that same directory.
- Replace ScalarCapture slots with three raw text references and one selected
  line/column pair. Use existing captured-text presence where sufficient; add
  position-source state only if needed to express the agreed invariant.
- Convert StructuredReferenceOccurrence and ReferenceNormalizationResult to
  readonly value representations. Pass the larger occurrence by readonly
  reference through normalization/diagnostic helpers; preserve the named boundary.
- Harness: one conditional `ProviderTemporaryStateContractTests.cs` under the
  Project Service Harness source root; minimally expose existing semantic cases
  from `YamlEventPathsContractTests.cs` without running its Reduction method.
  Minimal Program/project/Run-Contract-Tests/Common selector and phase wiring.
- Ignored baseline sources/builds, task ledger and immutable run evidence under
  `.codex-artifacts/task117-development/` and the existing validation evidence
  root with distinct run IDs. Coder appends Result here; Parent appends ROADMAP
  and the returned review only after stopped stages.

## Constraints

- GUID coordinates win whenever a GUID scalar value was captured, including a
  zero GUID. fileID coordinates win only when no GUID scalar value exists.
  type does not select coordinates. Preserve Mapping-start fallback and arbitrary
  member order. ReferenceKeys records keys before values and is not capture state.
- Preserve fileID, then type, then GUID validation order, exact diagnostics/raw
  payloads, relation/path/document/coordinate fields, pseudo-reference rejection,
  duplicate/complex-value handling and type-only mapping behavior.
- Define invalid default occurrence handling deliberately before dereference;
  keep empty-result rejection. Successful normalization yields exactly one Fact
  or Diagnostic. Do not add per-call boxing or a replacement heap wrapper.
- Preserve scalar/depth/occurrence/fact/diagnostic counter meanings and
  AnalyzeMapping -> callback -> scalar accounting -> pop -> path restoration
  ordering, including exceptions. Immutable Fact/Evidence/Diagnostic/batch
  ownership is unchanged; no mutable borrowed work state escapes.
- Preserve all task-start dirty/untracked content, Fixture/config, installed
  releases and historical evidence. Capture pre-edit bytes for touched production
  files and restore only task-owned deltas if directed; never reset/checkout.
- Every SDK entry, including version/build probes, uses existing process-only
  environment guards: disable global-tools PATH registration, certificate
  generation and telemetry; isolate CLI/cache/temp, restore process variables
  and compare persistent User/Machine environment before/after every command.
- No new dependency/download, parser replacement, pools/container reuse, output
  codec/batching change, TASK-116 integration, concurrency/Bridge/Writer tuning,
  private Assets/SQL, AIServer Memory/Wiki, Unity/MCP/BatchMode, publication,
  installation, index runs, Git publication or external-process termination.
- Coder owns all task writes while executing. Parent waits without reviewing or
  adding repairs. Verifier remains read-only and returns consolidated findings
  once to User/Planner; no direct repair requests to Coder.

## Non-goals

Route2 implementation, broad architecture rewrite, full profiling, TASK-114/115/116
reruns, representative ZT performance, Full Rebuild completion and delivery.

## Acceptance Criteria

- [ ] ScalarCapture wrappers are removed from the changed production path;
  occurrence/result remain named readonly value boundaries without boxing.
- [ ] Exact expected Facts/Evidence/Diagnostics, paths/coordinates/order, numeric
  failure precedence, counters and retained-output lifetimes remain valid.
- [ ] Invalid default value states are explicitly handled; an empty normalization
  result cannot silently become a successful emission or be dropped.
- [ ] Production and Harness affected graphs build with zero warnings/errors;
  ten primary groups and the one nine-case adjacent suite below pass.
- [ ] One fixed baseline/candidate allocation comparison preserves every cell,
  exact equal-work/output bindings, ordinary-mapping cost and sparse/dense deltas.
  Missing or contradictory allocation evidence is reported without extrapolation.
- [ ] Stable stopped Coder snapshot, source/build/evidence identities, complete
  command ledger and environment/preservation receipts admit independent review.

## Gate Classification

- Functional hard gates: changed required outputs/errors/lifetimes/counters,
  unsafe default state, unexpected ownership escape or failing scoped checks.
- Evidence warnings: net allocation increase, insufficient allocation saving,
  baseline/candidate environmental mismatch or incomplete comparison. These do
  not turn correctness PASS into a performance claim or authorize tuning.
- Allocation tradeoff: record absolute bytes/parse, relative delta and counts for
  all three shapes. Any ordinary/sparse increase, or absence of dense saving,
  requires a User/Planner retention decision after review. Leave the local
  candidate and evidence identifiable; do not automatically publish, integrate
  Route2, revert unrelated work or claim optimization acceptance.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Add focused selector `focused-provider-temporary-state` to the existing
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`.
  Declare `-ProviderTemporaryStatePhase CollectBaseline|Accept`; no default `all`.
  Run that wrapper once per phase with distinct task117 run IDs and an explicit
  remaining `-HardTimeoutSeconds`. Record expanded exact commands in Result.
- Total new-task SDK/build/test command allowance: 600 seconds, expected below
  ten minutes; one cumulative ledger includes setup failures and both phases.
  Routine pre-acceptance compile/wiring fixes are allowed within that allowance.
  Preserve all errors. Stop on scope/semantic conflict or budget exhaustion;
  do not reset the ledger, enlarge fixtures, repeat accepted cells or tune inputs.
- Baseline: finish Harness/fixture wiring while the two production files remain
  byte-identical to task start. Freeze source, runtime/options, corpus and Harness
  source hashes, run CollectBaseline, and retain its exact sources/binaries/raw
  cells. Then change production representation only; comparison code and fixtures
  are frozen. If comparison code must change, stop and report non-comparability.
- Fixed corpus: three generated single-document GameObject inputs, each with
  256 sibling mappings named `n000` through `n255`. Ordinary mappings contain
  `{label: ordinary, value: 7}`. Reference mappings contain fileID `21`, GUID
  `81000000000000000000000000000002`, type `2`, cycling all six key orders by
  sibling index. Ordinary shape has zero reference mappings; sparse replaces
  every 32nd mapping starting at index 0 (8 references); dense replaces all
  256 mappings. Freeze UTF-8 bytes/hashes before baseline. Both phases use source
  GUID `81000000000000000000000000000001`, source path
  `Assets/TemporaryState.asset`, attempt ID `task117-temporary-state` and
  FactBatchLimits `(128, 1_000_000)`, with diagnostic events and retained document
  summaries disabled. No private corpus or TASK-115 generated corpus reread.
- Measurement boundary: actual synchronous `UnityYamlReferenceProvider.Execute`,
  including consumer, normalization, emitted lifecycle/batches and the same
  output-collecting sinks. Preconstruct YAML outside measurement. Two warmup
  parses per shape, then three rounds of eight measured parses per shape, in
  ordinary/sparse/dense order in each phase: nine cells per implementation,
  eighteen total. Use same-thread allocation deltas and verify thread identity;
  no asynchronous sinks, forced GC, cache purges, mode tuning or trace collection.
  Include per-parse reader/consumer/output-collection overhead identically.
  Output comparisons/hash/report work occurs outside the measured regions.
- Compare complete outputs and all counters for every parse, not counts alone;
  assert independent expected outputs/counts for each shape. Retain baseline and
  candidate cells individually with source/build/runtime/corpus bindings, elapsed
  ticks descriptively, and allocation medians/ranges. No wall-time threshold,
  adaptive run enlargement, causal GC claim or end-to-end speedup verdict.
- Ten primary groups in Accept: reuse Golden, Dense, Diagnostics, Coordinates,
  DiagnosticEvents, Failures(false), Failures(true) from YamlEventPathsContractTests;
  add actual value-default/empty-result validity, retained outputs across later
  mappings/documents, and combined invalid numeric/GUID precedence plus type-only
  mapping behavior. Existing six-order/zero-GUID coordinate cases are reused,
  not duplicated. Save primary results before adjacent dispatch can fail.
- One adjacent suite: `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`
  (nine existing cases). Do not invoke the aggregate event/path Reduction suite,
  full repository contracts or old performance selectors. Accept runs the frozen
  semantic/allocation chain once; stop at first failed required check and preserve
  partial cells/results. A new frozen attempt requires a separate decision.
- Stable review admission: Coder stopped; full change disclosure, task-start and
  final source digests, raw inventory/build hashes, functional results, allocation
  cells/tradeoff, every command/error/exit/time and environment receipts retained.
  Verifier reviews these and immediate changed semantics only; no SDK/test or
  measurement rerun. Repair re-review covers original findings and immediate
  regressions only; follow the user-provided review severity boundaries.

## Result

### Coder Result — 2026-10-19

- Execution mode: subagent, sole Coder. Native main-session model/reasoning
  inheritance; no override. Actual runtime model/reasoning metadata is unavailable.
- Functional verdict: **INCONCLUSIVE overall**. The ten declared primary groups
  passed. Both baseline and candidate Harness/real Production graphs built with
  zero warnings/errors. The nine-case adjacent suite is **NOT_RUN**, because the
  preceding comparison gate failed. No production semantic failure was observed;
  this is not a complete functional acceptance.
- Evidence status: **PARTIAL**. CollectBaseline succeeded; the single Accept
  chain stopped at `temporary_state_environment_mismatch:runtime_options` after
  all nine candidate cells had completed. All eighteen original cells remain
  intact. No helper/input edits, retry, larger fixtures or additional SDK entry
  followed that stop.

### Implementation and scope

- Consumer now retains three scalar text references and one selected position.
  Mapping-start coordinates initialize the position; a captured GUID value
  always wins, including zero/empty GUID text; a fileID value updates it only
  before a GUID value exists; type leaves it unchanged. StartLine remains for
  complex-value errors; the old separate StartColumn property is no longer
  needed after initializing selected coordinates. ScalarCapture is removed.
- Occurrence and normalization result are readonly record structs. Occurrence is
  passed by `in` through Normalize/CreateDiagnostic. Missing source identity/path
  state is rejected before payload parsing. Result.EnsureValid rejects default
  empty results with the existing `reference_normalization_empty` error and also
  rejects both-output state. Consumer calls that check before output accounting
  and callbacks. No production boxing, pooling or mutable borrowed output added.
- Production changes are confined to the two declared files. Harness changes:
  the new conditional ProviderTemporaryStateContractTests, internal exposure of
  seven existing semantic cases without Reduction, guarded Program registration,
  explicit non-Harness project exclusion, focused wrapper/phase wiring, and
  conditional per-SDK command/environment receipts in ProjectService.Common.
- Baseline freeze contains 373 source inputs. Between baseline and candidate,
  exactly the two declared production files changed; comparison Harness and
  fixtures stayed byte-identical. Three frozen UTF-8 inputs are 9,281 / 9,553 /
  17,985 bytes, with 0 / 8 / 256 references. Every warmup and measured parse
  independently matched complete typed lifecycle outputs and all counters.

### Original failure and read-only diagnosis

The frozen Compare method compares baseline JsonElement.GetRawText() against
the compact raw JSON from JsonSerializer.SerializeToElement(metadata). The
baseline report is indented. Primitive metadata fields match, but runtime_options
is an object, so insignificant whitespace triggers the original mismatch. This
is a Coder-authored Harness defect. Read-only parsing of the retained records
confirms logically equal runtime options; it does not replace the failed gate,
complete the original attempt, or authorize changing the frozen comparison.

Primary PASS groups: Golden, Dense, Diagnostics, Coordinates, DiagnosticEvents,
Failures(false), Failures(true), actual default occurrence/empty result checks,
retained outputs across later mappings/documents, and combined fileID/type/GUID
validation precedence plus type-only mappings. The immutable primary receipt
was saved before the failed comparison and before any adjacent dispatch.

Descriptive raw allocation medians only (bytes/parse; comparison acceptance
remains incomplete):

| Shape | Baseline | Candidate | Candidate minus baseline |
| --- | ---: | ---: | ---: |
| Ordinary | 630,816 | 632,880 | +2,064 (+0.3272%) |
| Sparse | 647,472 | 647,552 | +80 (+0.0124%) |
| Dense | 1,157,520 | 1,096,096 | -61,424 (-5.3065%) |

The ordinary/sparse increases require a User/Planner retention decision even
after a repaired comparison passes. No optimization acceptance, representative
CPU/GC/wall gain or end-to-end speedup is claimed. The local candidate remains
identifiable; no automatic revert, Route2 integration or publication occurred.

### Commands, budget, preservation and stable evidence

Exact wrapper commands, run once each:

```powershell
& ./Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-temporary-state -ProviderTemporaryStatePhase CollectBaseline -RunId task117-baseline -HardTimeoutSeconds 600
& ./Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-temporary-state -ProviderTemporaryStatePhase Accept -RunId task117-accept -HardTimeoutSeconds 549
```

- Cumulative wrapper wall time, conservatively covering all SDK/build/test work:
  **102.8556118 / 600 seconds** (50.913764 + 51.9418478). Exit codes 0 / 1.
  Sixteen SDK process receipts retain expanded arguments, exit codes, elapsed
  times and guard settings. Both wrapper receipts show process environment
  restored and persistent User/Machine environment unchanged; all sixteen SDK
  receipts show persistent environment unchanged. No SDK setup failure occurred.
  A pre-SDK shell quoting/wiring attempt exited 1 without output or file changes;
  it did not enter the SDK or run a test and is separately disclosed in local
  development notes. Remaining budget is not permission for a second attempt.
- Task-start bytes were captured before edits. Seventy-five unrelated
  dirty/untracked/deleted paths, including Fixture/config, hash-match task start.
  Historical TASK-115/116 evidence and production sizing were not rewritten.
- Evidence roots: `.codex-artifacts/task117-development/` and
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task117-baseline/`
  plus sibling `task117-accept/`. Retained files include task-start inventory and
  bytes, 373-source baseline/final archives, corpus bytes/freeze, both phase build
  binaries, source/build manifests, original reports/transcripts, SDK/command
  ledgers, primary receipt, preservation receipt, read-only failure analysis,
  descriptive raw deltas, and `stable-snapshot.json` binding the stopped state.
- Not run: nine adjacent cases, full contracts, old selectors/performance runs,
  Unity/Editor/Runtime/ZT, private resources, delivery/install/index/release.
  No commits, staging, reset, cleanup of user state, or external process stops.

### Independent read-only Verdict — 2026-10-19

- Functional verdict: `INCONCLUSIVE`; Evidence status: `PARTIAL`. Stable stopped
  snapshot review complete; full acceptance remains incomplete. No new production
  correctness finding or BLOCKER. Native main-session inheritance, no override;
  actual runtime model/reasoning metadata unavailable.
- F1 (P2, Harness evidence defect): ProviderTemporaryStateContractTests compares
  baseline `GetRawText()` with compact freshly serialized metadata at lines116-118.
  Indented and compact `runtime_options` objects have identical logical content
  but different raw whitespace. This matches the original error and blocks the
  formal comparison and nine adjacent checks. A narrow repair would compare JSON
  structure/typed fields while retaining every required identity/value check;
  it must not normalize away real environment differences. No repair or rerun
  was performed. Preserve the original failed frozen attempt unchanged.
- Static production review confirms GUID-value position priority (including
  zero/empty GUID), fileID fallback, type non-selection and Mapping fallback;
  fileID/type/GUID validation order, pseudo/complex/type-only behavior and exact
  output payloads remain. Readonly value/in boundaries reject invalid defaults
  and empty/double results without normal-path boxing. Immutable output ownership
  and mapping callback/accounting/pop/path order are preserved.
- Verified17 stable receipts,19 raw evidence files,334 archived build files,
  nine task-owned current files and373 final source inputs. Baseline/final source
  archives match; source delta is exactly the two allowed production files;
  Harness/corpus unchanged. Both phases build both real graphs with zero
  warnings/errors. Ten primary groups PASS;18 raw cells have equal per-parse
  output hashes/work. Environment metadata is logically equal on read-only
  inspection; that observation does not replace the failed formal comparison.
- Nine adjacent cases remain NOT_RUN. Command total102.8556118/600seconds,
  sixteen SDK environment receipts and both wrapper restoration receipts agree;
  seventy-five unrelated paths are preserved. No post-failure changes/reruns.
- Ordinary +2064B/parse, sparse +80B/parse and dense -61424B/parse remain
  descriptive unaccepted allocation tradeoffs. User/Planner decides retention;
  no representative CPU/GC/wall claim, automatic repair, Route2 or delivery.
- Verifier performed no writes, SDK/build/test/benchmark rerun or Coder contact.
  This bounded review is stopped; any repair review covers F1 and immediate
  regressions only.

### Attempt2 authorization — 2026-10-19

User authorized the proposed F1-only repair and one new frozen validation
("授权"). This amendment supersedes the stopped-attempt hold only for the
following corrective chain. Original Result, Verdict, snapshots and run IDs stay
immutable; they do not become PASS retroactively.

- Coder resumes as sole writer; same native inherited settings, no override.
  Repair only the Harness metadata comparator and its directly relevant checks.
  Compare JSON structure or typed fields, accepting formatting/property-order
  differences while rejecting changed/missing/extra values, null/type changes.
  Exercise equivalent indented/compact and actually unequal metadata with the
  helper used by Compare; do not weaken any existing environment identity gate.
- Current production sources and corpus remain byte-identical to the original
  candidate snapshot. For the new baseline, use the preserved pre-Route1 two
  production files in an isolated owned source staging root with the SAME repaired
  frozen Harness as candidate. No production checkout swapping, Git operations or
  change to previous source archives. Archive the exact staged graph/builds.
  Minimal ignored orchestration to run existing guarded runner in that owned root
  is allowed; capture new source/build identities for each phase.
- Freeze the repaired comparator/Harness before the new CollectBaseline; use new
  attempt2 baseline/accept run IDs and new immutable receipts. Execute the original
  fixed shapes, two warmups and nine cells per phase, ten original primary groups
  and the nine-case adjacent suite, plus direct F1 comparator checks. No input,
  repetition-count, production-semantic or workload changes, tuning or extra
  benchmark. No second acceptance retry after first required failure.
- Retain one cumulative task budget of600seconds: original102.8556118seconds
  remains charged, leaving at most497.1443882seconds for all new SDK/build/test
  commands, including setup failures/self-checks. Charge both staging and current
  checkout commands to the same append-only/new-receipt cumulative ledger.
  Environment isolation/restoration and protected-state rules remain unchanged.
- Stop with a new stable snapshot and original-attempt preservation receipt.
  Independent Verifier rechecks F1/comparator rejection tests, unchanged production
  and corpus, new comparable evidence and immediate regression results only;
  no broad production audit, SDK/test/benchmark rerun or contacting Coder.
- Functional completion does not accept the ordinary/sparse allocation tradeoff.
  Report the frozen new data for User/Planner's retention decision. Route2,
  publication/install and representative runs remain outside authorization.

## Next

- Actor: Independent Verifier, then User / Planner
- Action: F1-only repair review of stopped Attempt2 snapshot and immediate
  regression evidence. User/Planner then decides the ordinary/sparse allocation
  tradeoff. No Route2, delivery or additional run is authorized by completion.

## Attempt2 Coder Result — 2026-10-19

- Functional verdict: **PASS** for the frozen generated scope. Evidence status:
  **COMPLETE** for the repaired comparable chain, with **WARNING** for the
  ordinary/sparse allocation retention tradeoff. Original attempt remains
  INCONCLUSIVE/PARTIAL and its error, sources, builds and cells are unchanged.
- Native main-session model/reasoning inheritance, no override; actual runtime
  model/reasoning metadata unavailable. No additional agent or external operation.
- F1 repair: Compare now uses a structural JSON helper. Exact property names and
  values remain required, object order/whitespace are ignored, array order and
  scalar kinds are retained, duplicate fields are rejected. Both phases execute
  twelve symmetric focused checks: indented equality, property-order equality,
  changed string/number/boolean, missing/extra field, null-to-string/object,
  number-to-string, array-order change and duplicate field rejection. All pass.
- Current checkout production files are byte-identical to the original candidate.
  Only the Harness comparator, its direct tests and report receipts changed in
  tracked/untracked task source. Both isolated roots contain the same repaired
  Harness; their source delta is exactly the two pre-Route1/candidate production
  files. The current production checkout was never swapped. Corpus/expected
  shapes/iterations/measurement remain unchanged and match original UTF-8 hashes.
- Isolated runner adaptations are ignored/local: distinct baseline receipt ID and
  build archive root; make source-enumeration exclusions relative to the staged
  repository root so its ancestor `.codex-artifacts` does not omit source inputs.
  Both phases bind all373 source inputs. Exact staged sources, ancillary build
  inputs and compiled binaries remain archived under owned stage roots.

### Setup failure retained, then permitted pre-sampling wiring correction

The first staged baseline command failed before any comparator/primary test or
allocation cell: MSB3030 could not copy existing
`Tools~/unity-yaml-provider-poc/licenses/YamlDotNet-LICENSE.txt`, omitted from the
initial staging inventory. Original error, four SDK process receipts and failed
run evidence remain immutable. Planner clarified the task's existing allowance
for routine pre-acceptance compile/wiring fixes still applies: this is before
baseline sampling/Accept, not another frozen acceptance attempt. Copied only the
existing required license into both owned roots; checked the immediately related
CopyToOutput schema/notices/licenses inputs. No Harness, production or corpus
changes followed this correction. Used a new baseline-ready run ID; did not
overwrite the failed ID or reset the budget.

### Completed frozen validation and allocation tradeoff

- Baseline-ready and candidate: Harness and real Production graphs each built
  with zero warnings/errors. Twelve F1 checks pass in each phase. Candidate ten
  primary groups and one nine-case ordinary single-stream adjacent suite pass.
  Primary receipt closes before comparison/adjacent dispatch.
- Same repaired Harness hash in both phases:
  `950da3448e21658b0159024c724c6ba9c0c4a99a487d82dc76c93df8a23f9753`.
- Staged baseline source:
  `5e8849afc850e0b2027ee634e9745687dc5b8f12299443399770374019266dff`.
  Staged candidate source:
  `4f81ea0aa25c42e443d453f6db86f5abdad2e821f2f107927c5a80e658013fd8`.
  Separate path-based repository identities are retained for the two owned roots;
  exact source/production delta and transferred baseline report hash bind them.
- Eighteen cells retained, every parse independently matched full lifecycle
  outputs and all counters; Compare verifies same runtime/options/Harness,
  corpus/expected outputs and corresponding per-parse output hashes/work.

| Shape | Baseline median B/parse | Candidate median B/parse | Candidate delta |
| --- | ---: | ---: | ---: |
| Ordinary | 630,816 | 632,880 | +2,064 (+0.3272%) |
| Sparse | 647,472 | 647,552 | +80 (+0.0124%) |
| Dense | 1,157,520 | 1,096,096 | -61,424 (-5.3065%) |

These net generated Provider-boundary results include ordinary Mapping growth.
They reproduce the prior descriptive deltas, but only Attempt2 completed the
formal comparison. User/Planner retention is required for ordinary/sparse
increases. No CPU/GC/wall improvement or representative speedup is claimed.

### Exact commands, cumulative budget and stable handoff

All commands use the staged source root as working directory and the existing
guarded wrapper. First two commands run in
`.codex-artifacts/t117a2-baseline`; Accept in sibling `t117a2-candidate`:

```powershell
& ./Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-temporary-state -ProviderTemporaryStatePhase CollectBaseline -RunId task117-attempt2-baseline -HardTimeoutSeconds 497
& ./Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-temporary-state -ProviderTemporaryStatePhase CollectBaseline -RunId task117-attempt2-baseline-ready -HardTimeoutSeconds 473
& ./Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-temporary-state -ProviderTemporaryStatePhase Accept -RunId task117-attempt2-accept -HardTimeoutSeconds 420
```

- Command exits1/0/0; wall times23.8052539 /52.6363336 /54.4734377seconds.
  Original102.8556118seconds remains charged; task total **233.770637/600seconds**.
  Attempt2 has20 SDK receipts (including setup failure); each retains arguments,
  elapsed/exit and persistent-environment check. All wrapper process environments
  restore and persistent User/Machine environments remain unchanged. No SDK/test
  entry occurred outside these three wrappers; no cells/Accept repeated.
- New receipts/snapshot: `.codex-artifacts/task117-attempt2/`, including commands,
  direct comparator results in phase reports, both stage source inventories,
  full build archives, original-attempt preservation receipt and
  `stable-snapshot.json`. Failed and successful raw runner evidence remains under
  each stage's owned `.codex-artifacts/unityresdb-validation/evidence/project-service/`.
- All original1,207 evidence/archive files are hash-bound and verified unchanged.
  Current production, corpus and unrelated task-start dirty/Fixture/config bytes
  remain preserved. No pools/Route2, tuning, old-task rerun, Unity/private-resource
  access, delivery/install/index operation, Git publication or process termination.
- Coder stops after distinct Attempt2 stable snapshot. Independent repair review
  is limited to F1 and immediate regression evidence; no SDK/test rerun required.

### Attempt2 independent repair Verdict — 2026-10-19

- F1 CLOSED. Functional PASS; Evidence COMPLETE, with allocation tradeoff WARNING.
  No immediate regression or new BLOCKER/finding. Review is stopped. Native
  main-session inheritance, no override; actual runtime metadata unavailable.
- Structural comparison ignores JSON whitespace/object order while preserving
  exact names/count, duplicate-field rejection, scalar kinds/values and array
  order. All five environment identity checks remain. Twelve symmetric cases
  exercise the same helper used by Compare in both phases.
- Snapshot SHA256 `96c5b570efd136eeb9149301a9c42f0cdb2c563d972e427be5ee4b3d00c992b1`
  matches handoff. Verified29 stable receipts,24 raw files,334 build archives,
  both382-file stage freezes and original1207 files. Current production/corpus
  remain unchanged; repaired current-source delta is Harness-only. Stage delta
  is exactly the original two production files; same repaired frozen Harness.
- Both successful phase reports complete;12 comparator checks each, ten primary
  groups, nine adjacent cases and18 equal-work/output-bound cells pass. Both real
  graphs build zero warnings/errors in each phase. Distinct staged repository
  identities are disclosed and bound by exact source inventories/transferred
  baseline report hash; no identity assertion was silently weakened.
- The missing staged license build failure occurred before sampling and produced
  no sampling report. Original failure/four SDK receipts are preserved; only
  existing declared ancillary inputs were copied, then a distinct baseline run
  succeeded. No Accept repeat. Total233.770637/600seconds includes that failure
  and the original attempt;20 new SDK and wrapper receipts confirm environment
  guards/restoration. Seventy-four new-attempt unrelated state paths preserved.
- Formal allocation results reproduce ordinary+2064B/parse(+0.3272%), sparse+80
  (+0.0124%), dense-61424(-5.3065%). These do not establish representative CPU/GC/
  wall benefit. User decides retention; no automatic Route2 or delivery.
- Verifier did no writes, SDK/test/benchmark rerun, Coder contact or broad audit.

### Current handoff after repair review

Completed: F1-only repair, one new frozen validation and bounded repair review.
Next actor: User / Planner.
Next action: Decide whether to retain the candidate's allocation tradeoff.
No further implementation, measurement, review or delivery is pending under the
current authorization.
