# TASK-086: Producer metrics and behavior closure

## Status

DONE

- Parent task: `TASK-084-producer-batch-closure`
- Predecessor: `TASK-085-tail-barrier-attribution` (DONE; metric semantic
  mismatch identified, no production ordering defect shown).
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `closed_generated_gate_pass_with_follow_up`
- Date: `2026-10-12`
- Authorization: User explicitly authorized execution on 2026-10-12. The
  bounded Coder stage and subsequent declared read-only Verifier are active.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: metric contract, transaction accounting, ordered barriers,
  cancellation/rollback and generated behavior/performance evidence span the
  Aggregator Harness and production integration boundary.

## Objective

Close the TASK-084 producer-batch behavior gate with correct metric semantics.
Document and enforce the distinction between total candidate-lifecycle SQLite
commits and writer transaction commits attributable to producer batches. Use
the writer-batch metric for tail/barrier ordering assertions; retain total
`CommitCount` for end-to-end candidate cost and lifecycle reporting.

After this contract correction, run the complete generated behavior closure:
seven behavioral cases, eleven unchanged Candidate Cost adjacent cases, then
the original four-sample ABBA comparison only if the preceding cases pass.
This task does not make a producer mode default or accept the real Full Rebuild
target.

## Frozen metric semantics

- `CommitCount` is total SQLite commit/autocommit count during the candidate
  lifecycle, including writer batches and terminal lifecycle operations such as
  target-state resolution, candidate-state finalization, staging metadata
  validation and optimization commands.
- `BatchMetrics.CommittedBatchCount` is the number of committed writer
  transaction batches. `ProducerBatchMetrics.PublishedBatchCount` and
  `PublishedLogicalMessageCount` describe producer queue publication, including
  singleton barriers. These fields have separate meanings and must not be
  substituted for one another.
- Tail/barrier behavior requires asset count, catalog completion count,
  `CommittedBatchCount == 1`, producer published batch count `== 2` and
  published logical message count `== 4` for the fixed three-identity input.
  It does not require total `CommitCount == 1`.
- Any change to these meanings or to production metric collection returns to
  User/Planner; test-only expectation and report corrections may proceed under
  this frozen contract.

## Scope

- Contract/documentation for the above metric meanings and the task-scoped
  `AggregatorProducerBatchContractTests.cs` assertions/diagnostic report.
- Harness-only selector/reporting and wrapper wiring needed to run the complete
  closure with behavior-first ordering. Preserve TASK-084 and TASK-085 entries
  and receipts; do not rewrite historical attempts.
- Direct production Aggregator changes are out of scope unless a test proves
  the frozen metric meaning is not emitted. Such a conflict stops for Planner.

## Constraints and non-goals

- Preserve ordered stream, barrier semantics, 32-operation/4-MiB bounds,
  logical queue capacity, cancellation/failure reasons, rollback, schema,
  journal, FULL durability, parser/routes, coverage and production defaults.
- Do not weaken assertions, alter input, add fake delays, increase timeout,
  bypass queue backpressure or turn the metric correction into an optimization.
- Fresh run-owned generated data only. No TASK-084 old run reuse, direct SDK
  bypass, third validation chain or success rerun.
- No Unity/MCP/BatchMode, FixtureProject, ZT, Runtime/Dataset deployment,
  private/published resources, real Full Rebuild, external process termination,
  persistent User/Machine environment/PATH writes or Git add/commit/push.
- Verifier remains read-only and reviews the frozen metric contract, behavior
  closure and direct regression only after a stable complete Coder result.

## Acceptance Criteria

- [x] Metric meanings are recorded in the governing task/contract surface and
      the tail/barrier test asserts `CommittedBatchCount`, not total lifecycle
      `CommitCount`.
- [x] Both locked Harness and Production Release graphs build with zero
      warnings/errors and declared output checks pass.
- [x] Seven behavioral cases pass, including tail/barrier, cancellation,
      rollback, provider failure, bounds and backpressure; then eleven adjacent
      cases pass before any comparison sample.
- [x] If behavior and adjacent gates pass, all four original ABBA samples retain
      canonical/count equality, commit/candidate/phase metrics and resource
      observations. A weak or negative performance result is valid evidence and
      yields `DO NOT ADOPT`.
- [x] Cleanup/evidence/environment checks pass and historical TASK-081 through
      TASK-085 evidence remains unchanged.

## Gate Classification

- Functional hard gates: metric semantic correctness, behavior/order/bounds,
  fail-closed outcomes, build/selector correctness and cleanup safety.
- Performance/adoption: conditional after behavior closure; no arbitrary speed
  threshold and no real 600-second Full Rebuild claim.
- Functional verdict: `PASS | FAIL | INCONCLUSIVE | BLOCKED`.
- Evidence status: `COMPLETE | WARNING | PARTIAL`.

