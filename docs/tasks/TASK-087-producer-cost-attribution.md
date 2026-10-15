# TASK-087: Producer cost attribution closure

## Status

DONE

- Parent task: `TASK-086-producer-metrics-closure`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `closed_verifier_pass_no_findings`
- Date: `2026-10-12`
- Authorization: User explicitly authorized execution on 2026-10-12;
  bounded Coder and subsequent declared read-only Verifier stages are active.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: attribution spans nested Provider/bridge and concurrent
  writer/queue measurements, evidence retention and performance interpretation.
  One task grant covers serial Coder and subsequent read-only Verifier;
  Planner waits through terminal completion.

## Objective

Produce durable, inspectable cost evidence before selecting another optimization.
TASK-086 passed generated correctness, but grouped candidate time regressed
5.83% while lifecycle commit/autocommit counts decreased 81.23%. Mean baseline
candidate time was 18.2707935 seconds versus grouped 19.3362165 seconds, an
increase of 1.065423 seconds. Queue wait counts were baseline 0/0 versus grouped
46/21; counts alone do not explain duration or causality.

The existing sample record captures Provider, bridge, writer, transaction,
commit and wait durations. The TASK-086 entry prints only a subset and summary;
its bounded receipt tail does not retain the complete four-sample breakdown.
Close this retention gap, complete one bounded generated ABBA experiment,
rank the observed costs/deltas, and recommend the next coherent direction.
This task measures and explains; it does not optimize production behavior.

## Scope

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/AggregatorProducerBatchContractTests.cs`:
  retain existing completed sample records through a Harness-only report path.
- The same directory's `Program.cs`: integrate report generation with the
  existing `focused-producer-metrics-closure` selector. Reuse the existing
  entry and comparison; do not add a parallel batching implementation or a
  new selector merely for a task number.
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`:
  retain/validate task-owned structured evidence before owned-run cleanup,
  using existing validation ownership and evidence helpers. Minimal directly
  required Harness/report helper changes are allowed; no generic reporting
  framework or broad historical-selector migration.
- This task's Result and Planner roadmap disposition. Preserve all prior
  task cards, receipts, existing protected/dirty state and production behavior.

## Durable evidence and metric interpretation

- Retain one bounded structured artifact beside the fresh run's immutable
  `result.json`, with four sample records in baseline/grouped/grouped/baseline
  order. Bind schema, run id, repository/source snapshot, sample label and mode.
  Record artifact path and SHA-256 in the receipt or an attributable run-bound
  evidence record and Coder Result. Reuse existing owned evidence-root handling;
  never accept arbitrary external output roots or overwrite earlier artifacts.
- Write each available completed sample outside its timed candidate interval
  before sample/run cleanup. Failure evidence may retain an ordered prefix of
  completed samples, explicitly marked partial. It must not invent missing
  metrics, completed samples or a successful full comparison.
- Retain all currently collected fields from `AggregatorProducerBatchSample`,
  including canonical digest/counts, candidate/end-to-end, Provider/bridge,
  queue/drain wait counts and durations, writer/transaction/commit durations
  and counts, batch distribution summaries, producer ownership peaks, and
  existing resource/CPU/GC observations. No new production timers or counters,
  per-file/per-message logs or full source/content retention are required.
- Keep TASK-086 metric meanings: lifecycle `CommitCount` records explicit
  commits/autocommit commands; writer committed batch count and producer
  published counts remain separate. Recorded commands are not independently
  proven physical disk commits.
- Label inclusive/nested intervals and concurrent intervals. Do not add
  Provider, bridge, writer, transaction, commit and waits into a fabricated
  wall-time total. Provider inclusive time is not pure parser CPU time; queue
  wait counts are not durations. Derive an exclusive interval only where
  nesting and measurement ownership prove that subtraction is valid.
- Use the durable four samples to report pair and aggregate deltas and rank
  measured intervals within their ownership groups. Explain which differences
  are observed, which mechanisms are source-supported hypotheses, and which
  causal attribution remains unavailable. Process-wide resource/GC counters
  do not establish retained batch-object memory or resource ownership.
