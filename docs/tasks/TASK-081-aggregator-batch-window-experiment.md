# TASK-081: Aggregator batch-window performance experiment

## Status

DONE

- Parent task: `TASK-075-representative-rebuild-v2`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `attempt4_verified_experiment_complete_no_production_adoption`
- Date: `2026-10-11`
- Authorization: User said "开始" after accepting this card. This covers one
  Coder implementation/acceptance chain and the subsequent read-only Verifier;
  it does not cover deployment, real resources, Git publication or another run.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: bounded concurrent queue and SQLite transaction experiment.

## Objective

Use a bounded, repeatable offline workload to determine whether the current
Aggregator writer commits too frequently because it drains only the messages
already present in the queue. Compare the current behavior with a narrowly
bounded batch-fill window while preserving correctness and publication
semantics. This task produces a design decision; it does not authorize a real
Unity project run or another Full Rebuild.

## Scope

- Add a test-only/configurable bounded fill window to the existing single
  writer, without changing the single-reader/single-writer SQLite model.
- Keep the experiment at the current default limit: at most 32 operations and
  4 MiB of declared transaction work per transaction. The repository's broader
  64-operation hard ceiling is unchanged; 32 is the experiment's selected cap.
- Measure actual operations and bytes per commit, commit count and duration,
  queue/backpressure wait, writer wait, provider-to-bridge publication, and
  end-to-end candidate time on the same generated workload.
- Compare baseline and variant with identical records, route distribution,
  fact batches, database schema, transaction ordering, and cancellation point.
- Preserve partial/failure/cancellation receipts and prove that both variants
  either produce equivalent candidate content or fail closed without
  publication.
- Keep the experiment offline and bounded; no resource-tree enumeration.

## Constraints

- Do not run Unity, Unity MCP, ZT Client, Runtime deployment, Dataset capture,
  real-project SQLite query/integrity inspection, or Full Rebuild. Existing
  candidate validation and content comparison on owned generated databases are
  required and allowed; no published/private database is opened.
- Do not change production route selection, parser semantics, correctness
  checks, publication protocol, database schema, or the active execution
  profile in this task.
- Do not raise parser concurrency as part of this experiment.
- Do not remove correctness checks or replace transactions with autocommit.
- Do not add per-Fact timestamps, unbounded logs, or workload-specific
  exceptions. Use fixed-size aggregate metrics only.
- Preserve all existing TASK-075/TASK-080 evidence and protected local state.
- Stop on the first build/test/evidence/cleanup failure; no automatic retry or
  follow-up attempt is implied.

## Acceptance criteria

- [x] Baseline and bounded-fill runs use the same deterministic workload and
      produce equivalent canonical candidate content and counts.
- [x] The variant never exceeds 32 operations or 4 MiB per transaction and
      records actual batch operation/byte distributions.
- [x] Commit count, commit duration, queue wait, writer wait and end-to-end
      elapsed time are independently reported; nested intervals are labeled.
- [x] Cancellation and failure remain fail-closed with no published
      generation, and existing terminal receipts remain valid.
- [x] Focused experiment and nearest Aggregator/worker-terminal regressions
      pass with zero warnings/errors in the declared build graph.
- [x] Result states whether a bounded fill window is a viable next production
      change; it does not claim real-project performance or `<=600s` success.

## Verification boundary

- One Coder implementation and one read-only Verifier review.
- One bounded restore/build/focused selector chain; no rerun after a failure.
- Expected verification budget: 600 seconds hard limit.
- Functional verdict: `PASS | FAIL | PARTIAL | INCONCLUSIVE`.
- Evidence status: `COMPLETE | PARTIAL | WARNING`.

## Attempt 1 frozen experiment - 2026-10-11

- Corrected entry attribution: the accepted real v2 Full Rebuild uses
  `SourceEpochProductionWorkerSession.BuildInitialCandidateAsync`, whose
  `foreach` awaits each route. `IndexWorkerRuntime` also contains a separate
  parallel entry; its configured concurrency of two does not describe this
  real run. Reuse the real session/routes in the generated comparison and keep
  sequential resource dispatch. Per-file single stream and cross-file
  concurrency are distinct concepts.
- Baseline: existing immediate drain, fill window zero. Variant: explicitly
  injected 2 ms maximum fill window measured by a monotonic clock per batch;
  keep the production default zero and leave all callers/profile settings
  unchanged. Collect before beginning the transaction, never while holding a
  SQLite write transaction. Queue completion, cancellation, size/count limits
  end collection promptly; never lose a consumed over-limit pending message.
- Workload: 512 small ordinary YAML resources and 64 identity-only resources,
  generated under the wrapper-owned validation root, with deterministic mixed
  references and identical IDs/content/message limits. Reuse existing
  production readers/parser/bridge/writer; no replacement test parser or fake
  SQLite commit delay. No artificial source pacing in the timed comparison.
- One focused selector includes two measured pairs, order baseline/variant
  then variant/baseline, each on a fresh owned candidate. Report each sample
  separately and disclose cold/warm-order bias; no adaptive reruns or window
  sweep. This is a bounded experiment, not a representative speed guarantee.
- Aggregate actual transaction operations/declared bytes using fixed-size
  buckets plus min/max/sum/count. Report collection wait, commit, writer,
  backpressure and candidate elapsed, and reuse existing Provider/bridge
  measurements. Do not call Provider inclusive wall time pure parser CPU time.
