# TASK-082: Bounded producer batches through the production Worker

## Status

INCONCLUSIVE

- Parent task: `TASK-075-representative-rebuild-v2`
- Predecessor: `TASK-081-aggregator-batch-window-experiment` (DONE).
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `coder_inconclusive_two_validation_chains_consumed_verifier_not_admitted`
- Date: `2026-10-12`
- Authorization: User accepted the proposed bounded producer-batch direction.
  This card records that agreement. Implementation, validation and subagent
  dispatch have not started. A subsequent execution grant covers the Coder and
  declared independent Verifier together, within the allowance below.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: ordered streaming, bounded queue ownership, SQLite
  transactions, cancellation and cross-module production integration.

## Objective

TASK-081's generated ABBA experiment reduced commits by 36.36%, but candidate
wall time by only 1.21%; its second pair was essentially neutral. Replace
timer-based accumulation as the next optimization hypothesis with explicit,
bounded producer batches. Integrate the mechanism into the existing sequential
production session/reader/parser/bridge/writer path and compare complete
candidate content and elapsed time on generated input.

This is one coherent implementation, generated validation, measurement and
independent review slice. It does not assert that this mechanism alone achieves
the real Full Rebuild target of 600 seconds.

## Frozen design boundaries

1. Preserve the ordered logical message stream: identity, Provider start,
   FactBatch, terminal and catalog/control messages keep their existing meaning
   and order. A batch may span resource boundaries. One resource is not a new
   mandatory atomic transaction unit and need not fit wholly in memory.
2. The producer collects a complete bounded batch before giving it to the
   writer. Flush before adding work that would exceed 32 transaction operations
   or 4 MiB of declared transaction work. Flush the tail at end of input and
   before any existing barrier that requires prior work to be consumed.
   Preserve the next message when it belongs in the next batch. Preserve the
   existing hard ceiling of 64; the selected policy here remains 32.
3. The writer executes received work without a timer-based fill wait. Do not
   hold a SQLite transaction while waiting for input, parsing or source I/O.
   Keep one writer, the existing schema, journal and FULL durability. Commit
   counters continue to describe actual database commits.
4. Producer buffering, queued work and writer-owned work have explicit bounded
   ownership. Preserve existing configured queue capacity in logical-message
   units; an envelope of 32 messages must not count as one message and silently
   multiply the old memory allowance. Record peak buffered/queued logical
   counts and declared bytes, including any pending/in-flight batch. Distinguish
   declared work bytes from actual managed memory or process RSS.
5. No lost, duplicated or reordered work on overflow, backpressure, completion,
   cancellation or failure. Cancellation/failure abort the unpublished
   candidate and preserve the initiating outcome/reason. Cleanup must not
   replace that reason. Existing publication and correctness checks remain.
6. Reuse the real production session and routes, including identity-only and
   ordinary YAML; no alternate test parser, fake SQLite delay or artificial
   source pacing. Ordinary YAML keeps its streaming strategy; large YAML stays
   deferred under the existing v2 coverage contract.
7. This task develops and measures the grouping mechanism in the existing
   production pipeline. Select baseline/grouped mode using an internal scoped
   validation setting, not a new user mode, public profile or second Full
   Rebuild implementation. Unselected production behavior and fill-window
   default remain unchanged until a separate adoption decision.

## Scope

- Fact Aggregator: `AggregatorContracts.cs`, `SingleWriterFactAggregator.cs`,
  `ProviderAttemptAggregatorBridge.cs` and a directly needed bounded
  producer-batch implementation in the same project.
- Production integration: `SourceEpochProductionWorkerSession.cs`,
  `IndexWorkerProductionRoutes.cs` and the directly affected Provider/bridge
  call sites in `IndexWorkerRuntime.cs`. Keep source classification, parser,
  route selection, meta rules and query/publication semantics unchanged.
- Harness: new `AggregatorProducerBatchContractTests.cs`, necessary shared
  generated-source fixture support in `FastRouteIntegrationContractTests.cs`,
  Harness-only selector/reporting in `Program.cs`, production exclusion in
  `UnityResDB.ProjectService.Poc.csproj` and selector-specific wrapper wiring
  in `Run-Contract-Tests.ps1`.
- Existing candidate-cost metrics may be extended additively only where needed
  to expose producer buffer/queue counts and declared bytes. Preserve existing
  metric meanings and terminal partial evidence; use fixed-size aggregates.