- Report output is small and bounded by four samples and fixed summaries;
  serialization/file publication occurs outside timed sample intervals. Do not
  claim zero observer effect or launch an extra overhead experiment.

## Constraints and non-goals

- Preserve original 512 ordinary YAML + 64 identity-only shared immutable
  generated input, canonical/count equality, ABBA order, fresh candidate per
  sample, bounds, queue/backpressure, barriers, cancellation/failure reasons,
  rollback, schema, journal, FULL durability and existing production defaults.
- No production Aggregator, queue, writer, parser/route, concurrency, buffering
  policy, batch size, durability or default/adoption change. A proven semantic
  contradiction returns to Planner rather than an automatic implementation fix.
- Preserve TASK-081 through TASK-086 attempts/receipts and negative performance
  dispositions. Do not amend TASK-086 PASS into a new audit/repair cycle.
- Only fresh owned generated validation data; cleanup only this attempt's
  owned work, retaining bounded evidence. No direct SDK bypass, success rerun,
  parameter sweep or adaptive repeats to obtain a favorable result.
- No Unity/MCP/BatchMode, FixtureProject/ZT/private/published resources, Runtime
  publication/deployment/activation, Dataset capture, real Full Rebuild, full
  regression, external-process termination, persistent User/Machine environment
  or PATH writes, Git add/commit/push, or AIServer Memory/Wiki queries.

## Acceptance Criteria

- [ ] Structured four-sample evidence survives owned-run cleanup and binds the
      exact run/source identity; existing receipt, historical evidence and
      initiating error semantics are preserved.
- [ ] All existing captured sample fields are retained, including cost durations
      omitted by TASK-086's summary output. Missing/unavailable observations are
      honest; partial runs cannot become complete reports.
- [ ] Both locked Harness and Production Release graphs build with zero warnings
      or errors and existing output checks pass; report/test code stays Harness-only.
- [ ] Existing closure executes behavior 7/7, unchanged Candidate Cost adjacent
      11/11, then original ABBA 4/4 with canonical/count equality (primary 8/8).
      Report/evidence checks are part of this chain, not a second experiment.
- [ ] Result ranks measured costs and paired differences with explicit nesting,
      concurrency and uncertainty; recommends one next direction or identifies
      the specific missing observation preventing a decision.
- [ ] Negative/noisy performance is accepted as a complete experiment when the
      correctness/evidence gates pass. No improvement threshold or activation
      permission is implied. Cleanup and persistent environment checks pass.

## Gate Classification

- Functional hard gates: existing correctness/selector contract, attributable
  evidence persistence, truthful metric interpretation, safe owned cleanup and
  build boundaries.
- External scope: generated validation only; no Unity or real-project gate.
- Evidence warnings: two fixed ABBA pairs, nested/concurrent intervals and
  process-wide resources limit causal precision and generalization.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL`.
- Adoption remains `DO NOT ADOPT` unless a separate future decision changes it;
  this task does not accept the real Full Rebuild `<=600s` goal.

## Verification

After explicit execution authorization, use the existing entry:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-producer-metrics-closure -RunId task087-initial-20261012 -HardTimeoutSeconds 600`

One initial chain and at most one corrective chain are proposed, each hard
600 seconds, cumulative at most 1200 seconds. Corrective run id:
`task087-corrective-20261012`. Corrective is allowed only for in-scope compile,
report/wiring/fixture defects. Each chain stops at first actual failure,
timeout, drift, ownership/evidence/cleanup/environment failure. Preserve its
immutable receipt. A production semantic failure or unresolved meaning returns
to Planner; no third chain, blind retry or rerun of a complete successful chain.

An insufficient causal explanation is an evidence limit, not permission for an
extra run or speculative production patch. Stable complete Coder PASS, durable
artifact and released writer admit independent read-only Verifier under the
same task grant. Verifier checks frozen acceptance and direct regression once,
does not rerun tests or edit files, and returns findings to User/Planner.