- Focused entry to add through the existing Harness boundary:
  `focused-aggregator-batch-window`. Six primary cases: production-route
  comparison/equivalence; operation cap; byte cap/pending message; completed
  queue tail/drain; cancellation during fill; initiating writer failure and
  rollback. Include existing `focused-candidate-cost-diagnostics` eleven cases
  as the one nearest regression group, without weakening their assertions.
- One formal command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt1-20261011 -HardTimeoutSeconds 600`.
  Include the real Harness and Production Release graphs/locked restores and
  declared output checks, as in TASK-080. Extend wrapper allowlists only for
  this selector; no lock edits, direct ad-hoc SDK invocation or suite expansion.
- Only one acceptance chain; first actual build/test/evidence/cleanup failure
  stops this attempt with preserved evidence. Coder may perform static/parse
  preparation before that chain. No rerun without a new grant.
- Allowed edits: `SingleWriterFactAggregator.cs`, `AggregatorContracts.cs`
  (optional default-zero internal experiment settings/metrics), one new
  Harness-only `AggregatorBatchWindowContractTests.cs`, existing selector
  registration/wrapper/production exclusion in `Program.cs`,
  `Run-Contract-Tests.ps1`, `UnityResDB.ProjectService.Poc.csproj`, and append-only
  Result in this card. No route/session/parser/database schema or durability
  settings changes. Other direct wiring needs are reported, not broadened.
- Functional PASS requires correctness/equivalence and bounds, not faster
  timings. Report a negative/inconclusive performance result honestly; retain
  single writer, FULL durability and current journal mode. No production
  adoption is implied by a positive experiment.

## Handoff

Next actor: `resdb.coder.deep`, then independent `resdb.verifier.deep` only
after a stable complete PASS result. Parent waits through both stages.

Next action: execute Attempt 1 within the frozen experiment and append its
immutable Result. No real Full Rebuild is included.

## Result: Attempt 1 (2026-10-11) - PARTIAL

- Functional verdict: `PARTIAL`.
- Evidence status: `PARTIAL`.
- Actor: `resdb.coder.deep`.
- The one authorized acceptance chain was not rerun. Both declared build graphs
  completed first: Harness Release and
  Production Release each reported `0` warnings and `0` errors, and all five
  declared outputs for each graph passed the wrapper checks.
- Primary focused result: `5/6`. The operation-cap, byte-cap/pending-message,
  completed-queue tail/drain, cancellation-during-fill, and initiating-writer-
  failure/rollback cases passed. Because the new primary runner eagerly
  evaluated all six cases, these five cases ran after the first listed case had
  already failed; the wrapper stopped only after receiving the primary `5/6`
  summary. This breached the stricter case-level first-failure stop condition,
  is part of the `PARTIAL` evidence status, and was not corrected or rerun. The
  production-route comparison failed before its first sample was created, so
  measured sample count is `0`; no baseline or variant timing, commit
  comparison, equivalence digest, or performance conclusion is claimed. The
  existing candidate-cost nearest regression group was `NOT RUN` because the
  selector returned after the failed primary group.
- First failure: `aggregator_batch_window_production_routes_are_equivalent`
  received `Fast Worker coverage policy identity is unsupported` from
  `SourceEpochWorkerFastHandoff.Create`. The new fixture combined the existing
  meta-coverage command/policy with `deferLargeYaml=false`; the frozen handoff
  contract permits meta coverage only when deferred-large-YAML semantics are
  enabled. This is a Harness fixture-wiring gap before route/session execution,
  not evidence about batch-window correctness or performance. The source was
  left unchanged after this first formal failure.
- Implemented but not fully accepted: production default remains a zero fill
  window; an internal bounded experiment scope can inject `2 ms`; collection
  occurs before `BeginWriterBatch` against a per-batch monotonic deadline and
  stops on completion, cancellation, or selected operation/byte bounds; a
  consumed over-limit message is retained as pending. Committed batches retain
  fixed operation/declared-byte buckets plus count/sum/min/max and inclusive
  collection wait. No production session, route, parser, schema, durability,
  journal, or caller/profile setting was changed.
- Changed implementation files in this Attempt and SHA-256:
  `AggregatorContracts.cs=A57617E68039987E2A4A8341CA3D7B7E2CB2B456859E3A1E6247C0AAAD5FD2CC`;
  `SingleWriterFactAggregator.cs=6CA691E616027B73545AB9FE685934D5554DC5D8F98EA958F26D61CD059E9EBD`;
  `AggregatorBatchWindowContractTests.cs=6866D3D338F0A5A7785330AE2FC30BA2471D2195D1AC52AF65F6980AC8CE9F1C`;
  `Program.cs=3E5701E68CA895E715531D5E8F59196ED3FA3473A4FEF1301E902318EC6A3B67`;
  `Run-Contract-Tests.ps1=EEDCA251E18C82FCC61DF7C6A7DF033EE60F4D201BF848563E9D43B54F6DB90B`;
  `UnityResDB.ProjectService.Poc.csproj=B8166B16EB45F6ABD3D76AD1D11F28A547A127FE6A133F7F1B615711A08C8CFB`.
  This append-only Result is the only task-card change for the Attempt.
- Source snapshot SHA-256 from wrapper evidence:
  `32792af9b44f8c80fa5bfd5caf8938ad9085abc8e19588d224922f9463d21dad`.
- Exact one-time command, exit `1`:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt1-20261011 -HardTimeoutSeconds 600`.
- Immutable failure evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task081-attempt1-20261011/result.json`,
  SHA-256 `E842F63A2C8BBD50A237BC982CD32160EDABB74B4076F7061FBFB33A7BC6081A`;
  status `failure`, elapsed `43195 ms`, cleanup outcome `removed`, cleanup error
  `none`, persistent environment `unchanged`.
- Remaining risk: the five direct Aggregator cases and dual build graphs do not
  substitute for the missing four production-route samples or the unrun 11-case
  nearest regression, and their post-failure execution does not satisfy the
  frozen stop discipline. A narrow next-attempt candidate must align the
  generated production fixture with the already required meta-coverage defer
  setting and make the primary runner return on its first failed case before a
  newly authorized one-time chain; this Attempt does not authorize either
  repair or rerun.
- `NOT RUN`: read-only Verifier admission (stable complete PASS was not reached),
  Unity/MCP/BatchMode, ZT/Fixture/private or published database reads, real
  resource enumeration, Runtime deployment/release, real Full Rebuild,
  device/performance/release acceptance, Git add/commit/push, persistent
  environment mutation, external process termination, or historical cleanup.

Completed: Attempt 1 implementation and bounded evidence, including the
case-level stop-discipline breach, were preserved; acceptance stopped after the
failed primary group and writer ownership is released.
Next actor: User/Planner.
Next action: decide whether to authorize a new bounded repair/acceptance attempt
for the meta-coverage fixture setting; do not admit Verifier on this PARTIAL
snapshot.

## Planner disposition: Attempt 1 - 2026-10-11

Accept the immutable PARTIAL report and preserve its first error. No Verifier
is admitted because the production-route comparison has zero measured samples
and the nearest regression group did not run. The evidence identifies a
generated handoff configuration mismatch, not a demonstrated production
failure or a batching-performance conclusion.

Concrete proposed Attempt 2, not yet authorized: edit only
`AggregatorBatchWindowContractTests.cs`: align the generated handoff's
`deferLargeYaml` value with the existing meta-coverage contract and replace
eager primary-case array evaluation with a first-failure-return runner.
Keep the same 512 small ordinary
YAML and 64 identity-only workload, zero-vs-2ms comparison, six primary cases
and eleven nearest regression cases; change no production implementation,
route, contract, assertion or bound. Run the same wrapper once with new run id
`task081-attempt2-20261011`, hard limit 600 seconds, preserving Attempt 1.
Stable complete PASS then admits the already declared read-only Verifier.
User/Planner decides this new acceptance allowance before execution.

Coder's final evidence clarification: Attempt 1's primary runner evaluated
all six cases before checking the first failure; the later five cases did run
after the production case failed. Thus the single command was not retried,
but case-level first-failure stopping was violated. This limitation is
preserved and the next proposal includes that fixture-runner correction;
5/6 is not evidence of compliant stop-on-first-case behavior. The eleven-case
adjacent group remained NOT RUN. No correction or rerun has been executed.

## Attempt 2 authorization - 2026-10-11

User explicitly authorized the concrete Attempt 2 proposal above. Repair only
`AggregatorBatchWindowContractTests.cs`: match the existing meta-coverage
handoff with `deferLargeYaml=true` and make primary execution stop immediately
on the first failed case. Preserve all six cases, assertions, workloads,
sample order, batch caps and the eleven-case adjacent group. No production
implementation, route, parser, schema, durability, profile or default change.

Run once:
`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt2-20261011 -HardTimeoutSeconds 600`.
The original first-failure stop and protected-state limits remain. Preserve
Attempt 1 unchanged and append an immutable Attempt 2 Result. Complete PASS
and stable writer release admit the declared independent read-only Verifier
without another user prompt; otherwise return to User/Planner. No Attempt 3,
production adoption, deployment, real-project run or Git publication included.

## Result: Attempt 2 (2026-10-11) - PARTIAL

- Functional verdict: `PARTIAL`.
- Evidence status: `PARTIAL`.
- Actor: `resdb.coder.deep`.
- Attempt 2 changed only the authorized Harness file. The meta-coverage
  production fixture now uses `deferLargeYaml=true`, and the six primary cases
  execute sequentially with an immediate return after the first failed case.
  No production implementation, route, parser, schema, durability, journal,
  execution profile, default, selector, wrapper, project, or lock file changed
  in this Attempt.
- Changed-file SHA-256:
  `AggregatorBatchWindowContractTests.cs=4DDF28DF958433A018A73C5B0C735924B7E810741B2AFB938D683010200805DE`.
  This append-only Result is the only task-card change in addition to that
  Harness file. The Attempt 1 production implementation hashes remain the
  preserved snapshot recorded above.
- The one authorized formal chain was run once and stopped on its first failed
  primary case. Harness Release and Production Release each reported `0`
  warnings and `0` errors, and all five declared outputs in each graph passed
  wrapper validation.
- Primary focused result: `0/1`. The corrected runner did not execute the
  remaining operation-cap, byte-cap/pending-message, completed-queue
  tail/drain, cancellation-during-fill, or writer-failure/rollback cases after
  the first failure. The 11-case candidate-cost nearest regression group was
  also `NOT RUN`.
- The first production comparison case completed its four fresh generated
  samples in the fixed order baseline/variant then variant/baseline. Each sample
  individually converged, published `valid_complete`, and passed the exact
  `64` identity-only plus `512` ordinary production-route assertions before the
  combined comparison failed. The combined assertion reports only that the
  canonical digest, expected `576` asset count, or expected `512` edge count
  was not equivalent across all samples. It did not emit the individual values,
  so this evidence cannot identify which condition drifted. Wrapper cleanup
  removed the owned run root; no sample timings, batch distributions, commit
  counts, wait durations, or candidate databases are retained or reconstructed.
- First failure:
  `aggregator_batch_window_production_routes_are_equivalent` returned
  `Baseline and variant production routes did not produce equivalent canonical candidates and counts.`
  This Attempt makes no batching-performance conclusion and does not claim
  baseline/variant equivalence. No source correction or rerun followed.
- Source snapshot SHA-256 from wrapper evidence:
  `f6c5ca71d8519f03578805262e6cdd40688f187bdbed1f3709eac84725108f42`.
- Exact one-time command, exit `1`:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt2-20261011 -HardTimeoutSeconds 600`.
- Immutable failure evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task081-attempt2-20261011/result.json`,
  SHA-256 `1E9C5CE1FF6A8F858299140F18C10DA88999A218FE6285AB43C9BF47F2324AC3`;
  status `failure`, elapsed `113922 ms`, cleanup outcome `removed`, cleanup
  error `none`, persistent environment `unchanged`.
- Remaining risk: the combined comparison diagnostic is too coarse to
  distinguish canonical-content drift from an incorrect expected asset/edge
  count. Attempt 2 does not authorize diagnostic changes, another run, or an
  Attempt 3. The production implementation remains unaccepted by this task,
  despite both release graphs compiling cleanly.
- `NOT RUN`: remaining five primary cases, 11-case nearest regression,
  read-only Verifier admission, Unity/MCP/BatchMode, ZT/Fixture/private or
  published database reads, real resource enumeration, Runtime
  deployment/release, real Full Rebuild, device/performance/release acceptance,
  Git add/commit/push, persistent environment mutation, external process
  termination, or historical cleanup.

Completed: Attempt 2 repaired only the authorized Harness boundaries, preserved
the first comparison failure and evidence, and released writer ownership.
Next actor: User/Planner.
Next action: decide disposition of the unresolved canonical/count comparison;
do not admit Verifier and do not start Attempt 3 without new explicit
authorization.

## Planner disposition and bounded attribution - 2026-10-11

Accept Attempt 2 as `PARTIAL / PARTIAL`, not as experiment acceptance. Both
build graphs passed and four generated samples individually converged and
published; the combined equivalence assertion failed. The other five primary
cases and eleven adjacent cases remain NOT RUN. Writer release is confirmed;
Verifier is not admitted. No performance or production-adoption conclusion.

Read-only source attribution found a mismatch in the experiment's input model:

- `ProductionRoutesAreEquivalent` creates four separate `ProductionFixture`
  instances. Each owns a different generated source root and writes fresh
  source files, including 64 code-target files with the same GUIDs and bytes.
- `StrongIdentityEvidence.ComputeDigest` includes volume/file identity,
  creation/write/change times and source length. The production identity-only
  route stores that digest as source evidence and its compatibility SHA slot.
- `AggregatorDatabase.ComputeLogicalContentSha256` includes both source SHA
  and source-evidence digest. Comparing complete database digests therefore
  requires equal physical source evidence, not merely equal GUIDs and bytes.
- Independently materializing the four workloads does not satisfy that
  precondition. This is a demonstrated fixture-model defect; the receipt's
  combined error does not independently establish which sample digest/count
  differed or exclude an additional batching/content defect. Sample databases
  were removed by authorized cleanup, so no historical values are inferred.

Proposed next allowance, NOT AUTHORIZED: make all four ABBA samples reuse one
owned, immutable generated source tree while retaining independent fresh
candidate databases. Preserve complete canonical digest equality, exact
576-asset/512-edge and route counts, all batch bounds, the six primary and
eleven adjacent cases, and zero-vs-2ms sample order. Capture bounded per-sample
digests, actual counts and existing aggregate metrics before the combined
assertion and retain them in failure evidence before cleanup. Do not normalize
away identity evidence, replace production readers, weaken assertions or
change production/schema/durability behavior. Review source ownership and
cleanup before choosing the fixture implementation. Then one separately
authorized original bounded validation chain, with first-failure stop; stable
complete PASS admits the already declared read-only Verifier.

This disposition only changes task/roadmap metadata and records source-level
attribution. No implementation repair, new validation, deployment, real-source
read, Unity/MCP operation, Full Rebuild or Git publication was performed.

Completed: Attempt 2 Planner receipt and bounded read-only attribution.
Next actor: User/Planner.
Next action: decide the proposed same-source comparison and failure-evidence
repair allowance; no automatic Attempt 3.

## Attempt 3 authorization - 2026-10-11

User explicitly authorized the preceding same-source comparison and bounded
failure-evidence repair proposal. Preserve Attempts 1/2 and their receipts.
Reuse one owned, immutable generated source tree across all four ABBA samples;
keep a fresh independent candidate per sample. Preserve real sequential
production routes, full canonical digest equality, exact 576 assets/512 edges,
64 identity-only/512 ordinary route counts, all six primary cases, eleven
adjacent cases, 32-operation/4-MiB caps and zero-vs-2ms order/default.

Implementation allowance is limited to the experiment Harness file, necessary
test-only support in `FastRouteIntegrationContractTests.cs`, and necessary
Harness-only diagnostic reporting in `Program.cs`. If existing wrapper
failure-evidence retention is insufficient, its experiment-specific bounded
reporting may be adjusted without changing invocation, timeouts, build graphs,
snapshot identity, cleanup or other selectors. No production implementation,
schema, identity evidence normalization, durability or behavior changes.
Retain bounded per-sample actual digest/counts and existing aggregate metrics
before equivalence assertions/cleanup, including failure; partial samples are
not correctness acceptance or a performance recommendation. Maintain explicit
source ownership and single cleanup responsibility without touching historical
or consumer data.

One original bounded validation chain is authorized with run id
`task081-attempt3-20261011`:
`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt3-20261011 -HardTimeoutSeconds 600`.
Both real Harness/Production locked restore and Release build graphs and their
five outputs remain required. Stop on the first build/test/evidence/cleanup
failure, preserve original error and append immutable Attempt 3 Result; do not
retry or start Attempt 4. Stable complete PASS and writer release automatically
admit one independent read-only `resdb.verifier.deep` review of this frozen task
and direct regression risk, without rerunning validation.

Current dispatch HEAD: `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`;
staging empty. Reconfirm only necessary identity/protected-state observations
before implementation; preserve unrelated dirty files. No Unity/MCP, private
resources, Fixture/ZT operation, Runtime/deployment, Full Rebuild, persistent
environment changes, process termination, Git add/commit/push or historical
cleanup is authorized. Parent waits for completion; no concurrent writer or
review of moving source.

## Result: Attempt 3 (2026-10-11) - PARTIAL

- Functional verdict: `PARTIAL`.
- Evidence status: `PARTIAL`.
- Actor: `resdb.coder.deep`.
- Attempt 3 changed only the authorized experiment Harness and Harness-only
  reporting. `AggregatorBatchWindowContractTests.cs` now routes all four ABBA
  samples to one run-owned shared source directory, materializes that source
  only for the first sample, leaves its ownership outside each fixture, and
  deletes it once in an outer `finally`. It also assigns bounded four-sample
  evidence with an explicit no-performance-conclusion state before combined
  assertions. `Program.cs` now emits any retained sample evidence before the
  primary failure return. No production implementation, fixture helper,
  schema, identity normalization, route, parser, durability, journal, profile,
  default, wrapper, project, or lock file changed in this Attempt.
- Changed-file SHA-256:
  `AggregatorBatchWindowContractTests.cs=A05674040B2BE6C457848D2F86919A3A5CC7E713EF2FA852B71CC359A176ADC1`;
  `Program.cs=543954E5BD5866800827FE54586FABF726D786A9AE0BECDE03C2A8A85DF65638`.
  This append-only Result is the only task-card change in this Attempt.
- The one authorized formal chain was run exactly once and stopped on its
  first failed primary case. Harness Release and Production Release each
  reported `0` warnings and `0` errors, and all five declared outputs in each
  graph passed wrapper validation.
- Primary focused result: `0/1`. Sample result: `0/4`; the first baseline
  fixture failed during handoff construction before source materialization or
  route/session execution, so no logical digest, actual asset/edge count,
  route count, candidate/end-to-end timing, provider/bridge timing,
  queue/drain/collection wait, transaction/commit duration, or operation/byte
  distribution exists for any sample. The remaining five primary cases and
  all 11 candidate-cost nearest regression cases were `NOT RUN` under the
  required first-failure stop.
- First failure:
  `aggregator_batch_window_production_routes_are_equivalent` returned
  `source_root_kind_mismatch`: `Physical source binding does not match its
  declared Unity root kind.` Read-only attribution shows that the existing
  `ProductionFixture` marks a supplied `productionSourceRoot` as non-synthetic;
  an `Assets` binding must then reside under the real project `Assets` root,
  while this Attempt placed the owned shared source under the generated
  `Library/ResDB/.../runs/...` root. This is a Harness fixture-support mismatch
  before the experiment workload, not evidence about candidate equivalence,
  batch-window correctness, or performance. No repair or rerun followed.
- Performance conclusion: `no_performance_conclusion`; no production adoption
  recommendation is made.
- Source snapshot SHA-256 from wrapper evidence:
  `eac0ac7824d6e91e36f53a77a9742ec7768cca3e80d0bb8c6576247e4e45b33b`.
- Exact one-time command, exit `1`:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt3-20261011 -HardTimeoutSeconds 600`.
- Immutable failure evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task081-attempt3-20261011/result.json`,
  SHA-256 `6B4315FD9D66EA859A8298AF3A76BEC4C76774680DFA70B497F41E86ECF02A9E`;
  status `failure`, elapsed `32120 ms`, cleanup outcome `removed`, cleanup
  error `none`, persistent environment `unchanged`.
- Remaining risk: the same-source comparison design and failure-evidence path
  compiled but never reached a sample. Any next attempt would need a separately
  authorized test-only fixture mechanism that preserves synthetic ownership
  for a shared generated root, without weakening the physical-root validation.
  Attempt 3 does not authorize that repair, another run, or Attempt 4.
- `NOT RUN`: four ABBA samples, remaining five primary cases, 11-case nearest
  regression, read-only Verifier admission, Unity/MCP/BatchMode, ZT/Fixture or
  private/published database reads, real resource enumeration, Runtime
  deployment/release, real Full Rebuild, device/performance/release acceptance,
  Git add/commit/push, persistent environment mutation, external process
  termination, or historical cleanup.

Completed: Attempt 3 implementation, first failure, bounded receipt, cleanup,
and evidence were preserved; writer ownership is released.
Next actor: User/Planner.
Next action: decide whether to authorize a new bounded synthetic shared-source
fixture repair and acceptance attempt; do not admit Verifier on this PARTIAL
snapshot.

## Planner disposition: Attempt 3 - 2026-10-11

Accept the reported `PARTIAL / PARTIAL`. Both build graphs and their outputs
passed; the comparison case failed before source materialization, with zero
of four samples run. Other primary/adjacent cases remain NOT RUN. Cleanup was
removed, persistent environment unchanged, writer released. Do not admit
Verifier or infer candidate correctness, speed, or production adoption.

Bounded read-only attribution confirms a local Harness entry mismatch:
the experiment passes its shared generated root through `productionSourceRoot`;
the existing fixture uses that argument's presence for both external cleanup
ownership and `SyntheticFixture=false`. These are distinct concerns for this
experiment: externally managed test data is still synthetic. The production
physical-root rejection is appropriate and must remain intact. This does not
require redesigning the product contract or broadening ResDB responsibility.

Proposed next allowance, NOT AUTHORIZED: add explicit test-only shared
synthetic-source support to the fixture, keeping real production-source mode
unchanged. Bind generated-source provenance independently of per-fixture
cleanup ownership; keep the shared source under the owned run, materialize it
once, preserve it through four fresh candidates, and clean it once. Retain the
Attempt 3 complete digest/count assertions and bounded diagnostic reporting.
Run one original six-primary/eleven-adjacent chain with a new immutable run id,
hard 600 seconds and first-failure stop. A stable complete PASS then admits the
declared read-only Verifier. No automatic Attempt 4 is granted.

Completed: Planner received Attempt 3, confirmed the direct fixture mismatch,
and persisted disposition without further implementation or validation.
Next actor: User/Planner.
Next action: decide the test-only synthetic-source repair and new acceptance
allowance. No Unity, real resources, Runtime, Full Rebuild or Git publication.

## Attempt 4 authorization - 2026-10-11

User explicitly authorized the preceding test-only shared synthetic-source
repair and one new original acceptance chain. Preserve Attempts 1-3 and their
evidence. Add explicit generated shared-source support in the Harness fixture:
synthetic provenance and per-fixture cleanup ownership must be independent.
Keep the source under this run's owned generated tree, materialize once,
reuse unchanged through the four ABBA samples with fresh candidate databases,
and clean once by the outer owner. Preserve the existing real-production-source
fixture behavior and production physical-root validation.

Allowed implementation surfaces: `FastRouteIntegrationContractTests.cs`
test-only fixture support and the necessary call-site adjustment in
`AggregatorBatchWindowContractTests.cs`. Retain Attempt 3 Harness-only
diagnostics in `Program.cs`; only necessary corrections to that same bounded
reporting are allowed. No production source, schema, parser, identity evidence,
durability, default, execution profile, wrapper, project or lock changes.
Preserve full canonical equality, exact 576 assets/512 edges and
64 identity-only/512 ordinary counts, all six primary and eleven adjacent
cases, 32-operation/4-MiB caps and baseline0/variant2ms ABBA order. Do not
normalize identity digests or weaken assertions. Retain actual per-sample
digest/counts and existing fixed-size metrics before combined assertions and
cleanup; a positive speed finding is not required for correctness acceptance.

Run exactly once:
`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt4-20261011 -HardTimeoutSeconds 600`.
Both real Harness/Production locked restore and Release build graphs and each
graph's five outputs remain mandatory. First build/test/evidence/cleanup
failure stops the chain without retry or Attempt 5. Append immutable Attempt 4
Result, evidence hashes/source snapshot and next_handoff, and release writer.
Stable complete PASS automatically admits one independent read-only deep
Verifier for the frozen task/direct regression risk, without test reruns.

Dispatch HEAD remains `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty;
preserve unrelated dirty state. This grant excludes Unity/MCP, ZT/Fixture or
private/published resources, deployment/Runtime, real Full Rebuild, persistent
environment mutation, external process termination, historical cleanup and
Git add/commit/push. Parent waits for terminal completion; no concurrent writer
or moving-source review.

