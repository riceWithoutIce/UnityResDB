# TASK-088: Producer critical path attribution

## Status

DONE

- Parent task: `TASK-087-producer-cost-attribution`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `closed_verifier_pass_no_findings`
- Date: `2026-10-12`
- Authorization: User explicitly authorized execution; one grant covers the
  serial Coder and subsequent declared read-only Verifier.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: concurrent Provider/bridge and single-writer timing requires
  deep reasoning about ownership, overlap, blocking and evidence integrity.

## Objective

Determine which measured intervals actually lie on the candidate critical path.
TASK-087 retained four complete samples and showed a generated candidate
improvement of 3.67585%, while TASK-086 showed a 5.83129% regression. Writer
and commit intervals fell substantially, but they run concurrently with route
production, so their decrease cannot be treated as equal candidate savings.
Queue backpressure was zero in every TASK-087 sample. This task must measure
the existing synchronization relationship and distinguish observed blocking
from plausible but unproven causes before another optimization is selected.

## Scope

- Harness-only instrumentation/reporting in the existing
  `focused-producer-metrics-closure` path, restricted to synchronization and
  critical-path attribution.
- Reuse the fixed four-sample ABBA input and order from TASK-087. Retain the
  existing sample artifact and add only bounded overlap/blocking fields needed
  to answer this objective.
- Minimal task card and roadmap updates. Preserve all prior task cards,
  receipts, artifacts, dirty/protected state and production behavior.

## Required observations

- Identify Provider route-production intervals, writer dequeue/start/finish,
  transaction/commit boundaries, drain waits and publication/candidate
  milestones using existing ownership observers where possible.
- Record bounded overlap/blocking events or intervals with owner, start/end,
  reason and sample label. If an interval cannot be attributed, record it as
  unavailable rather than infer a critical-path cause.
- Report candidate wall interval alongside the owned intervals. Do not add
  nested or concurrent durations into a fabricated total; do not call Provider
  time parser CPU. Preserve recorded lifecycle commit versus writer-batch and
  producer-publication meanings.
- Conclude only what the evidence supports: observed critical-path blocking,
  observed overlap without blocking, or missing observation that prevents a
  causal decision. The result may recommend no change.

## Constraints and non-goals

- No production Aggregator, queue, writer, parser, route, batching policy,
  concurrency, durability, schema or default change. No optimization patch.
- Preserve correctness, route counts, canonical digest, bounds, barriers,
  cancellation, rollback, provider failure and existing 7 -> 11 -> ABBA order.
- Harness and Production Release graphs must remain separately valid; test
  code stays excluded from Production.
- No Unity/MCP/BatchMode, FixtureProject/ZT/private/real resources, Runtime or
  Dataset deployment, real Full Rebuild, full regression, external process
  termination, persistent User/Machine environment/PATH writes, Git add/commit/
  push or AIServer Memory/Wiki.
- Fresh owned generated data only. No direct SDK bypass, parameter sweep,
  adaptive repeats, third chain or favorable-result rerun. Stop on first
  failure and preserve the immutable receipt.

## Acceptance Criteria

- [x] Existing four-sample generated closure remains correct: behavior 7/7,
      adjacent 11/11, ABBA 4/4 and primary 8/8.
- [x] A bounded artifact retains overlap/blocking observations bound to run,
      source snapshot and sample identity, survives owned cleanup, and honestly
      records unavailable attribution.
- [x] Both locked Harness and Production Release builds have zero warnings and
      errors with existing output checks passing.
- [x] Report separates candidate wall time, nested intervals and concurrent
      ownership; no unsupported causal or real Full Rebuild <=600s claim.
- [x] Result recommends one next direction or explicitly defers optimization
      because critical-path evidence remains insufficient.

## Gate Classification

- Functional hard gates: evidence identity/retention, selector correctness,
  truthful overlap semantics, cleanup safety and build boundaries.
- Evidence warnings: two fixed generated ABBA pairs and synthetic workload do
  not establish real-project behavior or Full Rebuild performance.
- Adoption: `DO NOT ADOPT` remains unchanged; this task is attribution only.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL`.

## Verification

Use the existing selector with fresh run ids:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-producer-metrics-closure -RunId task088-initial-20261012 -HardTimeoutSeconds 600`

One initial and at most one in-scope corrective chain are authorized, each
hard 600 seconds and cumulative at most 1200 seconds. Corrective is limited to
compile/wiring/fixture/report defects. Stop on first failure, drift, ownership,
evidence, cleanup or semantic conflict; no third chain or successful rerun.
Stable complete Coder PASS admits the read-only Verifier under this grant.

## Result

Coder appends immutable run ids, snapshots, changed hashes, exact exits,
overlap/blocking artifact path/hash, per-sample attribution, cleanup,
environment, NOT RUN, limitations and `next_handoff`. Verifier returns one
consolidated read-only report; Planner persists it and decides the next design
direction.

## Next