## Result

Not executed. Coder appends run/snapshot/changed-file hashes, exact command and
exit, build and fixture counts, artifact path/hash and retention checks,
per-sample cost table and paired deltas, measured versus inferred conclusions,
cleanup/environment, original errors, NOT RUN and remaining limits. Include
`next_handoff` with owner/action/gate/dispatch status. Planner persists the
read-only Verifier report and final disposition without duplicating review.

## Next

- Actor: `resdb.coder.deep`.
- Action: implement durable existing cost evidence and run the authorized
  bounded closure. Stable complete PASS admits the read-only Verifier.

## Execution authorization - 2026-10-12

User authorized TASK-087, including serial Coder and independent read-only
Verifier. One initial plus at most one eligible in-scope compile/report/wiring/
fixture corrective chain, each hard 600 seconds and cumulative 1200 seconds.
Run ids: `task087-initial-20261012`, `task087-corrective-20261012`. First actual
failure ends its chain; no third chain, blind retry, direct SDK bypass or
successful-chain rerun. Semantic conflicts return to Planner.

Dispatch HEAD: `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty.
Preserve existing dirty/protected state and historical evidence. Coder is sole
writer; stable complete PASS with durable artifact and released writer admits
Verifier under this grant. Parent waits through completion without duplicate
review. No production optimization/default activation, Unity/real resources,
Runtime/Full Rebuild or Git publication is authorized.

## Result: Coder producer-cost attribution (2026-10-12) - PASS

- Functional verdict: `PASS`. Evidence status: `COMPLETE` for the declared
  generated closure. Actor/profile: `resdb.coder.deep` (`gpt-5.6-sol`, `max`),
  sole writer. Dispatch and release HEAD remained
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging remained empty. Existing
  dirty/protected state, historical evidence and TASK-086's completed negative
  performance disposition were preserved.
- Implemented a Harness-only bounded JSON report on the existing
  `focused-producer-metrics-closure` path. Each completed sample atomically
  replaces an ordered `partial` prefix outside its candidate interval; only the
  four-sample correctness-complete comparison becomes `complete`. The wrapper
  validates schema, repository/run/source identity, ABBA labels/modes, field
  presence, count/status and the complete aggregate before atomically retaining
  it beside `result.json`. Owned run cleanup removed both attempt workspaces
  while the corrective artifact and receipts survived. No production timer,
  counter, Aggregator/parser/route/writer/queue behavior, batching setting,
  durability, default or activation changed.
- Changed Harness/closure files at writer release, SHA-256:
  `AggregatorProducerBatchContractTests.cs=f7a4f792ebcbb5a010283c06d34b0709e92e204570514808d802335472911c60`;
  `Program.cs=883c18881bf32f78d0568b90506758a5417320e877ac9fe41391fab4558e6147`;
  `Run-Contract-Tests.ps1=859b3c6e167e413777e4f74f0fa64faa687cfea8d5ddf8993838ccb4c2afe10c`.
  This task card's SHA-256 immediately before this append was
  `3bf9a4c0d3046e78d4bdb6c4a67bcd841a6ba369f069858f7fbe4969466c6eac`;
  its final self-hash is necessarily reported outside this embedded Result.
  PowerShell parse and task-scoped `git diff --check` passed.
- Initial exact command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-producer-metrics-closure -RunId task087-initial-20261012 -HardTimeoutSeconds 600`.
  It stopped at the first Harness compile failure, exit `1`, elapsed `19,846
  ms`, source snapshot
  `130d18cf912bcae91d2bfca03f700b74600959bda5a75e17319d0eb03d6e1ed5`.
  Original error: `CS7036`, the pre-existing `RunFocused` call omitted the new
  nullable report-binding argument. No selector/sample ran. Immutable receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task087-initial-20261012/result.json`,
  SHA-256
  `ab28f7622e8fdf72cfbb8dd4167fe260b26cbb494d05a6c214797ca040830920`;
  status `failure`, cleanup `removed`, persistent environment `unchanged`.
- The authorized in-scope compile/wiring correction supplied that null argument.
  Corrective exact command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-producer-metrics-closure -RunId task087-corrective-20261012 -HardTimeoutSeconds 600`.
  Exit `0`; receipt status `success`; elapsed `108,556 ms`; source snapshot
  `4e02312acecbf41968fa69d37e466c5e394dfcba0b92fbbb6b8afe0fa549d56d`.
  Cumulative wrapper elapsed was `128,402 ms`, within the two-chain `1200s`
  budget. Both locked Release graphs built with `0` warnings and `0` errors;
  Harness outputs `5/5` and Production outputs `5/5` passed.