## Verification

Exact focused entry, pending implementation:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-producer-metrics-closure -RunId <fresh-task086-run-id> -HardTimeoutSeconds 600`

At most two fresh chains are allowed: one initial and one corrective only for
an in-scope compile/wiring/fixture/metric-report defect. Each has a 600-second
hard limit and cumulative execution at most 1200 seconds. The selector itself
must run behavior `7/7`, adjacent `11/11`, then comparison/ABBA. Stop at the
first actual failure, timeout, drift, ownership, evidence, cleanup or contract
conflict; retain the immutable receipt. No third chain or blind retry.

Stable complete Coder PASS admits the declared independent read-only Verifier;
otherwise return to User/Planner. Verifier does not rerun or edit files.

## Result

Completed generated closure. Immutable Coder Result, independent Verifier
report and Planner disposition are recorded below. Historical results and
receipts remain preserved; see the Verifier's prior-digest evidence limitation.

## Next

- Actor: `User/Planner`.
- Action: align the next performance investigation from the completed ABBA
  evidence. Producer batching remains unadopted; no further execution or Git
  publication is authorized by this closure.

## Execution authorization - 2026-10-12

User explicitly authorized TASK-086. One initial and at most one corrective
chain are active, each hard 600 seconds and cumulative validation at most 1200
seconds. The corrective chain is allowed only for an in-scope compile,
wiring, fixture or metric-report defect. Stop at the first actual failure,
timeout, drift, ownership, evidence, cleanup or contract conflict; preserve
immutable receipts. No third chain, blind retry, direct SDK bypass or success
rerun.

Initial run id: `task086-initial-20261012`; eligible corrective id:
`task086-corrective-20261012`. Dispatch HEAD:
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty. Preserve existing
dirty/protected state, TASK-081 through TASK-085 history and all receipts.
Coder is sole writer. Stable complete Coder PASS automatically admits the
declared read-only Verifier under this grant; partial/failed evidence returns
to User/Planner. No Unity/MCP, Runtime, real resources, Full Rebuild or Git
publication is included.

Current next actor: `resdb.coder.deep`. Next action: implement frozen metric
contract/report correction and run behavior-first closure.

## Result: Coder producer-metrics closure (2026-10-12) - PASS

- Functional verdict: `PASS`. Evidence status: `COMPLETE` for the declared
  generated closure. Actor/profile: `resdb.coder.deep` (`gpt-5.6-sol`, `max`),
  sole writer. Dispatch and release HEAD remained
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging remained empty.
  Existing dirty/protected state and TASK-081 through TASK-085 history were
  preserved.
- Implemented the Harness-only `focused-producer-metrics-closure` entry. The
  TASK-086 entry runs the seven behavioral cases first, the unchanged eleven
  Candidate Cost adjacent cases second, and only then the original four-sample
  ABBA comparison. The pre-existing TASK-084 closure entry and TASK-085
  attribution expectation retain their original meanings. The TASK-086
  tail/barrier path alone asserts `BatchMetrics.CommittedBatchCount == 1` and
  emits total lifecycle commits separately; no production Aggregator, queue,
  writer, schema, journal, durability, parser, route, batching default or
  publication semantic was changed.
- Frozen metric contract was confirmed by execution: for the fixed three-
  identity plus singleton catalog-barrier input, asset count was `3`, catalog
  completion count was `1`, lifecycle `CommitCount` was `5`, committed writer
  batch count was `1`, producer published batch count was `2`, and published
  logical-message count was `4`. Thus total SQLite lifecycle commits, writer
  transaction batches and producer queue publications remain distinct metrics.
- Changed Harness/closure files at writer release, SHA-256:
  `AggregatorProducerBatchContractTests.cs=e1952e3062983778a623c7ca942e6c673cccb2f9af821a8ac441c9c0b1b385bc`;
  `Program.cs=f864b0a47f57a71be237dd9077d6b6671497df4f4b3043d353a7b89792e6bf1c`;
  `Run-Contract-Tests.ps1=2d878f5199243d57b94408ba23124ae2ec770e3eb654610bde08579ce2ca7156`.
  This task card's SHA-256 immediately before this append was
  `86f2181964235b6171a570d7001585ed309252a2fe3fd93c9d37994b05e6761c`;
  its final self-hash is necessarily reported outside this embedded Result.
  PowerShell parse and task-scoped `git diff --check` passed before execution.
- Exact command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-producer-metrics-closure -RunId task086-initial-20261012 -HardTimeoutSeconds 600`.
  Exit `0`; receipt status `success`; elapsed `118926 ms`; source snapshot
  `4998682db077fee50a49e3fa949581d1388ae369bcdb2aac2775794ef49ce4ee`.
  Both locked Release graphs built with `0` warnings and `0` errors; Harness
  outputs `5/5` and Production outputs `5/5` passed.
