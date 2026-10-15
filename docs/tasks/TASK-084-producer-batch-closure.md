# TASK-084: Producer batch attribution and behavior closure

## Status

FAIL

- Parent task: `TASK-082-aggregator-producer-batch`
- Predecessor: `TASK-083-aggregator-timeout-diagnostics` (DONE; finding-only
  PASS, outer-wrapper child-stop execution evidence remains unverified).
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `coder_fail_two_validation_chains_consumed_verifier_not_admitted`
- Current disposition: `FAIL / PARTIAL`; the frozen tail/barrier assertion
  failed after the only eligible corrective chain, so no Verifier is admitted.
- Date: `2026-10-12`
- Authorization: User said "开始执行". Both permitted validation chains are
  now consumed; no further execution or Verifier admission is active.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: actual producer/queue/writer waits, bounded ownership,
  cancellation, SQLite rollback and generated performance evidence.

## Objective

Use TASK-083's corrected diagnostics on the actual TASK-082 execution chain,
locate any observed stall, close demonstrated local defects within the existing
contract, and conditionally complete the original generated ABBA comparison.
Keep attribution, local repair and acceptance in one task. The historical
TASK-082 timeout is unresolved; a new successful probe does not retroactively
explain that timeout or accept the old evidence.

The original selector puts the ABBA comparison first. This task introduces a
focused closure entry that runs seven behavioral cases and eleven adjacent
cases before the original comparison case. Preserve all eight original primary
requirements; reordering does not remove or weaken the comparison gate.

## Scope

- Harness: `AggregatorProducerBatchContractTests.cs`, reusable Harness-only
  recorder/helpers from `AggregatorTimeoutDiagnosticsContractTests.cs`,
  `CandidateCostDiagnosticsContractTests.cs` observation plumbing only, and
  directly needed existing generated production-route fixture helpers.
- Selector: Harness-only registration/dispatch/reporting in `Program.cs`,
  Production exclusions in `UnityResDB.ProjectService.Poc.csproj` if required,
  and `Run-Contract-Tests.ps1` selector/snapshot/bounded-retention wiring.
- A demonstrated local defect may be repaired in the existing Aggregator
  contracts/bridge/writer or `SourceEpochProductionWorkerSession.cs` and its
  direct production bridge call sites. Record the reproducing case/operation,
  wait or failure evidence, initiating reason and exact repair. This is not
  permission for speculative tuning or broader restructuring.
- Append immutable Results to this card; Planner persists the Verifier report
  and updates roadmap. Preserve TASK-081/082/083 Results and receipts.

## Frozen boundaries

- Keep TASK-082's ordered logical stream, 32-operation/4-MiB transaction policy,
  existing hard ceilings and logical queue capacity. Bound producer, queued
  and in-flight ownership; no transaction waits for parsing or source I/O.
- Preserve exact cancellation/failure reasons, rollback, non-publication on
  failure and cleanup semantics. Do not change schema, journal, FULL durability,
  parsers, routes, identity/meta rules, coverage or production defaults.
- Baseline/grouped remains an internal validation setting. No public mode or
  parallel Full Rebuild path; large YAML remains deferred. Use the real
  production sequential identity-only and ordinary YAML routes.
- Preserve every original fixture and assertion meaning. Factor/reorder shared
  Harness calls if needed; no fake parser, SQLite delay, artificial source
  pacing, default identity substitution or assertion weakening.
- Only fresh run-owned synthetic inputs/candidates may be created or cleaned.
  Preserve unrelated dirty/protected state. No FixtureProject/ZT content,
  private Dataset/database, real-resource reads, Unity/MCP/BatchMode, Runtime
  deployment, Dataset capture, operational run or real Full Rebuild.
- No persistent User/Machine environment/PATH writes, external-process
  termination, Git add/commit/push or AIServer Memory/Wiki queries.
- Contract, correctness or production-strategy changes return to User/Planner.
  Do not increase timeout or adjust input/assertions to manufacture a pass.

## Execution and diagnostics

1. Reuse corrected bounded milestones on the actual entry: build/child start,
   fixture start/end, current ABBA sample and actual internal operation/phase.
   Flush each milestone and retain it before cleanup. Publication begins at
   actual BeforePublish, not session disposal. Use actual existing counters
   and waits where available; absent observations remain unknown.
2. Run the original seven non-comparison cases: bounds/pending work, capacity
   and backpressure, tail/barrier order, cancellation, writer rollback,
   Provider failure, and no producer/fill wait in a transaction. Then run the
   unchanged eleven Candidate Cost Diagnostics adjacent cases.