- Ordered closure counts passed: behavior `7/7`; unchanged Candidate Cost
  adjacent `11/11`; comparison `1/1`; primary `8/8`; ABBA samples `4/4`.
  The tail/barrier metric contract remained assets `3`, catalog completions `1`,
  lifecycle commits `5`, committed writer batches `1`, producer published
  batches `2`, and published logical messages `4`. Every ABBA sample retained
  canonical digest
  `74940a43a0b8d4555e0166bf21c1741fd35a82e514e2f21d384581dbdc9f3f19`,
  assets `576`, edges `512`, identity routes `64`, ordinary routes `512`, bounds,
  zero fill-window/collection waits and completed correctness/publication.
- Durable structured artifact:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task087-corrective-20261012/producer-cost-attribution.json`,
  `9,743` bytes, SHA-256
  `92112daa590d10fb8f3210f4a6aef7347c3d6b8b9c4a78912833be06f95d50e2`.
  It binds schema `unity-resdb-producer-cost-attribution-v1`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  corrective run id and the exact corrective source snapshot. The matching
  `result.json` SHA-256 is
  `9d19d8b5d2edb80212a25ff246f51295571892ee59f487b86f923c4ef8bb21ca`;
  its retained tail records the artifact hash/status/count. Corrective owned
  workspace cleanup was `removed`, cleanup error `none`, persistent User/Machine
  environment `unchanged`, and last durable phase `completed`.
- Four retained samples, durations in microseconds:

  | sample | candidate / end-to-end | Provider incl. / nested bridge | writer / transaction / commit | queue / drain waits (count, duration) | commits / writer batches / producer batches | CPU / allocated bytes | WS peak / private peak |
  | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
  | pair1-baseline | 17,170,708 / 17,465,189 | 8,024,936 / 13,802 | 6,397,874 / 272,593 / 5,002,863 | 0,0 / 1,63,832 | 1,787 / 1,782 / 0 | 22,031,250 / 646,957,728 | 82,878,464 / 30,715,904 |
  | pair1-grouped | 16,759,662 / 17,091,608 | 7,398,354 / 9,416 | 1,723,591 / 47,382 / 1,240,164 | 0,0 / 1,57,065 | 333 / 328 / 329 | 17,890,625 / 643,699,384 | 98,611,200 / 40,214,528 |
  | pair2-grouped | 16,452,532 / 16,759,930 | 7,265,559 / 9,112 | 1,740,482 / 41,784 / 1,262,112 | 0,0 / 1,50,718 | 333 / 328 / 329 | 17,500,000 / 643,711,400 | 98,611,200 / 42,897,408 |
  | pair2-baseline | 17,308,905 / 17,609,181 | 7,777,934 / 10,846 | 6,092,022 / 160,566 / 4,869,434 | 0,0 / 1,49,220 | 1,744 / 1,739 / 0 | 19,062,500 / 646,874,184 | 102,342,656 / 44,027,904 |
- Paired grouped-minus-baseline candidate deltas were `-411,046 us` (`2.3939%`
  improvement) and `-856,373 us` (`4.9476%` improvement); end-to-end deltas were
  `-373,581 us` and `-849,251 us`. Aggregate means were baseline
  `17,239,806.5 us` versus grouped `16,606,097 us` for candidate
  (`-633,709.5 us`, `3.6758504221030557%`) and baseline `17,537,185 us` versus
  grouped `16,925,769 us` end-to-end (`-611,416 us`). Lifecycle commit count
  decreased from baseline mean `1,765.5` to grouped `333` (`81.13848768054376%`).
- Measured costs are ranked only within ownership/nesting groups. Candidate and
  end-to-end are enclosing wall intervals. Provider inclusive mean was
  `7,901,435 us` baseline versus `7,331,956.5 us` grouped (`-569,478.5 us`),
  with proven nested bridge mean `12,324 us` versus `9,264 us`; subtraction
  gives Provider-outside-bridge means `7,889,111 us` versus `7,322,692.5 us`,
  but that interval still includes non-parser Provider work and is not parser
  CPU. In the writer ownership group, writer mean was `6,244,948 us` versus
  `1,732,036.5 us`; nested/owned commit mean was `4,936,148.5 us` versus
  `1,251,138 us`, and transaction mean `216,579.5 us` versus `44,583 us`.
  These nested and concurrently accumulated values are not summed with each
  other or with Provider/candidate time. Queue wait count/duration was zero in
  all samples; drain wait means were `56,526 us` versus `53,891.5 us` and do not
  explain the candidate delta.
- Observed: grouped samples reduced writer, commit, transaction, Provider and
  candidate intervals in both fixed pairs, and reduced mean process CPU by
  `2,851,562.5 us`; managed allocation mean decreased by `3,210,564` bytes.
  Inferred but not proven: fewer explicit commit/autocommit commands plausibly
  reduced writer-owned work. The writer runs concurrently with route production,
  so its `4,512,911.5 us` mean decrease is not a candidate critical-path saving;
  the close candidate and Provider deltas also do not prove that Provider caused
  the improvement. Process-wide CPU, GC (130/131 collections) and memory peaks
  neither establish retained batch-object ownership nor a memory benefit.
- Decision remains `DO NOT ADOPT`. The artifact honestly retains the existing
  comparison heuristic's positive `adopt_producer_batching_for_separate_activation_review`
  string because both TASK-087 pairs improved, but that observation does not
  override this task's frozen adoption gate, TASK-086's two-pair `5.83%`
  regression, generated-only input, or the absent real Full Rebuild gate. The
  next coherent direction is measurement, not optimization: establish the
  critical-path overlap/blocking relationship between sequential Provider route
  production and concurrent writer/queue work. Without attributable overlap or
  blocking duration, another parser, writer or batching optimization cannot be
  selected causally from these inclusive counters.
- `NOT RUN`: third/bypass/success rerun; independent read-only Verifier; Unity,
  Unity MCP, BatchMode, FixtureProject, ZT or other real/private/published
  resources; Runtime/Dataset deployment or capture; real Full Rebuild;
  device/performance/release acceptance; external process termination; Git
  add/commit/push; AIServer Memory/Wiki. No persistent environment/PATH write or
  unrelated cleanup/revert was performed.

`next_handoff`: owner `resdb.verifier.deep`; action perform the independently
read-only TASK-087 frozen-acceptance review against the stable source/artifact/
receipts, without rerunning tests or editing; gate `stable complete Coder PASS,
durable four-sample artifact, writer released`; dispatch status
`verifier_admitted_by_existing_authorization`.

Completed: bounded producer-cost attribution, durable four-sample evidence and
truthful non-adoption interpretation completed; writer released.
Next actor: Verifier.
Next action: independently inspect the stable TASK-087 snapshot and return one
read-only report to User/Planner.

## Independent Verifier: frozen-scope review - 2026-10-12

- Profile: `resdb.verifier.deep` (`gpt-5.6-sol`, `max`), independent read-only
  review. Verdict: `PASS`; evidence status: `COMPLETE` for the frozen generated
  closure. Findings: `NONE`; no blocker or P1/P2 finding. Verifier modified no
  source, task, evidence or roadmap and did not rerun tests/builds.
- Frozen binding: branch `codex/resdb-development`; HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty; recomputed source
  digest `4e02312acecbf41968fa69d37e466c5e394dfcba0b92fbbb6b8afe0fa549d56d`;
  task hash `fbb8b00cd97f3942b3219919505189534f08123650d9fe21a707a1c56fc7df59`.
  The three changed-file hashes match the Coder Result.
- Initial receipt remains immutable: hash `ab28f7622e8fdf72cfbb8dd4167fe260b26cbb494d05a6c214797ca040830920`,
  failure, `19846 ms`, source `130d18cf...`, cleanup removed. Corrective receipt
  remains immutable: hash `9d19d8b5d2edb80212a25ff246f51295571892ee59f487b86f923c4ef8bb21ca`,
  success, `108556 ms`, source `4e023...`, cleanup removed. Cumulative
  `128402 ms` stayed within the two-chain grant; the initial `CS7036` remains
  visible and was not overwritten.
- Durable artifact exists after cleanup at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task087-corrective-20261012/producer-cost-attribution.json`:
  9743 bytes, SHA-256
  `92112daa590d10fb8f3210f4a6aef7347c3d6b8b9c4a78912833be06f95d50e2`, schema
  `unity-resdb-producer-cost-attribution-v1`, identity-bound, ordered
  baseline/grouped/grouped/baseline, complete `4/4`.