- Actor: `User/Planner`.
- Action: align the next optimization decision using the observed intervals
  and explicit unavailable writer boundaries. No further execution is active.

## Coder Result (immutable append, 2026-10-12)

- Actor/profile: `resdb.coder.deep`; execution mode `subagent`; sole writer.
- Functional verdict: `PASS` for the frozen Harness attribution scope.
- Evidence status: `COMPLETE` with synthetic/generated workload warning.
- Baseline preserved: branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty at task start;
  unrelated dirty/protected state retained. No production Aggregator, queue,
  writer, parser, route, batching, concurrency, durability or default change.
- Initial command (exact):
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-producer-metrics-closure -RunId task088-initial-20261012 -HardTimeoutSeconds 600`
  Exit `0`; wrapper receipt status `success`; elapsed `129217 ms`;
  cleanup `removed`; persistent environment `unchanged`; original error
  `none`.
- Source snapshot SHA-256:
  `08e98c7ddf41bd74009a06821d0f2bb9c0937940c006001de309ebdf11953162`.
- Changed-file SHA-256 at handoff:
  `AggregatorProducerBatchContractTests.cs`:
  `2f20527a2e0074757c7900a6eadf9ddeba33dbad11a19b0967a1279a475ff171`;
  `Program.cs`:
  `8774be06bb8c2bcfced4521b55ab230423265d2a39476e0574d9512ce6392f77`;
  `Run-Contract-Tests.ps1`:
  `2c0a73e50ecd3e6f9adae3f03ca358d6161085c595981a8d584c61b2e6682b6b`.
- Closure counts: behavioral `7/7`; adjacent candidate-cost `11/11`;
  four ABBA samples `4/4`; primary comparison `8/8`. Fixed source counts
  were `512` ordinary YAML plus `64` identity-only (`576` assets,
  `512` edges); canonical content SHA-256 was identical for all samples.
- Existing producer result retained: commit improvement `82.19727345629511%`;
  candidate improvement `-2.9601359496058643%`; pair 1 candidate improvement
  `5.215655743966401%`; pair 2 candidate improvement
  `-11.530869347916779%`; recommendation remains
  `do_not_adopt_from_this_experiment`.
- Bounded attribution artifact: evidence path
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task088-initial-20261012/producer-cost-attribution.json`;
  schema `unity-resdb-producer-cost-attribution-v1`; size `22372` bytes;
  SHA-256 `83088bfa8e7938c9ade89da8635076648009258ddbad17fc9fea8611c5d9882f`;
  run id, repository identity, source snapshot and sample identity all
  validated; status `complete`, `completed_sample_count=4`.

### Overlap/blocking observations

| Sample | Candidate wall us | Observed overlap | Blocking/count-only observation | Boundary status |
| --- | ---: | --- | --- | --- |
| `pair1-baseline` | `20303679` | identity route + ordinary route overlap candidate; publication outside candidate | producer queue `0/0 us`; drain `1/64183 us` | writer/transaction/drain intervals unavailable |
| `pair1-grouped` | `19244709` | identity route + ordinary route overlap candidate; publication outside candidate | producer queue `0/0 us`; drain `1/53159 us` | writer/transaction/drain intervals unavailable |
| `pair2-grouped` | `21601388` | identity route + ordinary route overlap candidate; publication outside candidate | producer queue `13/404548 us`; drain `1/55926 us` | writer/transaction/drain intervals unavailable |
| `pair2-baseline` | `19368080` | identity route + ordinary route overlap candidate; publication outside candidate | producer queue `0/0 us`; drain `1/57001 us` | writer/transaction/drain intervals unavailable |

The artifact records route-owner intervals as a union and never adds nested
or concurrent durations. Provider execution/bridge, writer, transaction,
commit and drain aggregate metrics remain separate; Provider time is not
described as parser CPU, and queue wait is not treated as duration or cause.

### Observation, inference and limits

- Observed: candidate envelope (`AggregatorStarted` to
  `AggregatorCompleted`), route start/complete envelopes by owner, publication
  `BeforePublish`/`AfterCommit`, queue/drain count-duration values, and the
  complete ABBA correctness/identity/bounds result.
- Inferred only: route and candidate intervals overlap in the Harness sample;
  this is not evidence that either interval blocks the other. No causal
  critical-path attribution is established.
- Unavailable: writer dequeue/start/finish timestamps, transaction/commit
  boundaries, and drain-wait start/end boundaries are not exposed by existing
  ownership observers. They are recorded as `unavailable`, not reconstructed.
- Conclusion: `observed_overlap_without_blocking_signal`; defer optimization
  until owned writer/transaction/drain boundaries are instrumented or a new
  separately authorized evidence stage is granted.
- NOT RUN: Unity, MCP, BatchMode, FixtureProject/ZT/private/real resources,
  Runtime/Dataset deployment, real Full Rebuild, full regression, device,
  performance/release acceptance, process termination, persistent
  environment/PATH writes, Git add/commit/push, AIServer Memory/Wiki.
