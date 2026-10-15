# TASK-080: Candidate-build cost attribution

## Status

DONE

- Parent task: `TASK-075-representative-rebuild-v2`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `closed_source_generated_pass_followups_deferred`
- Authorization: User approved serial Coder implementation/self-check and subsequent read-only Verifier on 2026-10-10. Existing first-failure and scope limits remain in force.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Selection reason: bounded instrumentation and focused contract coverage; no new product route or algorithm is requested.

## Objective

Explain the measured `candidate_build` wall time with bounded, truthful
sub-measurements. The result must distinguish productive work from waiting and
must preserve partial measurements on cancellation or failure. This task is an
observability slice for deciding the next optimization; it does not itself
optimize Full Rebuild.

## Scope

- Reuse the existing TASK-079 candidate-cost diagnostics and runtime metrics.
- Add missing bounded timing/count fields for Aggregator transaction and commit,
  queue/drain waits, and path/stability/correctness checks where the existing
  production boundaries can measure them without changing semantics.
- Preserve route measurements for identity-only, ordinary YAML, deferred
  large-YAML, source/meta reads, and parser/provider execution.
- Keep the canonical result-digest binding, partial/unmeasured representation,
  fixed-size receipt, and nested-timing semantics.
- Add focused fixtures that verify cancellation/failure preserves partial data
  and that measured zero is distinct from unmeasured.

## Constraints

- Do not change route selection, parser behavior, concurrency, correctness
  checks, transaction policy, publication, schema semantics, or Full Rebuild
  performance behavior.
- Do not add per-token, per-Fact, per-edge timestamps, logs, or unbounded event
  lists. Use monotonic clock measurements and fixed-size aggregates.
- Do not subtract instrumentation time from real elapsed time. Any overhead
  comparison is advisory and must be measured on equivalent bounded fixtures.
- Preserve all existing task evidence and protected Unity/Fixture/ZT state.
- No Unity, Unity MCP, private Dataset, real resource tree, Runtime deployment,
  Full Rebuild, Git stage/commit/push, or environment-variable mutation.
- Stop on the first build/test/evidence/cleanup failure; no automatic retry or
  Attempt 2 is implied.

## Non-goals

- No optimization decision, parallelism change, batching change, SQLite schema
  change, correctness-check removal, or route redesign.
- No claim that a diagnostic receipt alone proves real-project performance.

## Acceptance Criteria

- [ ] Diagnostics report separate bounded counts and durations for transaction,
      commit, queue/backpressure or drain waits, and measurable correctness
      checks, while retaining route/source/meta/parser/writer fields.
- [ ] Nested intervals are explicitly labeled and cannot be summed as wall
      time; missing values remain `unmeasured`, not fabricated zeroes.
- [ ] Cancellation and failure fixtures preserve the partial receipt and its
      result-digest binding without publishing a generation.
- [ ] Receipt remains canonical, size-bounded, and backward-compatible within
      the active development contract.
- [ ] Focused selector passes with the existing candidate-cost and nearest
      worker-terminal regression fixtures.

## Gate Classification

- Functional hard gates: truthful bounded metrics, digest binding, fail-closed
  terminal behavior, focused selector and nearest regression pass.
- External prerequisites and scope: none; Unity/real-project execution is not
  part of this task.
- Evidence or operational warnings: instrumentation overhead comparison,
  absolute performance and route-level root cause remain advisory until a later
  authorized operational run.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact command: existing `focused-candidate-cost-diagnostics` selector through
  the bounded contract-test wrapper.
- Expected duration: `<= 10 minutes`; stop on the first failure.
- Adjacent regression suite: nearest worker-terminal timing/publication checks.
- In-scope budget: one Coder implementation and one read-only Verifier review;
  no automatic repair or operational run.

## Result

Coder appends an immutable Result with changed files, source snapshot, focused
selector output, cleanup, and remaining risks. Verifier reviews the stable
Coder snapshot read-only and returns one consolidated Verdict. Preserve all
TASK-079 and TASK-075 history.

## Next

- Actor: User/Planner
- Action: align the separate TASK-075 release/adoption and single operational measurement grant. No real Full Rebuild or Unity operation is authorized by this source/generated closure.

## Verifier Verdict: Attempt 1 (2026-10-10)

`resdb.verifier.standard` completed one read-only review of the stable Coder
snapshot. It made no source, task-card, evidence, Unity, or Git changes and did
not rerun the wrapper.

- Functional verdict: `PASS` for the authorized source/generated scope.
- Evidence status: `COMPLETE`.
- No BLOCKER and no route, concurrency, transaction-policy, correctness, or
  publication drift was found.
- The six changed-file digests, source snapshot, evidence digest, `11/11`
  focused result, dual Release graphs with zero warnings/errors, cleanup, and
  environment evidence match the Coder Result.
- The review confirmed real SQLite transaction/commit and autocommit boundaries,
  queue backpressure and drain timing, candidate fingerprint/candidate/proof
  correctness timing, partial route receipts, digest/canonical/size checks,
  and the Harness-only selector/Production compilation boundary.

Non-blocking FOLLOW-UP findings:

- `P2` in `CandidateCostDiagnostics.cs` validation: read-side validation checks
  that `ResultSchema` is nonempty and `ResultSha256` has length 64, but does not
  bind the schema to the expected `FastFullRebuildWorkerResult` schema or require
  a valid hexadecimal digest. The writer also does not independently verify the
  result file at that boundary.
- `P2` in the same validation path: `ReceiptBytes` is not recomputed and compared
  with the canonical serialized length on read. Publication applies a byte-size
  limit to newly written receipts, while the generic read path has a larger
  bound. Existing fixtures do not cover a canonical receipt with a falsified
  byte-count field or an incorrect nonempty result schema.