- Harness-only report is correctly guarded and excluded from Production. The
  existing selector remains ordered behavior `7/7`, adjacent `11/11`, then
  comparison/ABBA `4/4`, primary `8/8`. Partial prefixes are written outside
  candidate timing; complete requires all four samples, identity/count/order,
  correctness, bounds and nesting checks. Ownership/reparse/size/identity and
  atomic publication checks are present; cleanup/publication errors preserve
  the initiating error.
- Timing interpretation is truthful: candidate mean baseline
  `17239806.5 us`, grouped `16606097 us`, delta `-633709.5 us` (`3.67585%`);
  pair deltas `-411046 us` and `-856373 us`; end-to-end deltas `-373581 us` and
  `-849251 us`; Provider inclusive delta `-569478.5 us`; writer inclusive delta
  `-4512911.5 us`; commit inclusive delta `-3685010.5 us`. Backpressure waits
  were zero in every sample; drain waits remain separate. Nested/concurrent
  intervals are not summed. Provider-outside-bridge is explicitly not parser
  CPU. Process-wide CPU/GC/memory observations do not prove retained batch
  ownership. The artifact's positive heuristic text does not override this
  task's `DO NOT ADOPT` disposition.
- `NOT RUN`: Unity/MCP/BatchMode, FixtureProject/ZT/private/published resources,
  Runtime/Dataset, real Full Rebuild or `<=600s` acceptance, device/performance/
  release acceptance, full regression, third chain, Git publication or
  AIServer Memory/Wiki. Evidence remains limited to two fixed generated ABBA
  pairs and does not establish critical-path overlap/blocking causality.
- `next_handoff`: owner `User/Planner`; action `persist this report and close
  the generated cost attribution gate`; gate `Verifier complete with no finding`;
  dispatch status `verifier_complete_pass_no_findings`.

## Planner disposition - 2026-10-12

Accepted the independent Verifier `PASS` and closed TASK-087 as `DONE`.
The durable four-sample cost attribution is complete and supports a measured
generated candidate improvement of `3.67585%`, but this conflicts with TASK-086's
negative two-pair result and does not establish stable production benefit. The
producer-batching adoption disposition remains `DO NOT ADOPT`; no production
default or behavior changes are authorized.

The next decision requires a separate task for critical-path overlap/blocking
measurement if we want causal attribution. No additional run, Unity operation,
real Full Rebuild, Runtime activation, commit or push was performed here.
Next actor: `User/Planner`.
Next action: align whether to defer producer batching and investigate overlap,
or move to another Full Rebuild cost component.