- Append immutable results to this card. Planner persists the independent
  review and updates roadmap after stable handoff.

## Constraints and non-goals

- No production identity/digest normalization, assertion weakening, database
  schema/durability change, parser concurrency increase or read-strategy change.
- No new public mode, old-version migration layer, general scheduler or
  controller. Preserve historical TASK-081 implementation and evidence.
- Preserve unrelated dirty/local state. No consumer FixtureProject or ZT
  content, private/published databases or historical generated output access.
- Only fresh run-owned generated sources/candidates may be materialized,
  inspected and cleaned. Reuse one immutable generated source tree across
  comparison samples, each with a fresh candidate; outer ownership cleans once.
- No Unity/MCP/BatchMode launch, real-resource scan, Dataset capture, Runtime
  deployment, operational diagnostic or real Full Rebuild.
- No persistent User/Machine environment or PATH writes, external process
  termination, Git add/commit/push, or AIServer Memory/Wiki queries.
- Verifier is read-only against a stable Coder snapshot and returns findings
  once to User/Planner. No concurrent writer, moving-source review or direct
  Verifier-to-Coder repair requests.

## Acceptance Criteria

- [ ] Grouped production runs use the existing sequential session/routes and
      preserve complete canonical digest equality, 576 assets, 512 edges and
      64 identity-only/512 ordinary routes against baseline on the fixed input.
- [ ] Batches preserve order, overflow/pending work, operation/byte bounds,
      tail and required barriers; writer performs no timed fill wait and holds
      no write transaction while waiting for producer/source activity.
- [ ] Buffer, queue and in-flight work have explicit bounded ownership and
      high-water metrics. Group admission cannot deadlock when nominal group
      size exceeds queue capacity and cannot bypass existing backpressure.
- [ ] Cancellation, producer failure and writer failure preserve exact
      outcomes/reasons, abort candidates without publication, release owned
      state and preserve evidence; rollback and cleanup boundaries are tested.
- [ ] Both real Harness and Production locked restore/Release graphs and
      each graph's five output checks pass with zero warnings/errors; primary
      8/8 and existing candidate-cost adjacent 11/11 pass.
- [ ] Four fixed ABBA samples retain complete per-sample content/counts and
      aggregate metrics before assertions/cleanup. Report commit and whole
      candidate improvements separately, including pair-level variation and
      memory/allocation observations with their measurement limitations.
- [ ] Give an explicit adoption recommendation from evidence. Correctness
      alone or fewer commits alone is insufficient to recommend adoption; if
      candidate benefit is weak/inconsistent, state that result and stop.

## Gate Classification

- Functional hard gates: content/order equivalence, configured bounds,
  backpressure/deadlock freedom at declared test boundaries, terminal outcomes,
  candidate non-publication on failure and required focused tests/builds.
- External scope: generated offline validation only; unavailable Unity/MCP or
  other VCS does not block this slice. Repository identity observations bind
  development evidence, not product installation/use.
- Performance: target a clear candidate-wall-time improvement alongside fewer
  commits and bounded buffering. No new arbitrary percentage threshold is
  imposed. A negative/inconclusive performance result can be a completed,
  correct experiment, but does not justify production activation.
- Real <=600-second acceptance remains in TASK-075 under separate authorization;
  no exact pre-run timing prediction is required by this task.
- Functional verdict: `PASS | FAIL | INCONCLUSIVE | BLOCKED`.
- Evidence status: `COMPLETE | WARNING | PARTIAL`.

## Verification

