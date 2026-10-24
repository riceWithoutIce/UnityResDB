# TASK-126: Inspection and publication cost attribution

## Status

IMPLEMENTED / FUNCTIONAL_PASS / REVIEW_PENDING — 2026-10-19.
One authorized executable attempt completed; independent read-only review remains.

- Parent task: `TASK-125`
- Current grant: user issued “ok 开始执行”; parent dispatched the sole-writer Coder
  for this frozen diagnostic task and its one bounded 600-second executable attempt.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: bounded cross-module diagnostic change; serial sole-writer
  implementation followed by independent read-only review of a stable result.
- Coder dispatch completed with inherited model/reasoning; no override. Verifier
  admission waits for the stable Coder snapshot below.

## Objective

Attribute finalization and publication costs before selecting structural changes.
The strategic question is which repeated work is necessary at each trust boundary,
and which detailed snapshot work can be separated without weakening correctness.

Source facts: Inspect materializes four collections and then separately hashes
canonical ordered SQL results; hash entry rechecks metadata. Publisher repeats
Inspect at multiple file/directory boundaries. Worker degradation validation uses
Assets and Attempts. Measured TASK-125 samples show a growing Inspect/target cost
for one wide evidence row, not a measured large-row-count graph. The hypothesis
is avoidable repeated traversal/materialization contributes to the serial tail;
its magnitude and end-to-end critical-path importance remain unproven.

## Scope

Under `Packages/com.rice.unity-resdb/Tools~/`:

- fact-aggregator-poc: `AggregatorDatabase.cs`, `SingleWriterFactAggregator.cs`,
  `ImmutableGenerationPublisher.cs`; additive optional diagnostic records/hooks
  in those files or one dedicated diagnostic file.
- project-service-poc: `CandidateCostDiagnostics.cs` for bounded optional output;
  one Harness-only `InspectionCostAttributionContractTests.cs`; guarded selector
  wiring in `Program.cs`, `Run-Contract-Tests.ps1`, `ProjectService.Common.ps1`
  and project file only as needed for the focused entry/build separation.
- `IndexWorkerRuntime.cs`: read-only dependency for degradation-policy semantics;
  no changes to that policy in this task.
- This task's result and concise roadmap status; generated evidence stays under
  the existing ignored validation root, using a fresh RunId.

S1: Inspect timing separates connection open, metadata validation, each of the four
collection read/materialization loops, coverage checks/counters, and logical hash.
Hash timing separately identifies its metadata validation and each table query.
Query timings include execution, ordering, row reads, conversion and hash append;
they do not claim isolated SQL/CPU/allocation cost.

S2: MetadataFinalize separates validated-state UPDATE from PRAGMA optimize.
TargetResolution separates overlap check, UPDATE, unresolved verification and
transaction begin/commit. Preserve existing outer totals and success semantics.
Record unmeasured close/dispose gaps rather than forcing child totals to match.

S3: Publisher timings identify candidate acceptance, durable copy, copy validation,
staging directory validation, final generation validation, file SHA and active
generation reads before publication/switch. Distinguish old active content from
the new candidate. Observe query-entry validation separately. Keep durations
nested with explicit parent/stage identities; use bounded scalar aggregates.

## Constraints

- Diagnostics only: preserve statements, call order, canonical hash encoding,
  list contents/order, transactions, publication checks and failure propagation.
- Preserve every existing dirty/untracked file; no stage, commit, push, reset,
  cleanup of unrelated outputs, fixture configuration or persistent environment.
- Preserve Worker Assets/Attempts degradation-policy inputs and fail-closed
  behavior. No empty-list substitution, snapshot reuse, merged queries, removed
  checks, indexes, concurrency, queue, transaction or SQLite tuning.
- Preserve distinct checks at file-copy, directory commit, old-active and query
  boundaries; future proof reuse is a design question, not this implementation.
- Harness-only fixtures/selectors stay excluded from Production. Production
  diagnostics must not depend on tests. Optional outputs remain bounded and
  compatible; required diagnostic data is present on successful observations.
- No Unity, MCP, BatchMode, ZT, real project reads/indexing, package release or
  consumer installation. A synthetic publisher fixture is not package delivery.
- No AIServer Memory/Wiki queries. Model reasoning inherits at dispatch.
- Coder alone writes; Verifier starts after stable completion and returns one
  consolidated review to User/Planner without contacting Coder.

## Non-goals

No production summary/detail split, single-pass hash/materialization rewrite,
proof caching, pooling, EXPLAIN-driven tuning or performance adoption decision.
No representative Full Rebuild speedup claim or linear extrapolation.