## Result: Attempt 4 (2026-10-11) - PASS

- Functional verdict: `PASS`.
- Evidence status: `COMPLETE`.
- Actor: `resdb.coder.deep`.
- Attempt 4 changed only the authorized test-only fixture support and experiment
  call site. `ProductionFixture` now separates cleanup ownership from source
  provenance through an optional `externalSourceIsSynthetic` flag. Explicit
  external synthetic roots require an explicit path and pass the existing
  owned-path check; default external roots remain non-synthetic and retain the
  existing real-production `Assets`/`Packages` physical-root validation. The
  batch-window Harness explicitly marks its shared generated root synthetic;
  the first sample materializes it, all four samples reuse it unchanged with
  fresh candidates, and the outer owner cleans it once. No production source,
  schema, parser, identity evidence, durability, journal, default, execution
  profile, wrapper, project, lock, or Program reporting changed in this Attempt.
- Changed-file SHA-256:
  `FastRouteIntegrationContractTests.cs=12F126D5365FD73B4447146F2E67706A9BFF260A770B3238A135B48209157FD1`;
  `AggregatorBatchWindowContractTests.cs=FD2DD13774A15C948E9CB87E31DD93E420B63821D02F876E0AD85EC997881E7E`.
  This append-only Result is the only task-card change in this Attempt.