3. Only after 7/7 and 11/11 pass, run the original production-route comparison:
   fixed 512 ordinary YAML plus 64 identity-only inputs, one immutable owned
   source tree, fresh candidate per sample, baseline/grouped/grouped/baseline.
   Preserve canonical digest, 576 assets, 512 edges and 512/64 route counts.
   Check each sample's correctness before interpreting timing; retain partial
   samples before assertions and stop on first failure. Full closure is 8/8
   primary plus 11/11 adjacent, with no duplicate behavioral execution.
4. A failed chain retains exact fixture/sample, last durable phase/operation,
   completed counts, monotonic elapsed, observable wait/counter/resource data,
   initiating reason and cleanup outcome. Distinguish child operation wait
   from wrapper reporting/cleanup, or explicitly leave it unresolved. Never
   infer activity after the last durable observation.
5. Repair only an evidenced local defect within the bounded allowance. An
   ambiguous ownership/contract, strategy change or unresolved repeated
   boundary returns to User/Planner rather than another blind patch.

## Acceptance Criteria

- [ ] Real execution and failure/timeout evidence identify the current fixture,
      sample and last observed operation; known/unknown waits are distinguished.
- [ ] Both actual locked Harness and Production Release graphs pass with zero
      warnings/errors and their existing five output checks each.
- [ ] Seven original behavioral cases and eleven unchanged adjacent cases pass
      before any ABBA sample; terminal reasons, ownership and cleanup remain
      correct. Full primary count is 8/8 only after comparison also passes.
- [ ] Four ABBA samples retain original canonical/count equality, commits,
      candidate and phase times, bounded buffer/queue/in-flight metrics and
      allocation/process-resource observations with measurement limitations.
- [ ] Separate behavioral verdict from performance interpretation. Report
      whole-candidate and pair-level differences; fewer commits alone cannot
      justify adoption. Weak/negative improvement is a valid experiment result
      and leads to DO NOT ADOPT, not assertion or threshold manipulation.
- [ ] Evidence captured before owned cleanup, persistent environment unchanged,
      historical receipts preserved and stable attributable writer handoff.

## Gate Classification

- Functional hard gates: original behavior/content/order/bounds, fail-closed
  cancellation/failure, declared build/output/fixture correctness and cleanup.
- Evidence: a validation-budget stop is PARTIAL/INCONCLUSIVE; it is not proof
  of missing the real user's 600-second Full Rebuild target. Wrapper-stop
  execution proof remains NOT RUN unless actually reached and evidenced.
- Scope: generated validation only. No production adoption/activation here;
  recommendation and real-resource performance acceptance are separate.
- Functional verdict: `PASS | FAIL | INCONCLUSIVE | BLOCKED`.
- Evidence status: `COMPLETE | WARNING | PARTIAL`.

## Verification