## Acceptance Criteria

- [x] S1/S2/S3 diagnostics map to real production calls and distinguish nested
  work, stage counts, completion, old-active versus candidate content.
- [x] Functional outputs, canonical logical hashes, lists and publication outcome
  remain exact on fixed generated fixtures; existing rejection behavior remains.
- [x] Workload includes four fixed content cases: 64 versus 4096 evidence rows
  crossed with 16 versus 256 ASCII FieldPath characters, with one source, eight
  fixed targets and deterministic content/order. Respect existing batch limits.
- [x] Existing 512 KiB/4 MiB single-row cases remain labeled wide-field evidence;
  they are not row-scaling observations or representative Unity assets.
- [x] One synthetic new-generation publication with no old active and one
  replacement with an old active reveal stage invocation counts; one query-entry
  validation uses the produced fixture. Preserve originals and equal content.
- [x] Record elapsed time and actual work counts/bytes per case, no threshold
  chosen for a favorable timing. No inference of isolated allocation or SQLite
  sort cost from an inclusive timer.
- [ ] Both Harness/Production graphs build, focused cases and one named adjacent
  suite pass; independent review checks stable scope and declared evidence.
- [x] Result ranks next structural candidates with benefit uncertainty and the
  Worker degradation-policy constraint; no automatic optimization follows.

## Gate Classification

- Functional hard gates: unchanged content/hash/publication/fail-closed behavior,
  accurate diagnostic stage binding, bounded output, graph separation, scoped
  focused and adjacent checks.
- External prerequisites and scope: guarded local SDK tooling and owned generated
  fixtures only; missing tooling blocks this operation, not product acceptance.
- Evidence warnings: instrumentation overhead, generated-only workload, one formal
  observation, noisy or unattributable timing; no required speedup threshold.
- Functional verdict: `PASS` for the declared generated fixtures and adjacent suite.
- Evidence status: `WARNING` — one ordered generated observation with instrumentation;
  no representative performance or adoption verdict. Independent review `PENDING`.

## Verification

Planned focused selector: `focused-inspection-cost-attribution` (not implemented
at preparation). Proposed formal RunId: `task126-inspection-cost-observation`.

Planned guarded entry after implementation:

```powershell
& './Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1' -Selector focused-inspection-cost-attribution -RunId task126-inspection-cost-observation -HardTimeoutSeconds 600
```

- One total 600-second executable attempt including preparation, restore, both
  graphs, focused fixtures, observations and adjacent checks; no per-phase reset.
  Reuse existing environment guards before any SDK/version call. Account for
  setup time outside the runner; pass only remaining time to children.
- Freeze and retain source/corpus identity, raw transcripts, command timings,
  original error and partial evidence before cleanup. No overwrite of TASK-125
  or earlier attempt results.
- Adjacent: existing nine-case ordinary single-stream suite only. Focused fixture
  checks exercise publication source/copy tamper rejection, cancellation and
  preservation of the old active generation; do not run a full regression.
- Stop on first failure/timeout; no automatic retry, budget reset, extra baseline
  or performance rerun. Static syntax checks may precede the executable attempt.
- Verifier is read-only and does not rerun SDK, tests or measurements. Return
  findings once. Any repair follows the user's disposition of those findings.

## Result

### Coder implementation and bounded execution — 2026-10-19

- Role: sole-writer Coder. Runtime identifies as Codex / GPT-6 family; exact deployed
  model identifier and numeric reasoning level are not exposed in child metadata.
  Both were inherited from the main dispatch; no separate override was applied.
- S1/S2/S3 diagnostics preserve existing calls, SQL, canonical hash encoding, lists,
  transactions and failure propagation. Inspect timings cover connection, metadata,
  four materialization loops, coverage/counters, integrity and each canonical hash
  query. TargetResolution and MetadataFinalize child timings are distinct. Publisher
  timings distinguish candidate/copy/staging/final/old-active/query boundaries.
  Close/dispose gaps are recorded rather than forced into child totals.
- Harness-only `InspectionCostAttributionContractTests` and guarded selector stay
  excluded from Production. No structural optimization, check removal, pooling,
  query merge, SQLite tuning, queue/concurrency or Worker-policy change was made.

One attempt: `task126-inspection-cost-observation`, selector
`focused-inspection-cost-attribution`, hard total budget 600 seconds. Complete
elapsed **60.690 seconds**, original error **none**. Harness and Production graphs
PASS (0 warnings/errors), SDK 10.0.300; guarded restore/build command records and
persistent-environment unchanged evidence retained. No retry or expanded check.

