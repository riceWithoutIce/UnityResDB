# TASK-085: Tail barrier failure attribution

## Status

DONE

- Parent task: `TASK-084-producer-batch-closure`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `coder_complete_attribution_closed_verifier_not_admitted`
- Current disposition: `PASS / COMPLETE` for attribution only; the preserved
  diagnostic predicate intentionally reports the test expectation mismatch.
- Date: `2026-10-12`
- Authorization: User explicitly authorized execution on 2026-10-12. The
  initial attribution chain completed; no corrective chain was eligible.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Selection reason: narrow Harness assertion attribution with direct Aggregator
  metric and order observation; no architecture or production strategy change.

## Objective

Explain the TASK-084 corrective failure in
`aggregator_producer_batch_tail_and_barrier_order_are_preserved`. Replace the
single composite assertion with independently named observations for asset
count, catalog completion count, database commit count, producer batch count and
published logical-message count. Retain the actual observed values and the
logical batch/message order before cleanup so the next decision can distinguish
test expectation/metric semantics from an Aggregator ordering defect.

This task is diagnostic. It does not make producer batching accepted, rerun
TASK-084's exhausted chains, or explain TASK-082's historical timeout.

## Scope

- Harness-only `AggregatorProducerBatchContractTests.cs` and directly needed
  fixed-size diagnostic/receipt plumbing in `Program.cs`,
  `Run-Contract-Tests.ps1`, or the existing timeout diagnostic helper.
- Direct read-only inspection of `SingleWriterFactAggregator.cs` and related
  Aggregator contracts to map expected queue/batch/barrier semantics.
- One new focused selector for this attribution fixture, or an equivalent
  clearly isolated Harness-only entry. Do not change the existing producer
  selector's order, assertions or production behavior.
- Append immutable Coder Result to this card; Planner persists the independent
  Verifier report and final disposition.

## Constraints and non-goals

- Do not modify production Aggregator, queue, writer, schema, journal,
  durability, parser, route, batching defaults or publication semantics.
- Do not weaken or delete TASK-084 assertions. Copy/split the diagnostic
  observation while preserving the original expected contract in the source of
  truth; report mismatches explicitly.
- Do not use fake SQLite delays, artificial source pacing or a held writer gate
  in the success path. A controlled gate may be used only to observe a named
  wait and must be released safely by owned fixture cleanup.
- Use fresh run-owned synthetic data only. Preserve TASK-081/082/083/084
  source and evidence, unrelated dirty/protected state and persistent
  environment. No Unity/MCP/BatchMode, FixtureProject, ZT, Runtime, Dataset,
  private/published resources or real Full Rebuild.
- No third validation chain, TASK-084 retry, direct SDK bypass, suite expansion,
  persistent User/Machine environment/PATH writes, external process
  termination, Git add/commit/push or AIServer Memory/Wiki query.
- Verifier is read-only, starts only after a stable complete Coder Result, and
  reviews this attribution plus direct regression only.

## Acceptance Criteria

- [ ] The focused attribution run reaches the tail/barrier fixture and records
      each expected and actual value independently.
- [ ] It records ordered producer batches and message kinds/counts, or states
      the observation as unavailable; no later activity is inferred after a
      failure.
- [ ] The result identifies the first mismatching predicate, if any, and
      distinguishes test-only fixture setup from production Aggregator code.
- [ ] Harness and Production Release graphs build with zero warnings/errors and
      their declared output checks pass; owned cleanup and environment checks
      pass.
- [ ] No production behavior or TASK-084 historical evidence changes.

## Gate Classification

- Functional hard gates: truthful independent attribution, no assertion
  weakening, build/selector boundary and cleanup safety.
- Evidence: an unavailable internal observation is `PARTIAL` and requires a
  new design decision; it is not evidence of a production ordering failure.
- Real Full Rebuild, production adoption and performance remain outside scope.
- Functional verdict: `PASS | FAIL | INCONCLUSIVE | BLOCKED`.
- Evidence status: `COMPLETE | WARNING | PARTIAL`.

## Verification

Proposed focused entry, pending implementation:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-tail-barrier-attribution -RunId <fresh-task085-run-id> -HardTimeoutSeconds 300`

One initial bounded chain is proposed, with at most one corrective chain only
for an in-scope compile/wiring/observation defect. Each has a 300-second hard
limit and cumulative execution at most 600 seconds. Stop on the first actual
failure or unavailable observation; preserve the receipt. No automatic retry,
TASK-084 rerun, adjacent suite or ABBA comparison. Stable complete Coder PASS
admits the declared read-only Verifier under the same authorization.

## Result

Not executed. Record changed files/hashes, source snapshot, exact commands and
exits, expected/actual predicate values, ordered batch observation, cleanup and
environment, NOT RUN, limitations and `next_handoff`.

## Next

- Actor: `User/Planner`.
- Action: authorize the narrow Coder plus subsequent read-only Verifier
  attribution chain. No dispatch or validation has started.

## Execution authorization - 2026-10-12

User authorized TASK-085. The proposed allowance is active: one initial chain
and at most one corrective chain for an in-scope compile/wiring/observation
defect, each hard 300 seconds and cumulatively at most 600 seconds. Stop on the
first actual failure or unavailable observation; preserve immutable receipts.
No TASK-084 rerun, third chain, adjacent suite, ABBA comparison, Unity,
Runtime, real-resource operation or Git publication is included.

Initial run id: `task085-initial-20261012`; eligible corrective id:
`task085-corrective-20261012`. Dispatch HEAD and staging must be recorded by
Coder; preserve all existing dirty/protected state. Coder is sole writer.
Stable complete Coder PASS admits the declared read-only Verifier automatically;
partial or failed evidence returns to User/Planner.

Current next actor: `resdb.coder.standard`. Next action: implement the isolated
attribution observation, run the bounded selector and append an immutable Result.

## Result: Coder initial tail/barrier attribution (2026-10-12) - FAIL

- Functional verdict: `FAIL`. Evidence status: `COMPLETE` for the frozen
  attribution fixture. This result diagnoses the TASK-084 composite mismatch;
  it does not claim a production ordering defect or accept producer batching.
- Actor/profile: `resdb.coder.standard` (`gpt-5.6-sol`, `high`), sole writer.
  Dispatch HEAD was `f6a33cd21b07490c374be6b73ea42d1a56e2ca11` on branch
  `codex/resdb-development`; the staging area was empty. Existing unrelated
  dirty/protected state was preserved.
- Changed Harness-only files and SHA-256 values:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/AggregatorProducerBatchContractTests.cs` =
  `A8D39B77A3617FB025ADDEABC017E53EFB660936DE149E06E13CF22049040773`;
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs` =
  `421AA9B75BA51E798155B082FB4F188D2DE4D9E60275981AF46310BA787F5992`;
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1` =
  `6B2B75F2F69261495AFCFF7A63A91B9A346F49B18F0D33F428F8B1A107ABD6A4`.
  No production Aggregator/queue/writer/schema/journal/durability/parser/route
  or batching-default file was changed. `git diff --check` reported no
  whitespace errors for these paths.