These are evidence-contract hardening candidates, not a product BLOCKER. No
repair, new attempt, Unity/MCP run, Runtime operation, real Full Rebuild, or Git
publication is authorized by this review. TASK-080 remains awaiting Planner
disposition on whether to accept the follow-ups or create a separate narrow
hardening task.

Completed: TASK-080 Attempt 1 source/generated implementation and independent
read-only review.
Next actor: User/Planner.
Next action: decide disposition of the two P2 evidence-hardening follow-ups;
preserve the PASS evidence and do not rerun the completed chain.

## Result: Attempt 1 (2026-10-10) - PASS

- Functional verdict: `PASS`.
- Evidence status: `COMPLETE` for the authorized source/generated scope.
- Actor: `resdb.coder.standard`.
- Changed implementation files in this Attempt:
  `AggregatorDatabase.cs`, `SingleWriterFactAggregator.cs`,
  `IndexWorkerRuntime.cs`, `SourceEpochProductionWorkerSession.cs`,
  `CandidateCostDiagnostics.cs`, and `CandidateCostDiagnosticsContractTests.cs`.
  This task card append is the only documentation change for the Attempt.
- Implementation: Aggregator transaction and commit boundaries now retain
  monotonic inclusive microseconds (including autocommit boundaries); bounded
  queue backpressure and `CompleteAsync` drain waits retain count and elapsed
  microseconds; candidate validation, source/meta fingerprint stability and
  convergence-proof checks retain fixed aggregate correctness count/time.
  Existing receipt operation slots now report measured transaction, commit,
  drain, queue and path/stability/correctness values while preserving the
  fixed 14-operation receipt, nested-inclusive timing declaration, null
  unmeasured representation, and result digest binding.
- Changed-file SHA-256 snapshot:
  `AggregatorDatabase.cs=CD9266CA4169709069B9E63A2E5F9A0A88D9BC74FD78395501F936013853EB61`;
  `SingleWriterFactAggregator.cs=E070C8FC63165C417038832CCBBDD7F0D969D276E5649D9AC0840AA0B5731B11`;
  `IndexWorkerRuntime.cs=B06A2B15932B11530DD885843E05E92F4F2ABA88A16639B4958BE023CE0A7563`;
  `SourceEpochProductionWorkerSession.cs=11390D2D0009BE6DC17F87C0F7743463931B5957013A0462B7AED19A8265D3A4`;
  `CandidateCostDiagnostics.cs=F9D1DF7038E22ACBCD7B4F398E75679AEEB55774A7BB6B1083277612D0F5AF3A`;
  `CandidateCostDiagnosticsContractTests.cs=1083EC24A4BA1AF941047C539944E82E7A0167AF24E9529517064E70172F17D1`.
- Source snapshot SHA-256 from the wrapper evidence:
  `a4913f18d1ee649df8362679ab2b24ad902c15e13a03ee9ea9edc21191f9d171`.
- One authorized bounded command, exit `0`:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task080-attempt1-20261010 -HardTimeoutSeconds 600`.
- Harness Release graph: `0` warnings, `0` errors, all five declared outputs.
  Production Release graph: `0` warnings, `0` errors, all five declared
  outputs. Focused candidate-cost diagnostics: `11/11`, comprising nine
  candidate-cost fixtures plus
  `candidate_cost_adjacent_worker_terminal_outcomes_are_strict` and
  `candidate_cost_adjacent_timing_publication_is_immutable_and_bounded`.
- Generated overhead advisory: enabled `260828 us`, disabled `253319 us`,
  elapsed ratio `1.0296424666132427`; enabled current-thread allocation
  `3624256`, disabled `3637824`, allocation ratio `0.9962702978483841`;
  single ordered generated sample, no hard threshold.
- Immutable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task080-attempt1-20261010/result.json`,
  SHA-256 `C0EA740EEA5C5463A0BA0865047A9158BBAF86EC7722E580BAC15BBFECD4AFC5`;
  evidence status `success`, elapsed `51840 ms`, original error `none`.
  Wrapper-owned run root was removed, cleanup error `none`, and persistent
  environment was unchanged.
- The focused fixtures retain success, cancellation and failure partial
  receipts with terminal/result digest binding, canonical/size checks,
  nested-timing semantics and measured-zero versus unmeasured assertions.
- NOT RUN: read-only Verifier, Unity/MCP/BatchMode, real Unity Console or
  private resources, Runtime release/deployment, real Full Rebuild,
  device/performance/release acceptance, Git stage/commit/push, environment
  mutation, and external process termination.

Completed: Attempt 1 implemented bounded candidate-cost attribution and passed
the focused dual-graph source/generated acceptance chain; writer released.
Next actor: independent read-only Verifier.
Next action: review this stable source snapshot and evidence against TASK-080
acceptance criteria and nearest worker-terminal/timing regressions; do not run
Unity or a real Full Rebuild.

## Planner Disposition - 2026-10-11

Accept the independent source/generated PASS and close TASK-080 as DONE.
Retain the two P2 read-side receipt-validation findings above as deferred
FOLLOW-UP; no repair is dispatched. They do not invalidate the accepted
production-written fixture evidence. Earlier Coder/Verifier reports and their
execution limits remain unchanged.

The accepted instrumentation has not been deployed to ZT and does not establish
representative performance or a successful Full Rebuild. Release installation
and the next real run remain separate TASK-075 operational gates. No commit,
push, deployment or additional test/run occurred during this disposition.