- Ordered closure counts: behavior `7/7`; Candidate Cost adjacent `11/11`;
  comparison `1/1`; primary `8/8`; ABBA samples `4/4`. Every sample retained
  the same canonical digest
  `ceae98ccb6f68a53baf0dad9fc7bd0f9ee5465c5c3e0298eccf9afa13078dd80`,
  assets `576`, edges `512`, identity-only routes `64` and ordinary routes
  `512`. Each sample reached manifest, aggregator drain, route production,
  candidate validation, publication and resource-evidence milestones before
  its completed/correctness-retained marker. Transaction batch bounds,
  candidate/Provider nested phase metrics, producer/queue/in-flight ownership
  and resource observations remained retained by the original sample contract.
- Original ABBA order and selected durable sample observations:
  `pair1-baseline`: candidate `18574380 us`, end-to-end `18863730 us`, commits/
  transactions `1789/1789`, producer buffer/queue/in-flight peaks `0/3/0`,
  queue waits `0`, drain waits `1`, managed allocated bytes `645488368`, peak
  working set `84766720`, observed peak private bytes `31698944`;
  `pair1-grouped`: candidate `20057389 us`, end-to-end `20392196 us`, commits/
  transactions `333/333`, peaks `8/8/8`, queue waits `46`, drain waits `1`,
  allocated `642228232`, working set `99155968`, private bytes `39682048`;
  `pair2-grouped`: candidate `18615044 us`, end-to-end `18916175 us`, commits/
  transactions `333/333`, peaks `8/8/8`, queue waits `21`, drain waits `1`,
  allocated `641671552`, working set `99155968`, private bytes `42766336`;
  `pair2-baseline`: candidate `17967207 us`, end-to-end `18290515 us`, commits/
  transactions `1760/1760`, peaks `0/2/0`, queue waits `0`, drain waits `1`,
  allocated `644467600`, working set `101289984`, private bytes `45232128`.
- Performance interpretation is separate from functional PASS. Lifecycle
  commit improvement was `81.2341504649197%`, but aggregate candidate-time
  improvement was `-5.831290250201777%`; pair candidate-time improvements were
  `-7.984164208980327%` and `-3.6056633621463816%`. Both fixed pairs regressed,
  so the result is `DO NOT ADOPT FROM THIS EXPERIMENT`. Generated immutable
  input, inclusive/nested timing and process-wide resource counters do not
  establish retained batch-object memory or the real-project 600-second goal.