- The one authorized formal chain ran exactly once and completed successfully.
  Harness Release and Production Release each reported `0` warnings and `0`
  errors, and all five declared outputs in each graph passed wrapper validation.
- Primary focused result: `6/6`. The production-route equivalence, operation
  cap, byte cap/pending-message, completed-queue drain, cancellation during
  fill, and initiating writer failure/rollback cases all passed. Candidate-cost
  nearest regression result: `11/11`.
- All four ABBA samples had canonical logical SHA-256
  `61db3046bc673034d1edf7e8817fb88e134d63ed5c706ebe715b08d25846df81`,
  exactly `576` assets, `512` edges, `64` identity-only routes and `512`
  ordinary routes. Every sample had `2624` operation sum, `239616` declared-byte
  sum, operation maximum at most `4`, and declared-byte maximum `468`; the
  selected `32`-operation/`4 MiB` bounds were preserved.
- `pair1-baseline`, fill `0 ms`: candidate `19358430 us`; end-to-end
  `19795815 us`; provider `8593354 us`; nested bridge `25292 us`; queue wait
  `0/0 us`; drain wait `1/63242 us`; collection wait `0/0 us`; writer
  `6277637 us`; transactions `1749/168866 us`; commits `1749/4978710 us`;
  committed batches `1744`; ops min/max `1/2`, buckets
  `1:864,2-4:880,5-8:0,9-16:0,17-32:0,33-64:0`; bytes min/max `0/468`, buckets
  `0:1232,1-4096:512,4097-65536:0,65537-1048576:0,1048577-4194304:0`.