- Risk/limitation: fixed generated workload and two ABBA pairs do not establish
  real-project behavior or any real Full Rebuild `<=600s` claim. Candidate
  improvement was inconsistent despite lower commit count; `DO NOT ADOPT`
  remains unchanged.
- `next_handoff`: stable complete Coder snapshot is ready for independent
  read-only `resdb.verifier.deep`. Verifier should check only frozen TASK-088
  acceptance, artifact binding/retention, overlap semantics, release graph
  evidence, and direct regression risk. Writer release: no corrective chain
  was needed; Coder is done and checkout is released to Verifier/Planner.

## Independent Verifier report - 2026-10-12

- Actor/profile: `resdb.verifier.deep` (`gpt-5.6-sol`, `max`), independent
  read-only frozen review. Review/functional verdict: `PASS`; evidence status:
  `COMPLETE` with synthetic/generated workload warning. Findings: `NONE`.
  Adoption remains `DO NOT ADOPT`.
- Branch/HEAD matched `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty; unrelated
  dirty/protected state untouched. Recomputed source snapshot
  `08e98c7ddf41bd74009a06821d0f2bb9c0937940c006001de309ebdf11953162`
  matches receipt/artifact. All three declared file hashes match Coder Result.
- Initial receipt: success, `129217 ms`, original error `none`, cleanup
  `removed`, persistent environment `unchanged`. Artifact exists after cleanup:
  `22372` bytes, hash
  `83088bfa8e7938c9ade89da8635076648009258ddbad17fc9fea8611c5d9882f`,
  identities match, complete ordered `4/4`. Only the authorized initial run
  was found; no corrective or favorable-result rerun.
- Selector hard-gates behavior `7/7`, adjacent `11/11`, then comparison.
  Receipt success, primary `8/8` and complete artifact support the declared
  closure. Samples share canonical digest/counts: `576` assets, `512` edges,
  `64` identity and `512` ordinary routes.
- Attribution classes/dispatch are Harness-only; Production excludes the test
  source. Wrapper independently builds both Release graphs with output/isolation
  guards. Stable Coder Result records zero warnings/errors; receipt retains
  child tail, not a separately recountable build log. No rerun was performed.
- Completed prefixes are atomically retained as partial evidence; successful
  child completion requires a complete artifact. Identity/order/required fields/
  size checks precede evidence publication. Cleanup/environment guards remain,
  and artifact survives owned work-root cleanup.
- Timing interpretation: `candidate_wall_microseconds` is the existing broader
  BeginCandidateBuild-to-CompleteCandidateBuild duration, including approximately
  `405342` to `544303 us` before AggregatorStarted. Absolute overlap uses the
  narrower AggregatorStarted-to-AggregatorCompleted envelope; the two are kept
  distinct and not added. Per-owner route intervals are unioned. Publication
  BeforePublish-to-AfterCommit lies outside the observed candidate envelope.
- Writer dequeue/start/finish, transaction/commit and drain-wait absolute
  boundaries are unavailable. Counts/durations are retained without constructing
  intervals. Pair2-grouped queue wait `13 / 404548 us` is retained honestly;
  it cannot be promoted to a critical-path cause from aggregate data alone.
- `observed_overlap_without_blocking_signal` means no attributable critical-path
  blocking signal, not absence of waits. No actual writer-active overlap or
  causal saving is proven. Overall candidate time regressed `2.9601359%`;
  pair1 improved `5.2156557%`, pair2 regressed `11.5308693%`. Non-adoption and
  deferral are supported.
- NOT RUN: Unity/MCP/BatchMode, FixtureProject/ZT/private/real resources,
  Runtime/Dataset, real Full Rebuild, full regression, device/performance/release
  acceptance, process termination, persistent environment/PATH writes, Git
  mutation or AIServer. Verifier modified no files and performed no test rerun.
- Remaining limits: only the frozen Harness scope is proven; no real-project
  behavior, real Full Rebuild `<=600s`, release or deployment acceptance.
- `next_handoff`: owner `User/Planner`; action `persist report and decide the
  next design direction`; gate `frozen review complete with no finding`;
  dispatch status `verifier_complete_pass_no_findings`.

## Planner disposition - 2026-10-12

Accepted independent Verifier PASS and closed TASK-088 as DONE. No repair cycle
is needed. Harness observations and evidence retention passed; the causal
performance question remains unresolved because writer-owned absolute boundaries
are not exposed by the existing observers. This limit is explicitly accepted
for this frozen attribution task, not presented as causal closure.

Producer batching remains DO NOT ADOPT. Three generated experiments now show
inconsistent candidate effects; no additional run, production patch, real-project
operation, Runtime activation or Git publication is authorized here. A subsequent
task that instruments writer-owned boundaries requires a separate scope decision.
Next actor: User/Planner. Next action: align whether further bounded measurement
is worth the cost before selecting another optimization.