- Immutable receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task086-initial-20261012/result.json`,
  SHA-256
  `b513eec26ec31c53464378a4160eb509e359d1780e516edcf32f2520d354620f`.
  Cleanup was `removed`, cleanup error `none`, persistent User/Machine
  environment `unchanged`, and the last durable phase was `completed`.
- `NOT RUN`: eligible corrective `task086-corrective-20261012` because the
  initial chain passed; independent Verifier; Unity, Unity MCP, BatchMode,
  FixtureProject, ZT or other real/private/published resources; Runtime/Dataset
  deployment or capture; real Full Rebuild; device/performance/release
  acceptance; external process termination; Git add/commit/push; AIServer
  Memory/Wiki. No second, third, bypass or success rerun was performed.
- Historical task-card SHA-256 values retained at writer release:
  TASK-081 `f9fa3bb824786df5afcf2f3dc4ce76816a7f247b79a0b466841b2ed188650972`;
  TASK-082 `9633eb8f1174983b6692ab49897b539662a73715fb1ea39e53fbbf6398615e84`;
  TASK-083 `160e5701fa17f3f0f7fe71674df3a49fb7b03ee96f2278b5931d6b22b37ceccb`;
  TASK-084 `7e83d828182a8e25254092bc2754088fdf1db7cdc23d2fd9d48c377e5ef4fb4a`;
  TASK-085 `19602ec68713501abe8229f3808922c2887fbd0017db0364f18357b3a4b5881a`.
- `next_handoff`: owner `resdb.verifier.deep`; action `perform the declared
  independent read-only review of the frozen metric contract, complete
  behavior-first closure and direct regression`; gate `automatically admitted
  by stable complete Coder PASS`; dispatch status
  `coder_complete_pass_writer_released_verifier_admitted`.

Completed: TASK-086 metric-contract/report correction and the complete
behavior-first generated closure passed; writer is released.
Next actor: Verifier. Next action: perform the declared read-only frozen-scope
review without rerunning tests or editing files.

## Independent Verifier: frozen-scope review - 2026-10-12

- Profile: `resdb.verifier.deep` (`gpt-5.6-sol`, `max`), independent read-only
  subagent. Verdict: `PASS_WITH_FOLLOW_UP`; functional verdict `PASS`; evidence
  status `COMPLETE` for the declared generated closure. Findings: none within
  frozen scope; no BLOCKER or actionable direct-regression finding.
- Branch `codex/resdb-development`; HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty. Recomputed source
  snapshot `4998682db077fee50a49e3fa949581d1388ae369bcdb2aac2775794ef49ce4ee`
  matches the receipt. Receipt SHA-256
  `b513eec26ec31c53464378a4160eb509e359d1780e516edcf32f2520d354620f` and
  pre-review task-card SHA-256
  `9ae7bde339795e678f2755ead72295761721e084bdb5e86e2dacb0f046e6e28f`
  match. All three declared implementation hashes match the Coder Result.
- Receipt identity, repository identity and command identity match; status
  `success`, elapsed `118926 ms`, original error `none`, cleanup `removed`,
  cleanup error `none`, persistent environment `unchanged`. Owned run root
  absent; no corrective receipt exists.
- Fixed tail input remains three identities followed by one catalog barrier.
  Assertions retain assets `3`, catalog completions `1`, writer committed
  batches `1`, producer published batches `2` and logical messages `4`;
  lifecycle `CommitCount` is separately reported as `5`. Production ownership
  agrees: writer count advances after successful writer transaction commits,
  producer counters after queue publication, while lifecycle count records
  explicit transaction commits and autocommit commands. Each count is not
  equated with independently proven physical disk persistence.
- Selector is fail-closed and ordered: behavior `7`, unchanged adjacent `11`,
  then original comparison/ABBA. Count/failure blocks the next group; cases
  stop on first failure. Old TASK-084 closure and TASK-085 attribution entries
  remain present. New selector/test source are Harness-only; Production graph
  excludes test source. Bounds, logical capacity/backpressure, cancellation,
  rollback, provider failure and no writer wait in a transaction assertions
  remain intact. ABBA input remains `512` ordinary plus `64` identity-only.
- Evidence counts are consistent: behavior `7/7`, adjacent `11/11`, comparison
  `1/1`, primary `8/8`, ABBA `4/4`; canonical/count equality and phase/resource
  observations retained. Recalculation reproduces lifecycle commit improvement
  `81.2341504649197%`, aggregate candidate improvement `-5.831290250201777%`,
  pairs `-7.984164208980327%` / `-3.6056633621463816%`. `DO NOT ADOPT FROM THIS
  EXPERIMENT` is correctly separated from functional PASS. Wrapper requires
  both locked Release graphs and output assertions; Result records zero
  warnings/errors and `5/5` output checks per graph.
- Historical TASK-081 through TASK-085 task-card hashes match frozen release
  values. All eleven historical receipts exist; eight with prior recorded
  hashes (TASK-081/083/084) match exactly. TASK-082's two receipts and TASK-085's
  receipt lacked prior recorded hashes, so their historical byte-for-byte
  immutability cannot be independently proven. Current status, elapsed,
  cleanup/environment agree with historical reports. Current receipt hashes:
  TASK-082 initial
  `7011596eeca2e8e9d5afe7074f17aaeab9570063e340bdd9cb7d86a85a38ff3e`;
  TASK-082 corrective
  `492958b290025b08334bb3f7084d416908596fdbcbd207e86bbcde180fb76849`;
  TASK-085 initial
  `0082a2c2031425dfaf4b6ad76d938c913942b0eb384581246df5fd37ae18867e`.
- NOT RUN: selector rerun, restore/build, Unity/MCP/BatchMode, FixtureProject,
  ZT/private resources, Runtime/Dataset, real Full Rebuild, device/performance/
  release acceptance, process termination, persistent environment change, Git
  publication or AIServer Memory/Wiki. Generated timing does not establish
  the real Full Rebuild `<=600s` target. Verifier modified no files.
- `next_handoff`: owner `User/Planner`; action `persist report and close the
  generated metric/behavior gate`; gate `review complete, no repair required`;
  dispatch status `verifier_complete_pass_with_follow_up`.

## Planner disposition - 2026-10-12

Accepted the independent `PASS_WITH_FOLLOW_UP` and closed TASK-086 as `DONE`.
The metric semantic conflict and generated behavior gate are closed with one
initial chain; no corrective or repair cycle is needed. Prior-digest evidence
limits remain recorded above and do not block this task.

Adoption disposition: `DO NOT ADOPT`. Both candidate-time pairs regressed even
though recorded lifecycle commit/autocommit counts decreased. Producer batching
remains disabled by default. This is a complete negative generated experiment,
not real-project Full Rebuild performance acceptance or activation permission.

Writer released; no new run, production change, Runtime publication, Unity
operation, commit or push performed by Planner. Next actor: `User/Planner`.
Next action: align the next cost investigation using the existing ABBA evidence.