- `pair1-variant`, fill `2 ms`: candidate `18897238 us`; end-to-end
  `19274123 us`; provider `8493290 us`; nested bridge `9591 us`; queue wait
  `0/0 us`; drain wait `1/63644 us`; collection wait `1723/7914263 us`;
  writer `4493594 us`; transactions `1116/130051 us`; commits
  `1116/3444557 us`; committed batches `1111`; ops min/max `1/4`, buckets
  `1:80,2-4:1031,5-8:0,9-16:0,17-32:0,33-64:0`; bytes min/max `0/468`, buckets
  `0:599,1-4096:512,4097-65536:0,65537-1048576:0,1048577-4194304:0`.
- `pair2-variant`, fill `2 ms`: candidate `18330039 us`; end-to-end
  `18640948 us`; provider `8555527 us`; nested bridge `9318 us`; queue wait
  `0/0 us`; drain wait `1/55791 us`; collection wait `1676/7274478 us`;
  writer `4541419 us`; transactions `1114/128096 us`; commits
  `1114/3533372 us`; committed batches `1109`; ops min/max `1/4`, buckets
  `1:81,2-4:1028,5-8:0,9-16:0,17-32:0,33-64:0`; bytes min/max `0/468`, buckets
  `0:597,1-4096:512,4097-65536:0,65537-1048576:0,1048577-4194304:0`.