Exact entry to add:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-producer-batching -RunId <fresh-owned-run-id> -HardTimeoutSeconds 600`

Eight primary cases:

1. Production-route ABBA comparison and complete canonical/count equivalence.
2. Operation/byte boundaries, ordered splitting and pending-work preservation.
3. Producer/queue/in-flight capacity accounting and backpressure with a queue
   smaller than the desired batch, without deadlock or unbounded buffering.
4. Final tail, completion and catalog/control barriers in order.
5. Cancellation with producer-buffered and queued/in-flight work, exact
   cancelled result and no publication.
6. Writer failure and transaction rollback, retaining the initiating reason.
7. Producer/Provider failure with buffered work, abort/cleanup and exact reason.
8. Writer starts transactions only with available bounded work; no timed fill
   or source/producer wait occurs while a transaction is open.

Nearest regression: existing eleven `CandidateCostDiagnosticsContractTests`
cases, unchanged. Selector must run primary 8/8 then adjacent 11/11.

Comparison: fixed 512 small ordinary YAML plus 64 identity-only records from
TASK-081, one shared immutable owned source, order baseline/grouped then
grouped/baseline. Baseline fill zero, grouped fill zero. Each sample fresh;
no sweep, adaptive repeats or fake pacing. Retain actual commits/durations,
batch distributions, writer/queue/drain/producer-buffer metrics, inclusive
Provider/nested bridge and candidate/end-to-end time. Retain available
allocation/process-resource measurements with attribution limitations.

Expected chain duration is under 600 seconds. The proposed execution allowance
is at most two wrapper chains: one initial chain and, only for an in-scope
compile/wiring/fixture or demonstrated local implementation correction, one
corrective chain with a new run id. Static/parse preparation is allowed. Each
chain has a 600-second hard limit; cumulative validation execution cannot
exceed 1200 seconds. Preserve each failed receipt and exact commands. A first
complete PASS ends testing; no routine success rerun. This allowance becomes
active only with the subsequent task execution authorization.

Source/lock/protected-state drift, ownership/evidence/cleanup/environment
failure, ambiguous contract or a need to weaken requirements stops the task
for User/Planner; do not spend the corrective allowance to bypass those gates.
Stop each failing chain at its first actual failed stage/case. No third chain,
full regression or suite expansion. If work unexpectedly exceeds ten minutes,
notify the user; report any budget stop as incomplete evidence rather than
claiming a product timing failure. Repeated unresolved semantic failures return
to bounded design review under the workflow.

Stable complete Coder PASS, attributable snapshot/evidence and writer release
automatically admit one independent read-only Verifier under the same execution
grant. Verifier reviews frozen requirements and direct regression only, without
rerunning builds/tests. Parent waits through both roles. Findings return once;
subsequent repair review covers original findings and immediate regression.

## Result

Not executed. Coder records exact changed files/hashes, branch/HEAD and source
snapshot, per-run commands/exits/errors, build/output and 8+11 counts, per-sample
measurements and equality, producer/queue/in-flight bounds, cleanup/environment
outcomes, performance interpretation, NOT RUN and `next_handoff` owner/action/
gate/dispatch_status. Parent persists Verifier report and final disposition.

## Next

- Actor: User/Planner.
- Action: authorize this coherent Coder plus subsequent read-only Verifier
  execution allowance. No dispatch, build, deployment or real run has started.

## Execution authorization - 2026-10-12

User said "开始执行", activating the frozen Coder implementation/validation
allowance and subsequent independent read-only Verifier in this card. The
maximum two wrapper chains, 600-second per-chain and 1200-second cumulative
validation limits apply; routine in-scope corrections within that allowance
need no new prompt. Preserve every failed run and stop on the stated protected
state/evidence/ownership/contract boundaries. First complete PASS ends testing.

Initial run id: `task082-initial-20261012`. Only if an eligible correction is
needed, use `task082-corrective-20261012`; do not retry under an existing id.
Dispatch HEAD: `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty.
Preserve unrelated dirty state and historical receipts. Coder is sole writer;
parent waits and admits Verifier only after stable complete PASS and writer
release. No deployment, activation, real resources, Unity, Runtime, Full
Rebuild, persistent environment writes or Git publication is included.

Current next actor: `resdb.coder.deep`.
Current next action: implement the frozen slice, run only the bounded allowance,
append attributable immutable Result and release writer to parent. Parent then
dispatches the already authorized independent Verifier only on complete PASS.

## Planner disposition - TASK-082 bounded attempt - 2026-10-12

Accept the Coder result as `INCONCLUSIVE / PARTIAL`; do not admit the Verifier.
The implementation snapshot compiled in both real Harness and Production
Release graphs with zero warnings/errors and five outputs per graph, but neither
validation chain established the functional or performance gates.

- Initial chain `task082-initial-20261012` stopped at the first primary fixture
  after a test-only resource-observation handoff defect. Exit `1`,
  `57481 ms`, cleanup `removed`, persistent environment `unchanged`; primary
  `0/1`, remaining seven primary and adjacent eleven `NOT RUN`.
- The one authorized corrective chain `task082-corrective-20261012` retained
  the additive observation fix but reached the 600-second wrapper timeout.
  Exit `1`, `600058 ms`, cleanup `removed`, persistent environment `unchanged`;
  no primary summary, ABBA sample, adjacent count or performance metric was
  retained. The timeout is a validation-budget stop, not evidence that the
  product misses the real 600-second Full Rebuild target.