- Four fixed row×FieldPath cases: **4/4 PASS**; exact contents, order, counts,
  hashes and observed/plain snapshot equality preserved.
- Publication checks: **8/8 PASS**; new generation, replacement, query-entry,
  source/copy tamper rejection, cancellation, and old-active/candidate byte
  preservation passed. Ordinary adjacent suite: **9/9 PASS**.
- Artifact: 70,631 bytes, under 1 MiB; raw transcript, source/build identities,
  SDK ledger and build logs retained in the evidence root.

Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task126-inspection-cost-observation/`.
Source snapshot SHA256: `405825494c7045e6575abca33c918ffeb9ab2632c67368de9e4f3adf4a1df299`.

### Generated observation

| Evidence rows / ASCII FieldPath chars | DB bytes | Validation ms | Target ms | Inspect ms | Evidence materialization / hash query ms | State UPDATE / optimize ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 64 / 16 | 98,304 | 30.263 | 4.929 | 12.308 | 0.503 / 0.676 | 2.304 / 2.615 |
| 64 / 256 | 131,072 | 14.413 | 2.968 | 3.414 | 0.386 / 0.723 | 2.218 / 2.581 |
| 4096 / 16 | 2,465,792 | 110.679 | 21.133 | 72.852 | 16.978 / 53.387 | 2.361 / 2.876 |
| 4096 / 256 | 4,681,728 | 111.840 | 32.429 | 56.282 | 20.693 / 32.606 | 2.463 / 3.297 |

Nested durations are not additive wall time. The 4096-row cases identify evidence
materialization plus its separate canonical evidence hash query as substantial
Inspect work. Width is non-monotonic, so no linear scaling or isolated SQL/sort/
allocation attribution is established. Target commit is material in these samples.
`PRAGMA optimize` is about 2.6–3.3 ms while the state UPDATE is about 2.2–2.5 ms;
whole MetadataFinalize cannot be attributed to optimize. Old 512 KiB/4 MiB samples
remain single wide-field evidence, not row-scaling observations.

First publish 55.804 ms, replacement 59.353 ms, query entry 5.319 ms are separate
operations, not controlled speed comparisons. New publish invokes four full Inspect
boundaries (candidate, copied, staging, final). Replacement adds two old-active
Inspect reads. Query entry performs separate database validation, not full hash/
materialization Inspect. These counts do not justify deleting any safety check.

### Ranked next structural candidates

1. Separate production summary proof from detailed evidence/edge materialization,
   retaining equivalent fail-closed Worker Assets/Attempts inputs and explicit
   diagnostic/test detail paths.
2. Analyze whether ordered evidence reading and canonical hashing can share a
   traversal while preserving bytes and list order; inclusive timers do not prove
   the avoidable fraction.
3. Define proof lifetime/trust boundaries before any copied-file or old-active
   check reuse; current distinct checks remain required.
4. Revisit TargetResolution write/commit responsibility only after design review;
   deprioritize optimize-only tuning. No implementation follows automatically.

Risks: instrumentation overhead, cold effects, one generated observation per case,
no representative Unity/Full Rebuild inference. Unity, real ZT, runtime acceptance,
package delivery/installation and release gates remain NOT_RUN.

## Verifier Verdict

Independent read-only review completed against stable Coder snapshot
`.codex-artifacts/task126-stable-coder-20261019/stable-snapshot.json` with SHA256
`c4f9d9365cfbc983776825ed18a948391a16dfab89fc039afe354573e1520338`.

- Actual execution: inherited main-session reasoning, no separate override; the
  child runtime did not expose an exact model identifier.
- Review actions: no SDK, test, measurement, or file modification; no contact with
  Coder.
- Findings: none; no BLOCKER, P1, or P2 finding. Scope, graph separation, diagnostic
  stage binding, fail-closed/tamper/cancellation behavior, old-active preservation,
  and declared evidence boundaries match the task.
- Verdict: `Functional PASS / Evidence WARNING`.
- Evidence warning remains limited to generated workload, one observation, inclusive
  nested timers and instrumentation/cold effects. No Unity, real ZT, Full Rebuild or
  representative speedup claim is admitted.

Completed: independent read-only review with no findings.
Next actor: User/Planner.
Next action: accept the Functional PASS + Evidence WARNING disposition; any further
measurement or structural optimization requires a new task and authorization.

## Next

- Completed: sole-writer implementation, one bounded executable attempt, and the
  independent read-only review; Functional PASS / Evidence WARNING with no findings.
- Next actor: User/Planner.
- Next action: accept the recorded disposition. Repairs or optimization require a
  new task and authorization.