New focused entry to implement, pending execution authorization:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-producer-closure -RunId <fresh-task084-run-id> -HardTimeoutSeconds 600`

Proposed allowance: at most two fresh wrapper chains, each hard 600 seconds,
cumulative validation at most 1200 seconds. One initial chain and one corrective
chain only for a demonstrated in-scope compile/wiring/fixture/local defect.
Static/parse preparation is allowed; no direct SDK bypass, separate selector
runs, diagnostic-probe repetition, success rerun or third chain. Each chain
stops at its first actual failed stage/case. Preserve failed receipts and do
not restart under an existing run id. The first complete PASS ends testing.

Ownership, protected-state/source/lock drift, evidence/cleanup/environment
failure or a semantic decision stops for User/Planner; do not spend the
corrective allowance bypassing these boundaries. Notify on a budget stop and
retain partial counts; do not enlarge the timeout. Only run-owned children may
be stopped by the existing wrapper ownership mechanism.

When execution is authorized, the same grant covers the declared subagent
Coder and subsequent independent read-only Verifier. Stable attributable full
functional PASS, complete declared comparison (even with a negative adoption
recommendation) and writer release admit Verifier automatically. Otherwise
return to User/Planner. Parent waits through the serial chain without reviewing
moving sources. Verifier checks frozen acceptance and direct regression once,
does not rerun tests, edit files or contact Coder; findings return to User/Planner.

## Result

Reporting requirements (actual immutable Result follows below): record changed
files/hashes, actual tested entry, run ids/source
snapshots, build/output and per-case counts, partial or complete sample evidence,
observed failure/wait and causal limits, repair evidence if any, commands/exits,
cleanup/environment, behavioral verdict, performance/adoption interpretation,
NOT RUN and next_handoff owner/action/gate/dispatch_status. Preserve all earlier
attempts. A complete new chain is not a retrospective PASS for TASK-082.

## Next

- Actor: `User/Planner`.
- Action: align the unresolved tail/barrier assertion before deciding a new
  bounded grant or deferral. No automatic retry or Verifier admission.

## Execution authorization - 2026-10-12

User explicitly authorized execution. The frozen scope and proposed allowance
are now active: one initial and at most one eligible corrective wrapper chain,
each hard 600 seconds and cumulative validation at most 1200 seconds. Routine
in-scope evidenced corrections within that allowance require no per-error
approval. Stop each failing chain on its first actual failed stage/case;
preserve immutable receipts. No third chain, success rerun, direct SDK bypass
or suite expansion. Protected-state, ownership, source/lock drift,
evidence/cleanup/environment or semantic conflicts return to User/Planner.

Initial run id: `task084-initial-20261012`; if eligible, corrective run id:
`task084-corrective-20261012`. Dispatch HEAD:
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty. Preserve existing
dirty/protected state; these observations bind development evidence only.

Coder is sole writer. Parent waits without reviewing moving sources. Stable
full functional PASS with complete declared comparison and writer release
automatically admits the declared independent read-only Verifier under this
same grant. Negative/weak performance may end as a correct complete experiment
with DO NOT ADOPT. A partial chain returns to User/Planner, not Verifier.

This grant excludes Unity/MCP, real resources, Runtime deployment/activation,
real Full Rebuild, persistent environment changes and Git publication.
Current next actor: `resdb.coder.deep`. Next action: execute frozen TASK-084,
append an attributable immutable Result and release writer to parent.

## Result: Coder bounded closure attempt (2026-10-12) - FAIL

- Functional verdict: `FAIL`. Evidence status: `PARTIAL`.
- Actor/profile: `resdb.coder.deep` (`gpt-5.6-sol`, `max`), sole writer.
  Dispatch and final observed HEAD remained
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging remained empty.
  Existing unrelated dirty/protected state and all TASK-081/082/083 history
  and evidence were preserved.
- Implemented the Harness-only
  `focused-aggregator-producer-closure` entry. It dispatches the seven original
  non-comparison cases first, the unchanged eleven Candidate Cost Diagnostics
  cases second, and only then the original production-route comparison case.
  The old selector and its original comparison-first order remain unchanged.
  Case/sample milestones flush stdout immediately; production samples reuse
  TASK-083's corrected real production/publication observers. Publication is
  observed only at `BeforePublish`/`AfterCommit`; `SessionDisposed` remains
  unmapped. Actual first-seen manifest, route/producer, aggregator completion,
  candidate validation and publication operations are retained when reached;
  absent wait attribution remains `unknown`.
- Attributable implementation SHA-256 values at writer release:
  `AggregatorProducerBatchContractTests.cs=ae01006fa856621014873714d278e2145509319a6df63869d9a52a68fbec1427`;
  `AggregatorTimeoutDiagnosticsContractTests.cs=5ade90934c1cf885004c769de80359d00239ee97fd4dd6974a2420385f600d20`;
  `CandidateCostDiagnosticsContractTests.cs=51f24ea7f981d5ebf44d623a01a651d7bc0a4ce8149c41df1499cbcd81bef733`;
  `IndexJobPhaseTimingContractTests.cs=ab3a0c0eb185739fe16315266beb9079af95f53c93fe8536eae4e2af277ded5b`;
  `Program.cs=a584ee32af28d4b7e518c8b63971e4315dd6872a8a6361da0a295649e271768c`;
  `Run-Contract-Tests.ps1=2d0ab5da6ede785c434773b642c6c73519c7cd03cba82d9a8e9f12a0828406a1`.
  The task-card hash immediately before this appended Result was
  `565f46e723db3fd6a00d703b8743f8d4e711c1916a9a2f5ce2789ce68bf5cfb0`;
  its final self-hash is necessarily reported outside the embedded Result.
- Static preparation: wrapper PowerShell parse passed; focused selector,
  Harness dispatch, production-graph selection and Harness-only compilation
  boundary were present; task-scoped `git diff --check` reported no whitespace
  error. These checks did not replace either formal wrapper chain.
- Initial exact command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-producer-closure -RunId task084-initial-20261012 -HardTimeoutSeconds 600`.
  Exit `1`; status `timeout`; elapsed `600075 ms`; source snapshot
  `40d0f47f642ee2e4c8068826d07b62414a2d3bc9a1e9ffa85629011ebc923eff`.
  Both locked Release graphs built with `0` warnings and `0` errors; Harness
  outputs `5/5` and Production outputs `5/5` passed. The last durable record
  was the first behavioral case
  `aggregator_producer_batch_bounds_and_pending_are_preserved` at `starting`,
  with wait and internal operation `unknown`; no later activity is inferred.
  Behavioral completed count was `0/7`, adjacent was `0/11 NOT RUN`, comparison
  was `0/1 NOT RUN`, and ABBA was `0/4 NOT RUN`.