- Cumulative formal validation was `657539 ms`, below the declared 1200-second
  allowance, but both permitted chains are consumed. No third chain, direct SDK
  bypass or suite expansion occurred. Writer is released; HEAD remains
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty.
- Adoption recommendation: `DO NOT ADOPT FROM THIS EVIDENCE`. Real route
  correctness, bounded producer/queue/in-flight behavior, candidate equality,
  resource metrics and performance remain unproven. No source or production
  default should be treated as accepted by this attempt.

The immutable Coder Result preserves changed-file hashes, both commands and
receipts, source snapshots, cleanup/environment observations, NOT RUN scope and
next handoff. Historical TASK-081 remains unchanged. A future attempt requires
a new User/Planner decision after reviewing why the first primary path did not
produce a timely summary; do not use a blind narrow patch or reuse an old run
id. No Unity/MCP, real resources, Runtime/deployment, Full Rebuild, persistent
environment change or Git publication occurred.

Completed: TASK-082 bounded implementation and its two authorized validation
chains; no stable acceptance snapshot exists.
Next actor: User/Planner.
Next action: choose bounded read-only design/timeout attribution or defer the
producer-batching experiment; any new implementation or validation needs a new
frozen allowance. Verifier remains not admitted.

## Planner read-only timeout attribution - 2026-10-12

The corrective receipt is a hard wrapper timeout with no retained log tail and
no primary summary. Source inspection confirms the grouped writer has explicit
logical-slot admission, a producer gate, a bounded batch envelope, queue
completion and cancellation paths; it does not by itself identify a deadlock.
The queue releases logical slots when the writer dequeues a batch, while the
writer processes that batch outside the queue lock. The production sample also
has no per-sample or per-route heartbeat persisted before cleanup. Therefore
the evidence cannot distinguish producer backpressure, route execution,
candidate completion/publication, or wrapper child/reporting wait as the first
600-second boundary. Do not claim a batching correctness defect or a real
Full Rebuild performance failure from this timeout.

Recommended next coherent slice, NOT AUTHORIZED: add bounded, fixed-size
diagnostic milestones around each ABBA sample and each terminal phase
(manifest, route/producer, aggregator drain, candidate validation, publication,
resource/evidence capture), with current sample/phase and elapsed monotonic
time retained on timeout. Add a small isolated grouped-aggregator completion
watchdog fixture only if it directly identifies an in-process wait; preserve
the production timeout and cancellation semantics. Reuse existing generated
source and no real resources. Do not change producer batching, queue capacity,
SQLite schema/durability, parser or production default until a milestone
identifies the boundary. A future attempt needs a new task/authorization; do
not reuse consumed run IDs or start a third TASK-082 chain.

Completed: bounded read-only timeout attribution; no further validation or
source change. Next actor: User/Planner. Next action: align or defer the
diagnostic slice; Verifier remains not admitted.

## Result: Coder bounded attempt (2026-10-12) - INCONCLUSIVE

- Functional verdict: `INCONCLUSIVE`.
- Evidence status: `PARTIAL`.
- Actor/profile: `resdb.coder.deep` (`gpt-5.6-sol`, `max`), sole writer.
- Stable development identity: branch `codex/resdb-development`; dispatch and
  final observed HEAD `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`;
  staging remained empty. Existing unrelated dirty/protected state was
  preserved.
- Implemented a default-disabled, internal scoped producer-batch selection.
  Selected grouped runs build complete ordered batches before queue admission,
  cap each batch at the lesser of the selected 32-operation policy and the
  existing logical-message queue capacity, enforce the 4 MiB declared-work
  ceiling, flush the tail and catalog-completion barriers, and give completed
  batches to the existing single SQLite writer without a timed fill wait.
  Unselected production behavior and the default zero fill window remain
  selected by default. No public mode, schema, journal, durability, parser,
  route-selection or publication protocol changed.
- Queue admission is charged in logical messages rather than envelopes and
  exposes fixed-size producer-buffer, queued and in-flight message/declared-byte
  high-water observations. The Harness selector contains the frozen eight
  primary cases and stops the primary group at its first failed case before the
  unchanged eleven adjacent cases.