- `pair2-baseline`, fill `0 ms`: candidate `18325804 us`; end-to-end
  `18635958 us`; provider `8586107 us`; nested bridge `9876 us`; queue wait
  `0/0 us`; drain wait `1/52294 us`; collection wait `0/0 us`; writer
  `6190211 us`; transactions `1755/232923 us`; commits `1755/4903425 us`;
  committed batches `1750`; ops min/max `1/3`, buckets
  `1:877,2-4:873,5-8:0,9-16:0,17-32:0,33-64:0`; bytes min/max `0/468`, buckets
  `0:1238,1-4096:512,4097-65536:0,65537-1048576:0,1048577-4194304:0`.
- Across the fixed ABBA order, baseline candidate time totaled `37684234 us`
  and `3504` commits; variant candidate time totaled `37227277 us` and `2230`
  commits. The generated comparison therefore reports
  `viable_next_production_change=true_for_separate_review`: the variant reduced
  aggregate commits and candidate time while preserving correctness. Cold/warm
  order bias remains, no adaptive rerun was used, and this is not evidence of
  real-project speed, the `<=600s` target, or production adoption.
- Source snapshot SHA-256 from wrapper evidence:
  `b7488c36dc5b03d4c698970b0f13b79b781a231377381184489f79cc0973b8ad`.