- The initial timeout demonstrated a local Harness fixture defect. The success
  helper held its artificial writer-start gate while synchronously publishing
  65 identities plus the completion barrier into a 64-logical-message queue;
  after two 32-message batches filled all slots, the next synchronous publish
  could not complete until the same helper released the gate after publishing.
  The only eligible correction removed that artificial gate from this success
  helper. Original inputs, assertions, capacity, 32-operation/4-MiB policy,
  production queue/writer behavior and defaults were unchanged.
- Corrective exact command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-producer-closure -RunId task084-corrective-20261012 -HardTimeoutSeconds 600`.
  Exit `1`; status `failure`; elapsed `42681 ms`; source snapshot
  `f95170859af8f6184931f4055d4aabbfcd268637d48bdab5a153df44b96936f0`.
  Both locked Release graphs again built with `0` warnings and `0` errors;
  Harness outputs `5/5` and Production outputs `5/5` passed. The bounds/pending
  and capacity/backpressure cases passed. The chain then stopped on the first
  failure: `aggregator_producer_batch_tail_and_barrier_order_are_preserved`
  raised `Tail flushing or the catalog barrier changed logical order.` The
  retained evidence does not identify which original assertion conjunct or
  metric differed, so no causal or semantic change is claimed.
- Corrective counts were behavioral `2 passed / 3 reached / 7 total`; the four
  later behavioral cases were `NOT RUN`. Overall primary closure was therefore
  `2/8` passed with one observed failure and five not run. Adjacent remained
  `0/11 NOT RUN`; comparison and all ABBA samples remained `NOT RUN`. The
  required canonical digest, 576 assets, 512 edges, 512/64 route counts,
  commit/candidate/pair timing, phase timing, producer/queue/in-flight bounds,
  memory/allocation/process-resource observations and adoption interpretation
  were `NOT RETAINED / NOT ESTABLISHED`. Recommendation remains
  `DO NOT ADOPT FROM THIS EVIDENCE`.
- Cumulative formal validation was `642756 ms` within the `1200000 ms` ceiling,
  but the initial and only eligible corrective chains are both consumed. No
  direct SDK bypass, separate selector run, success rerun or third chain was
  performed.
- Receipts:
  `task084-initial-20261012/result.json` SHA-256
  `23c3171e5dce9edcdf3c0054915914d269cc9379c3acc34814fa7530a3ee0bc0`;
  `task084-corrective-20261012/result.json` SHA-256
  `65e4269d68918f044769dd0bcce6b7b35284e689c695d98d03a4b3471e51315e`.
  Both run-owned validation workspaces reported cleanup `removed`, cleanup
  error `none`, and persistent User/Machine environment `unchanged`.
- `NOT RUN`: independent Verifier; Unity, Unity MCP, BatchMode, FixtureProject,
  ZT or other real/private/published resources; Runtime/Dataset deployment or
  capture; real Full Rebuild; device/performance/release acceptance; Git
  add/commit/push; AIServer Memory/Wiki. This attempt does not explain the
  historical TASK-082 timeout and does not establish outer-wrapper child-stop
  attribution beyond the current receipt.
- `next_handoff`: owner `User/Planner`; action `decide whether the unresolved
  original tail/barrier assertion receives a newly frozen repair/diagnostic
  allowance or the experiment is deferred`; gate `new authorization required`;
  dispatch status `coder_fail_two_validation_chains_consumed_writer_released_verifier_not_admitted`.

Completed: TASK-084 focused closure entry and bounded two-chain attempt; the
original tail/barrier behavior gate failed and the writer is released.
Next actor: User/Planner. Next action: decide repair/diagnostic scope or defer;
Verifier is not admitted.

## Planner disposition - 2026-10-12

Accept Coder terminal `FAIL / PARTIAL` as this attempt's disposition, not
product release acceptance. The observed tail/barrier assertion is a frozen
behavior gate failure; its cause is not yet established. The initial budget
stop and the corrected success-helper self-block must not be conflated with
TASK-082's historical comparison-first timeout or the real Full Rebuild target.

Both chains are consumed, writer released, Verifier not admitted. Retain both
receipts and the local Harness correction. No third chain, new repair, broader
audit, production adoption or Git publication is authorized. Task remains FAIL;
TASK-082 remains INCONCLUSIVE/PARTIAL, batching remains DO NOT ADOPT.

Next actor: User/Planner. Next action: align bounded attribution of the exact
failed tail/barrier predicates and their test-to-production mapping before
deciding a new repair grant or deferral; do not assume production ordering is
broken solely from this composite assertion.