- Current full-file SHA-256 values for the attributable implementation snapshot:
  `AggregatorContracts.cs=097a90736477a38f6ba3138401b64655ad6e3a5afc08383b2e8851d843c14b37`;
  `SingleWriterFactAggregator.cs=c334f5b8036a87fc176964003c4d4bdc0637141d9b1cc787180de138be381c21`;
  `AggregatorProducerBatchContractTests.cs=ed41dd24d3fc964a8bbcba10062f060187de1060b4733bfeacaf4e16b45020ad`;
  `Program.cs=1be272d32172f9d27b4a8ffc93606a36b76bcc194d520bf5eef3c1c11a66703a`;
  `UnityResDB.ProjectService.Poc.csproj=d32698980c61f743043f1c0ca60d8b3a8513a09fe7a6f0b418cc89aaecbc2e1c`;
  `Run-Contract-Tests.ps1=5115a75d3641f9c921e9b02a184bc5a8c5268a15e7385b8af3f215f78a9a7b89`.
- Static preparation passed before the formal chains: PowerShell parsed the
  wrapper with no errors; `git diff --check` reported no whitespace error; the
  selector, Harness-only source and Production exclusion were present. These
  checks are preparation only and do not replace the wrapper evidence.
- Initial exact command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-producer-batching -RunId task082-initial-20261012 -HardTimeoutSeconds 600`.
  Exit `1`; elapsed `57481 ms`; source snapshot
  `5adec37ddb707c5f0cc6b78b88552668607ecd448cc02cd4c8687ff8946ec207`.
  Both locked restore/Release graphs built with `0` warnings and `0` errors;
  Harness outputs `5/5` and Production outputs `5/5` passed. Primary stopped at
  `0/1`: the first case completed its first generated production run but the
  fixture attempted to read resource observations from a different, empty
  session factory and raised `The generated production sample did not retain
  resource observations.` The remaining primary `7` and adjacent `11` were
  `NOT RUN`. Receipt cleanup was `removed`; persistent environment was
  `unchanged`.
- The one eligible local evidence-wiring correction additively retained the
  completed fixed-size resource observation in existing runtime metrics; it did
  not change producer, queue, writer or route behavior.
- Corrective exact command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-aggregator-producer-batching -RunId task082-corrective-20261012 -HardTimeoutSeconds 600`.
  Exit `1`; wrapper status `timeout`; elapsed `600058 ms`; source snapshot
  `17ae46dd2d0a540680b12e47f6f44b23369da65e82bd7070fe07e21213e57202`.
  Both locked restore/Release graphs again built with `0` warnings and `0`
  errors; Harness outputs `5/5` and Production outputs `5/5` passed. The owned
  child did not return a primary summary before the hard limit, so primary
  `8/8`, adjacent `11/11`, four ABBA samples, canonical digest, 576 assets, 512
  edges, route counts, commit/candidate/pair improvements, and observed
  producer/queue/in-flight/resource maxima are all `NOT RETAINED / NOT
  ESTABLISHED`. Receipt cleanup was `removed`; persistent environment was
  `unchanged`; retained log tail was `none`.
- Cumulative formal validation execution was `657539 ms`, within the declared
  `1200`-second cumulative allowance. Both permitted chains are consumed. No
  third chain, direct SDK bypass, selector expansion or rerun was performed.
- Adoption recommendation: `DO NOT ADOPT FROM THIS EVIDENCE`. The implementation
  compiled in both real graphs, but functional equivalence, bounded runtime
  behavior and candidate benefit were not accepted. The timeout is a validation
  budget stop, not evidence that the product misses the real 600-second Full
  Rebuild target.
- Cleanup/environment: both run-owned validation workspaces reported cleanup
  `removed`; persistent User/Machine environment snapshots were unchanged.
  No historical TASK-081 source/evidence was changed.
- `NOT RUN`: Unity, Unity MCP, BatchMode, FixtureProject acceptance, ZT or other
  real/private/published database access, Runtime deployment, real Full Rebuild,
  device/performance/release acceptance, Git stage/commit/push, and AIServer
  Memory/Wiki. No independent Verifier was admitted because the required stable
  complete Coder PASS and 8+11 evidence do not exist.
- `next_handoff`: owner `User/Planner`; action `decide whether to authorize a new
  bounded design/diagnostic task for the corrective-chain timeout or defer the
  experiment`; gate `new authorization and frozen scope required`; dispatch
  status `coder_inconclusive_writer_released_verifier_not_admitted`.