- The new selector is Harness-only and leaves the existing
  `focused-aggregator-producer-closure` entry and its composite assertion
  unchanged. It emits all five independent predicates before asserting and
  reports the first mismatch. Producer batch order is explicitly recorded as
  unavailable because `SingleWriterFactAggregator` exposes aggregate producer
  metrics only; no per-batch/message observer was added to production code.
- Exact initial command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-tail-barrier-attribution -RunId task085-initial-20261012 -HardTimeoutSeconds 300`.
  Exit `1`; wrapper receipt status `failure`; elapsed `44228 ms`;
  source snapshot `ad0e790a8711b7fc1f46cdf57586af7f0498fe4cb19ab4181685cad9643c7c8f`.
  Receipt: `.codex-artifacts/unityresdb-validation/evidence/project-service/task085-initial-20261012/result.json`.
- Harness and Production Release graphs both built with `0` warnings and `0`
  errors, and their declared output checks passed. The focused fixture reached
  the tail/barrier operation and stopped on its first failed predicate; no
  later activity was inferred.
- Independent observations (fresh run-owned synthetic data):
  `asset_count`: expected `3`, actual `3`, PASS;
  `catalog_completion_count`: expected `1`, actual `1`, PASS;
  `db_commit_count`: expected `1`, actual `5`, FAIL (first mismatch);
  `producer_published_batch_count`: expected `2`, actual `2`, PASS;
  `published_logical_message_count`: expected `4`, actual `4`, PASS.
  Input message order was recorded as
  `1:AssetIdentityAccepted,2:AssetIdentityAccepted,3:AssetIdentityAccepted,4:CandidateCatalogCompleted`.
  Producer batch/message order was `unavailable` as stated above.
- Static semantics mapping was recorded directly from
  `SingleWriterFactAggregator`: `PublishProducerBatchAsync` writes an
  `AggregatorQueuedBatch` and then increments published batch/message
  counters; a catalog barrier flushes the pending producer buffer before
  publishing the barrier as a singleton; `CommitCount` increments only after
  the writer transaction commits. The observed `CommitCount=5` therefore
  identifies a metric/expectation mismatch at the DB commit predicate, while
  the other four predicates agree; it is not sufficient evidence of an
  Aggregator ordering defect.
- Cleanup/environment: wrapper reported `cleanup_outcome=removed`,
  `cleanup_error=none`, and `persistent_environment=unchanged`. No external
  process was terminated and no persistent User/Machine environment or PATH
  was changed.
- NOT RUN: eligible corrective `task085-corrective-20261012` (not a
  compile/wiring/observation defect), TASK-084 rerun, adjacent suite, ABBA,
  Unity/MCP/BatchMode/FixtureProject/ZT/Runtime/Dataset/private resources,
  real Full Rebuild, external process kill, Git add/commit/push and
  AIServer Memory/Wiki.
- Limitations: per-batch producer order is not observable through the current
  production contract; this is reported honestly rather than inferred. The
  result does not explain TASK-082's historical timeout and does not authorize
  changing the original TASK-084 contract.

Completed: Implemented and executed the isolated tail/barrier attribution
selector; preserved TASK-084 assertions and recorded a complete first-mismatch
receipt (`db_commit_count`, expected 1 vs actual 5). No corrective chain was
eligible or run.
Next actor: `User/Planner`.
Next action: review the commit-count semantic mismatch and decide whether a
new contract/design task is warranted; do not admit Verifier as a PASS gate.

## Planner disposition - 2026-10-12

Accept TASK-085 as a completed diagnostic attribution. The preserved Coder
`FAIL` means the original composite expectation was not satisfied; the
attribution objective is complete and no Aggregator ordering defect was shown.
Do not admit the Verifier or launch a corrective chain. TASK-084 remains
`FAIL / PARTIAL`, its behavior gate is unresolved, and producer batching stays
`DO NOT ADOPT`. Any metric-contract change requires a new task and explicit
authorization; this task does not alter production behavior or acceptance
criteria.

The observed mismatch is `db_commit_count` expected `1`, actual `5`. The
counter includes the producer writer commit plus terminal lifecycle commits
from target-state resolution, candidate-state finalization, staging metadata
validation and `PRAGMA optimize`. The other predicates passed: assets `3/3`,
catalog completion `1/1`, producer batches `2/2`, logical messages `4/4`.