- Exact one-time command, exit `0`:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-batch-window -RunId task081-attempt4-20261011 -HardTimeoutSeconds 600`.
- Immutable success evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task081-attempt4-20261011/result.json`,
  SHA-256 `612143284FB833C4638943920E296F888405CD0369F348390E52754DD537097F`;
  status `success`, elapsed `115074 ms`, original error `none`, cleanup outcome
  `removed`, cleanup error `none`, persistent environment `unchanged`.
- `NOT RUN`: Unity/MCP/BatchMode, ZT/Fixture or private/published database
  reads, real resource enumeration, Runtime deployment/release, real Full
  Rebuild, device/performance/release acceptance, Git add/commit/push,
  persistent environment mutation, external process termination, historical
  cleanup, or any Attempt 5. The independent read-only Verifier was not started
  by this Coder.

Completed: Attempt 4 implementation, one-shot validation, bounded evidence and
cleanup passed; writer ownership is released on this stable snapshot.
Next actor: parent, then the already authorized independent
`resdb.verifier.deep` read-only review.
Next action: verify the frozen Attempt 4 snapshot and direct regression risk
without rerunning validation or editing source.

## Planner frozen handoff: Attempt 4 - 2026-10-11

Coder is terminal and has released writer ownership. Parent confirmed the
success receipt hash, source snapshot identity, HEAD and empty staging against
the Result. Admit the already authorized independent read-only Verifier.
Frozen HEAD `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; source snapshot
`b7488c36dc5b03d4c698970b0f13b79b781a231377381184489f79cc0973b8ad`;
receipt SHA-256
`612143284FB833C4638943920E296F888405CD0369F348390E52754DD537097F`.
Review frozen TASK-081 requirements and direct regression risk only. No
restore/build/selector rerun, source/card/evidence edits, private reads, Unity,
Runtime, Full Rebuild, Git publication, external messages or Coder dispatch.
Return one consolidated report to parent; parent persists it. A synthetic
correctness PASS or small timing reduction does not authorize production
adoption or establish the real-project 600-second target.

## Independent Verifier: Attempt 4 - 2026-10-11

- Actor: `resdb.verifier.deep`, independent read-only subagent.
- Verdict: `PASS`; functional `PASS`; evidence `COMPLETE`.
- Findings: no BLOCKER or actionable FOLLOW-UP within frozen TASK-081 scope.
- Independently confirmed HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, empty staging, recomputed
  wrapper-defined source snapshot
  `b7488c36dc5b03d4c698970b0f13b79b781a231377381184489f79cc0973b8ad`,
  and receipt SHA-256
  `612143284FB833C4638943920E296F888405CD0369F348390E52754DD537097F`.
- Confirmed reuse of the real sequential production session/routes; default
  fill remains zero and only the Harness applies the scoped 2-ms override.
  Collection precedes the write transaction, uses one monotonic deadline per
  batch, preserves over-limit pending work, observes cancellation before
  transaction work, and terminates on completion/cancellation. Committed batch
  metrics are recorded after commit and bounds remain intact.
- Confirmed shared synthetic-source provenance is independent from per-fixture
  cleanup ownership; generated source is unchanged across ABBA and cleaned once
  by its outer owner. Default external production roots retain physical-root
  validation. Harness selector/tests stay excluded from the Production graph.
- Confirmed six primary cases cover equivalence, operation cap, byte/pending,
  completed tail, cancellation and rollback; dispatch requires 6/6 and then
  unchanged nearest 11/11. Adjacent terminal fixtures retain exact outcome,
  reason and partial counters; failed/cancelled production terminals do not
  publish. No assertion weakening found.
- Confirmed four receipt samples share one canonical digest, 576 assets,
  512 edges and 64/512 routes; each has 2624 operations and 239616 declared
  bytes, maximum 4 operations/468 bytes. DB-wide commits and committed writer
  batch distributions are separate, as are wait/writer/transaction/commit and
  candidate/end-to-end intervals. Provider time is inclusive; bridge is nested.
- Aggregate interpretation: commits 3504 -> 2230 (36.358% reduction), candidate
  total 37684234 -> 37227277 us (1.213% reduction). Pair 2 is effectively
  neutral/slightly slower. This supports only separate production review.
  The 2-ms monotonic collection deadline is not an exact OS wake-up guarantee;
  observed inclusive waits may overshoot and need consideration in that review.
- NOT RUN: restore/build/selector, Unity/MCP, Runtime, Fixture/ZT/private or
  published databases, real resources, Full Rebuild, deployment, process
  termination, cleanup, environment writes, staging, commit or push. Review
  used source/static inspection and existing immutable evidence only.
- Remaining limitations: real-project performance, device/release acceptance
  and the <=600-second Full Rebuild target remain unproven.

Completed: frozen implementation, evidence, primary/adjacent coverage and
direct regression risk reviewed independently with no blocking finding.
Next actor: User/Planner.
Next action: accept the bounded synthetic experiment; decide any production
design evaluation separately, without treating this as adoption or real speed
acceptance. Verifier did not edit source, task card or evidence.

## Final Planner disposition - 2026-10-11

Accept independent `PASS / COMPLETE`; TASK-081 is DONE for the offline generated
experiment only. Attempts 1-3 and all receipts remain immutable. Both roles are
terminal, writer none. Parent persisted the returned review without repeating
tests or code review. Production default remains zero; no production adoption,
Runtime deployment, real Full Rebuild or Git publication was performed.

Design decision: a bounded fill window measurably reduced commit count, but
the observed end-to-end candidate benefit is weak and inconsistent by pair.
Do not promote the 2-ms setting solely on this result or claim progress against
the real-project 600-second target. The next alignment should examine how to
retain fewer commits while limiting collection-wait cost, using the existing
metrics and production entry; new implementation, validation or deployment
requires its own agreed scope. No new attempt or task is dispatched here.

Completed: TASK-081 generated experiment and independent frozen review.
Next actor: User/Planner.
Next action: align the next coherent production-performance design slice;
commit/push, adoption and any real-project run remain outside this grant.
