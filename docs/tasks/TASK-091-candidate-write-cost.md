# TASK-091: Full Rebuild candidate write cost

## Status

DONE

- Parent task: `TASK-090-zt-full-rebuild-acceptance`
- Active actor: `resdb.verifier.deep`
- Active writer: `none`
- Dispatch status: `accepted_pass_with_limits`
- Date: `2026-10-13`
- Authorization: User explicitly authorized execution on `2026-10-13`, covering
  the bounded Coder implementation/checks and subsequent read-only Verifier.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Model: `gpt-6.1-sol`
- Reasoning: `high`
- Reason: shared database policy, rollback, mutable SQL parameters and immutable
  publication boundaries require one coherent implementation and frozen review.

## Objective and evidence

Reduce Full Rebuild candidate write cost through explicit disposable storage
policy and high-frequency SQL reuse, without changing the indexed result or
final publication guarantees. Implement, verify correctness, compare generated
performance and obtain independent review in one task.

TASK-090 processed 47996/133634 records before its stop budget. Candidate wall
time was 698.8617934 seconds; commit cumulative time was 230.171441 seconds.
Those nested/concurrent metrics do not constitute exclusive wall partitions,
prove synchronization is the only cause, or forecast completion. Ten minutes
remains the real-project target; generated performance does not prove it.

Governing contract: `docs/contracts/fast-full-rebuild-v2.md`, section 5.1.
Large YAML remains deferred; producer batching remains disabled.

## Frozen implementation scope

Paths below are under `Packages/com.rice.unity-resdb/` unless stated otherwise.

- `Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
  and `SingleWriterFactAggregator.cs`, with minimal directly required options:
  explicit storage policy, effective-setting checks and provisional Fact command
  reuse. Do not redesign the remaining database or cache all SQL statements.
- `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  and the actual fresh Full Rebuild entry wiring, only as needed to select the
  policy explicitly. Audit direct shared/standalone/incremental call sites so
  they keep their default; no unrelated caller refactoring.
- Direct Harness-only fixtures and selector/report wiring in the existing
  project-service Harness and `Run-Contract-Tests.ps1` validation wrapper.
- Inspect `ImmutableGenerationPublisher.cs` and `SourceEpochWorkerGate.cs` and
  exercise their existing writer-close/durable-copy/validate/pointer boundary.
  A proven missing enforcement at this boundary may receive a minimal fix in
  this task; publication/schema redesign returns to User/Planner.
- This task's append-only Results, its roadmap entry and directly required
  contract clarification. Preserve all unrelated dirty/protected state.

## Storage and SQL invariants

- Only an explicitly owned, fresh Full Rebuild candidate selects
  `journal_mode=DELETE` and `synchronous=OFF`; read back both before work and
  fail closed on mismatch. Absence of a baseline alone is not admission.
- Keep rollback journals, bounded transactions, per-file attempt isolation,
  content/hash/UTF-8/identity checks, Fact/Evidence counts and coverage/graph
  validation. No `journal_mode=OFF`, WAL, all-memory database or dependency upgrade.
- Failed rollback invalidates the whole candidate. No reuse/resume of a dead
  Worker's candidate or compatibility migration for old partial candidates.
- One connection/writer owns reusable provisional insert commands and typed
  parameters. Set every value on every execution, including `DBNull.Value`;
  bind the current transaction and dispose commands before closing the owner.
- SQL/nullable/ordering/constraint semantics remain identical. Do not bypass
  validation, ignore invalid Facts, retain stale transaction references or
  convert failures into successful file contributions.
- Existing incremental storage, durable Unity callback queue, acknowledgement,
  command/lifecycle evidence and published query generations retain policy.
- Keep two parsers, bounded queue, one writer, resource sampling and transaction
  grouping limits unchanged. No producer-batching activation or user setting.

## Publication invariants

Complete and validate the candidate, quiesce/close its writer, materialize the
final database through the existing durable copy, durably write its manifest,
verify the generation, then switch the active pointer. Published databases
must not require a live connection or unmaterialized journal/WAL sidecar.
Pre-switch failure preserves prior active generation; after-switch cleanup or
cancellation does not roll it back. Preserve the initiating reason and report
published-but-unclosed state through existing command recovery.

Generated failure injection proves software ordering/error handling, not
physical power-loss durability of the host filesystem or storage hardware.

## Acceptance and bounded verification

- Effective settings are correct for explicit Full candidates and unchanged
  for durable-default/standalone/incremental construction paths.
- Alternating nullable/non-null Fact fields, changing attempts and transactions,
  constraints, rollback and cancellation do not leak values or contributions.
- Baseline and optimized candidates match canonical identities, Facts,
  Evidence, edges and coverage, including failed-file isolation.
- Existing publisher boundary is exercised: closed writer and complete final
  DB, durable-output ordering, pre-switch failure preserving old active, and
  post-switch failure preserving newly active with recovery required.
- Locked Release Harness and Production builds pass with zero warnings/errors;
  fixtures and comparison controls remain Harness-only.

New focused wrapper entry to implement:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-initial-20261013 -HardTimeoutSeconds 600`

The serial chain covers focused storage/SQL/publication cases, the unchanged
11 Candidate Cost adjacent fixtures, then one bounded generated comparison.
Reuse the established immutable 512 ordinary YAML + 64 identity-only workload,
fresh owned candidate per sample, equivalent diagnostics and disabled producer
batching. Name and record primary fixtures before frozen execution.

For attribution, define A=DELETE/FULL and original SQL, B=DELETE/OFF and original
SQL, C=DELETE/FULL and reused SQL, D=DELETE/OFF and reused SQL. Run the declared
12 samples in order ABBA, ACCA, ADDA; these repeated As are controls for each
pair, not blind retries. Use attributable pre-edit builds or faithful
Harness-only controls; do not add production modes, fake delays or substitute
historical timings. Every sample must match the same canonical result.

Report per-sample candidate wall time, writer/commit metrics and counts,
allocation/GC, CPU and sampled Worker memory with availability/limits, source
and build bindings, effective PRAGMAs and owned cleanup. Do not add overlapping
timings or treat reduced allocation/commit counts as demonstrated speedup.
No instrumentation expansion or separate overhead experiment is required.

Authorized execution grant: one initial and at most one in-scope compile/wiring/
fixture corrective chain, each hard 600 seconds, cumulative 1200 seconds;
corrective RunId `task091-corrective-20261013`. Stop each chain on its first
failure and preserve its receipt. Semantic correctness/publication failure,
design conflict, source drift, ownership/evidence/cleanup/environment failure
or exhausted allowance returns to User/Planner, with no automatic extra run.
Do not discard an unfavorable completed performance result or rerun for gain.

Stable complete Coder evidence and released writer admit the independent
read-only Verifier automatically under a task execution grant. Verifier reviews
the frozen scope and attributable evidence without repeating performance/builds
or starting a broader audit. Parent waits through terminal completion and
persists Results without duplicating review. Findings return once to User.

Functional result, generated benefit and production-adoption recommendation
remain separate: correctness PASS may accompany no demonstrated benefit.

## Exclusions and authorization

No real/private Dataset or Assets read, Unity/MCP operation, FixtureProject
modification, Runtime release/install/activation, ZT Full Rebuild, full regression,
new SQLite dependency, persistent User/Machine environment/PATH write, external
process termination, protected evidence cleanup, AIServer Memory/Wiki query,
stage/commit/push is included.

Card creation and design agreement are not execution or operational acceptance.
One explicit task execution grant covers Coder, bounded checks and subsequent
read-only Verifier. Real-project release/install/run requires its own named
authorization after this task's result is accepted.

Result records exact changed files, source/build bindings, commands/exits,
case counts, comparison table, original errors, evidence/cleanup, separate
functional/performance conclusions, NOT RUN and next_handoff owner/action/gate.

## Execution authorization - 2026-10-13

User authorized the frozen task and its two-chain maximum allowance (600 seconds
each, cumulative 1200 seconds). Coder is the sole checkout writer; independent
read-only Verifier starts only after stable complete evidence and writer release.
No Runtime/Unity/ZT or repository publication scope is added.

Completed: execution authorization recorded; Coder dispatch begins.
Next actor: resdb.coder.deep.
Next action: implement and verify the frozen scope, then return a stable Result
and release writer ownership for the declared Verifier gate.

## Frozen Coder verification declaration - 2026-10-13

Primary focused cases (serial, stop on first failure):

1. write_cost_explicit_policy_and_durable_defaults
2. write_cost_reused_nullable_attempt_transaction_canonical_equivalence
3. write_cost_constraint_rollback_failure_and_cancel_isolation
4. write_cost_failed_rollback_invalidates_candidate
5. write_cost_closed_writer_complete_durable_publication
6. write_cost_pre_switch_failure_preserves_prior
7. write_cost_post_switch_failure_preserves_active_recovery
8. write_cost_cancellation_preserves_prior_active

Then unchanged Candidate Cost 11; then generated comparison samples:
01 A, 02 B, 03 B, 04 A, 05 A, 06 C, 07 C, 08 A, 09 A, 10 D, 11 D, 12 A.
All use the existing 512 ordinary YAML + 64 identity-only materializer and
production Full Rebuild fixture with fresh owned candidate, default transaction
grouping, diagnostics/resource sampling and producer batching disabled.
The original per-Fact INSERT is faithfully retained in a Harness-only source;
policy override, original INSERT delegation and PRAGMA observation are compiled
only under RESDB_PROVIDER_VALIDATION_HARNESS. Production defaults always reuse
the INSERT and explicitly select fast storage only on fresh scoped/v2 Full entry.
The wrapper binds source, Harness DLL and Production executable hashes and
retains completed samples as candidate-write-cost.json before owned cleanup.

## Immutable initial Coder attempt - 2026-10-13

Command: pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-initial-20261013 -HardTimeoutSeconds 600

Wrapper exit 1; receipt elapsed 19825 ms. Source binding:
5787032054127de36c9ec1b2f7a0c0a03a72dbe513e89c66f2349021484fd86d.
Harness build stopped on first failure, 0 warnings, 2 errors:
Program.cs(14,21) CS0136 local "options" conflicts with enclosing local scope;
Program.cs(15,21) CS0136 local "paths" conflicts with enclosing local scope.
Original wrapper error: "dotnet failed with exit code 1."
No Production build, focused cases, Candidate Cost11 or performance samples ran.
Receipt: .codex-artifacts/unityresdb-validation/evidence/project-service/task091-initial-20261013/result.json.
Cleanup outcome removed; persistent_environment unchanged.
Eligible compile-only correction: rename selector locals to writeCostOptions /
writeCostPaths. No semantic or contract change. Corrective grant remains one
chain, RunId task091-corrective-20261013, hard 600 seconds.

## Immutable Coder Result - corrective terminal - 2026-10-13

Role/profile: resdb.coder.deep, GPT-6.1-sol/high. Writer released after this
append; implementation is stable but acceptance evidence is incomplete.
Functional verdict: BLOCKED. Evidence status: PARTIAL.
Generated performance: NOT RUN; no demonstrated benefit or adoption conclusion.
The two authorized chains are consumed. No third chain, additional test,
implementation correction or independent Verifier dispatch was performed.

### Exact task changes

All package paths below are relative to Packages/com.rice.unity-resdb/:

- Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorContracts.cs:
  explicit DurableDefault/FreshFullCandidateFast storage enum; no user option.
- Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs:
  fresh scoped/v2 Full admission (baseline rejected, existing DB rejected),
  DELETE/OFF or unchanged DELETE/FULL default with immediate effective readback,
  constructor-failure connection disposal, writer-owned provisional INSERT and
  typed parameters, assignment of every field/SQL NULL, current transaction
  binding and clearing even on exceptions, command disposal before writer
  connection closure, rollback-failure invalidation for batch/operation scopes.
- Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/SingleWriterFactAggregator.cs:
  optional durable-default storage argument forwarded to database and internal
  effective-setting properties. Queue, parser/grouping/resource/producer behavior
  unchanged.
- Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/CandidateWriteCostHarnessControl.cs:
  new fully Harness-guarded original INSERT, AsyncLocal policy/SQL/readback
  controls. Original SQL, per-call allocation/AddWithValue/nullable disposal,
  row-count and SQLite-constraint translation reproduce pre-edit implementation.
- Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs:
  fresh scoped/v2 Full selects fast policy explicitly; ordinary coverage keeps
  durable default. Harness override is absent in Production.
- Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/AggregatorProducerBatchContractTests.cs:
  existing generated 512+64 sample helper becomes internal with optional
  database snapshot observer; existing workloads/counts/metrics unchanged.
- Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidateWriteCostContractTests.cs:
  new guarded eight primary cases, stop-first-failure serial Candidate Cost11,
  declared 12-sample ABBA/ACCA/ADDA comparison/report, canonical and effective
  settings/count validation. The isolation fixture is currently invalid as
  described below; later cases and comparison are unexecuted.
- Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs:
  new Harness-guarded focused-candidate-write-cost selector.
- Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj:
  explicitly excludes new test source from Production graph.
- Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1:
  new selector in Harness/Production serial chain; source/Harness DLL/Production
  executable report binding and bounded completed-sample artifact validation/
  publication before owned run cleanup.
- docs/tasks/TASK-091-candidate-write-cost.md and docs/ROADMAP.md:
  frozen fixture declaration, immutable initial error and terminal Result.

No changes to ImmutableGenerationPublisher.cs or SourceEpochWorkerGate.cs:
inspection found existing writer-close/durable-copy/manifest validation/pointer
switch ordering; their TASK-091 dynamic cases remain NOT RUN. Default shared
IndexWorkerRuntime and FullRebuildIncrementalProduction constructors remain
unchanged and omit the new storage argument. Standalone/default and preserved
v2 incremental effective DELETE/FULL were exercised by the first focused case.
Historical dirty state, .codex, FixtureProject, prior evidence and locks preserved.

### Commands, first failure and allowance

Both commands use the card's Run-Contract-Tests.ps1 path and selector:

| Attempt | RunId | Hard limit | Wrapper exit | Receipt elapsed |
| --- | --- | --- | --- | --- |
| initial | task091-initial-20261013 | 600 s | 1 | 19.825 s |
| corrective | task091-corrective-20261013 | 600 s | 1 | 37.112 s |

Corrective exact command:
`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-corrective-20261013 -HardTimeoutSeconds 600`.
Total recorded chain elapsed 56.937 s, below cumulative1200; run-count grant,
not elapsed budget, is exhausted. Initial compile errors and receipt remain
unchanged in the preceding immutable record.

Corrective locked Harness Release build PASS, 0 warnings / 0 errors, build
elapsed14.65 s; Production build elapsed15.90 s, 0 warnings / 0 errors.
Both real dependency graph output
assertions passed. Restores/builds ran only through existing pinned wrapper
(SDK10.0.300 / runtime10.0.8; DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false).
No SDK persistent registration or external process termination was used.

Corrective child exit1, wrapper exit1, first failed primary:
write_cost_constraint_rollback_failure_and_cancel_isolation.
Exact initiating receipt error:
`write_cost_constraint_rollback_failure_and_cancel_isolation: Rice.UnityResDB.FactAggregator.AggregatorContractException: start file attempt violated a staging uniqueness or integrity constraint: SQLite Error 19: 'UNIQUE constraint failed: file_attempts.source_guid, file_attempts.provider'.`
Stack reaches CandidateWriteCostContractTests.Isolation line205, StartAttempt
line984, ExecuteConstrainedInCurrentBoundary line1531,
ExecuteAutocommitConstrained line2786 in the executed snapshot.
The fixture first leaves a started "constraint" attempt for its source/provider,
then attempts "terminal-0" for the same pair. Existing UNIQUE(source_guid,provider)
correctly rejects that fixture arrangement. This is a test fixture error,
not evidence that rollback or SQL reuse failed. No source repair or retry
followed the exhausted corrective chain.

### Executed acceptance and limits

Primary2/8 PASS, third FAIL, remaining five NOT RUN. Candidate Cost adjacent
0/11 NOT RUN; attribution0/12 NOT RUN.

- Explicit/default storage case PASS: standalone and no-baseline scoped default
  DELETE/FULL; explicit fresh v2 Full DELETE/OFF; standalone fast admission
  rejected; preserved v2 incremental DELETE/FULL; fast baseline admission rejected.
- A/B/C/D nullable/canonical case PASS: each produced 2 identities, 2 completed
  attempts, 8 Evidence, 2 edges, zero provisional Facts, valid_complete,
  canonical logical equality. Alternating all optional document/PPtr/meta
  values and SQL NULL across attempts/batches/transactions matched exact expected
  values. These generated correctness candidates are not performance samples.
- Isolation fixture reached and passed its duplicate INSERT constraint/whole
  transaction rollback/no provisional contribution assertion, then failed on
  invalid second source/provider attempt. Failed/cancelled file outcomes,
  later healthy transaction, failed-rollback invalidation, publication and
  cancellation invariants are not accepted by this partial run.
- Publication ordering was inspected statically: candidate validation closes the
  database; gate disposes session before publisher admission; publisher durable
  copy flushes final DB, validates it, durably writes manifest, verifies generation,
  then switches pointer. Dynamic pre/post-switch software failure injection
  and physical power-loss durability remain unproven by this run.

| Ordinal | Mode | Pair | Candidate/writer/commit/counts/CPU/allocation/GC/memory |
| --- | --- | --- | --- |
| 01 | A | ABBA | NOT RUN |
| 02 | B | ABBA | NOT RUN |
| 03 | B | ABBA | NOT RUN |
| 04 | A | ABBA | NOT RUN |
| 05 | A | ACCA | NOT RUN |
| 06 | C | ACCA | NOT RUN |
| 07 | C | ACCA | NOT RUN |
| 08 | A | ACCA | NOT RUN |
| 09 | A | ADDA | NOT RUN |
| 10 | D | ADDA | NOT RUN |
| 11 | D | ADDA | NOT RUN |
| 12 | A | ADDA | NOT RUN |

A=DELETE/FULL originalSQL; B=DELETE/OFF originalSQL;
C=DELETE/FULL reusedSQL; D=DELETE/OFF reusedSQL.
No performance JSON was created because comparison was never reached. No
speedup is claimed from fewer allocations, commit timings/counts or static
implementation; generated benefit, production adoption and real-project
ten-minute acceptance remain separate and unresolved.

### Stable snapshot, evidence and cleanup

Initial source digest:
5787032054127de36c9ec1b2f7a0c0a03a72dbe513e89c66f2349021484fd86d.
Corrective/stable source digest:
946cdc04b9c443518617038e9fc32c71caa79d9513bfb18c8163b4f5b0d1436c.
Read-only digest after terminal matches corrective receipt. No implementation
edits followed corrective execution. Individual stable file SHA256:

| File (short name) | SHA256 |
| --- | --- |
| AggregatorContracts.cs | 1bbe317367befc9d3a0588d350699b5cfeb85062abed1bdbc2dfa6446d4c5e3f |
| AggregatorDatabase.cs | cd118d907de575b235052fa7bf4aaa90b654de927ecb4b5db0406fd99bb16408 |
| SingleWriterFactAggregator.cs | 41ea6bdfdb5955736e2439d6e3abc580fcefa7a0e35dd4acc1d76923ad406ba2 |
| CandidateWriteCostHarnessControl.cs | 7d5b86b355a5397cbbd13b9b51089cb1c482d3233c95f9011473a73e29d54d43 |
| SourceEpochProductionWorkerSession.cs | 7eb72cfd774cd31db177f60e784331b5295e81b8af3fa64cf85cd2970f1e1088 |
| AggregatorProducerBatchContractTests.cs | 3d89bd9e4a78f360bba044b822b47741c9051cae726a7e54365a2c77ba0bdc9e |
| CandidateWriteCostContractTests.cs | 08342a211b731c0469311b97e4aa653658a0e083f0f1ad9c5061e839af3cba88 |
| Program.cs | ff2771659026ba50d8583b3a239756adb7ceb1c30d2927ee1d955b1ea1ac7e88 |
| UnityResDB.ProjectService.Poc.csproj | b2a5b2cc82bcdf7c30f19f31806120e468d7af167d92c804c7970bc69d63f4fe |
| Run-Contract-Tests.ps1 | 133b2aba83d2a4c3c422411af3e8227c72f5e708cd2cc10205c3478d41865e71 |

Durable receipts:
.codex-artifacts/unityresdb-validation/evidence/project-service/task091-initial-20261013/result.json
and .codex-artifacts/unityresdb-validation/evidence/project-service/task091-corrective-20261013/result.json.
Corrective receipt retains complete initiating stack and executed fixture
start/pass/failure tail. Both cleanup_outcome=removed, cleanup_error=none,
persistent_environment=unchanged. Owned attempt run roots were verified absent.
Build outputs/logs were removed by the authoritative wrapper's owned cleanup;
Harness/Production build hash variables were computed before child launch but
not persisted because comparison/report was not reached. Thus no durable
binary-hash binding is available for this failed attempt; source/build graph
commands and reported terminal output are the available compile evidence.
No claim of complete source/build-bound performance evidence is made.

NOT RUN: remaining5 primary, Candidate Cost11, all12 comparison samples,
independent Verifier, full regression, real/private Dataset/Assets, Unity/MCP,
FixtureProject operation, Runtime release/install/activation, ZT Full Rebuild,
power-loss tests, external process termination, memory/Wiki, Git publication.

Verifier admission: NOT SATISFIED (stable source/writer released, but focused
failure and incomplete acceptance evidence). Parent must not dispatch the
complete frozen Verifier under the conditional admission rule.
next_handoff: User/Planner; decide a new bounded fixture-correction grant.
Likely narrow next action is to isolate each constraint/failure/cancel/healthy
attempt under a distinct source identity while retaining schema constraints,
then execute the authorized frozen chain only after a new grant. Current
evidence remains immutable; do not reset or silently extend the prior allowance.

Completed: implementation and two bounded attempts preserved; terminal BLOCKED,
sole writer released.
Next actor: User/Planner.
Next action: decide a new bounded fixture-correction and verification grant.

## Planner disposition and proposed next grant - 2026-10-13

Parent received the stable Coder Result and writer release. The complete frozen
Verifier admission is not satisfied; no Verifier was dispatched and no extra
test/build was run. This is incomplete acceptance due to a reported invalid
fixture arrangement, not a demonstrated product design failure or performance
regression. Initial and corrective Results remain immutable.

Proposed next action, NOT AUTHORIZED: correct only the isolation fixture in
CandidateWriteCostContractTests.cs so independent constraint/failed/cancelled/
healthy scenarios use distinct source identities while preserving all assertions
and production UNIQUE constraints. No production change or weakened assertions.
Run one serial locked Harness/Production build and existing full focused chain,
including the eight primary cases, adjacent11 and declared12 performance samples:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-fixture-repair-20261013 -HardTimeoutSeconds 600`

One chain maximum, hard600 seconds; first failure stops without retry. Stable
complete evidence and writer release would admit the already declared read-only
Verifier. Existing operational, protected-state and Git exclusions remain.
The original two-chain run-count grant is exhausted despite elapsed time being
below1200 seconds; this proposal requires a new explicit User authorization
under this card's frozen stop condition and the workflow Verification budget.

Completed: terminal handoff consumed and next bounded scope made reviewable.
Next actor: User.
Next action: authorize or decline the single fixture-repair chain above.

## Fixture-repair execution authorization - 2026-10-13

User authorized the single bounded fixture-repair chain. Scope is limited to
the invalid isolation fixture's source identity separation in
`CandidateWriteCostContractTests.cs`; production code, schema, constraints,
assertions, storage policy and performance design remain frozen. The chain uses
the named focused selector with a hard 600-second stop and no retry. Stable
complete evidence and writer release admit the already declared read-only deep
Verifier automatically; failure returns to User/Planner without another run.

Next actor: `resdb.coder.deep`.
Next action: apply the fixture-only repair, execute the frozen chain, preserve
the earlier Results, and release writer ownership with a stable Result.

## Immutable Coder Result - fixture-repair terminal - 2026-10-13

Role/profile: `resdb.coder.deep`, GPT-6.1-sol/high. The newly authorized single
fixture-repair chain is consumed. Implementation is stable; sole writer is
released after this Result. Functional verdict: BLOCKED. Evidence status:
PARTIAL. Generated performance: NOT RUN; no benefit or adoption conclusion.
Earlier initial/corrective Results and their receipts remain immutable.

### Exact repair and unchanged boundary

Only `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidateWriteCostContractTests.cs`
was edited as implementation. Its `Isolation` fixture now registers separate
identities: constraint=20, failed=21, cancelled=22, healthy=23. Each attempt and
its Fact batch use the matching identity/GUID/path. The constraint scenario
still submits the same batch twice in one transaction; every pre-existing
assertion, failed/cancelled outcome flag, count, provider, error filter and
completion requirement is preserved. No production/schema/storage/SQL reuse,
publication fixture, wrapper, performance design or policy change was made.
This task card's metadata and append-only Result are the only documentation
changes in this chain; unrelated dirty state and protected paths were preserved.

### Command and first failure

Exactly one serial frozen command ran:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-fixture-repair-20261013 -HardTimeoutSeconds 600`

Wrapper exit 1, child exit 1; immutable receipt elapsed 36371 ms (36.371 s),
hard limit 600 s. Locked Harness Release and Production real dependency graph
builds succeeded; build output reported 15.6 s and 15.0 s respectively and no
warnings/errors. Both graph-output validation chains passed. The existing
pinned wrapper remained unchanged; no persistent SDK/PATH registration or
external process termination was performed.

Primary 4/8 PASS, fifth FAIL, remaining 3 NOT RUN. Candidate Cost adjacent
0/11 NOT RUN. Attribution 0/12 NOT RUN; no candidate-write-cost.json was
created. Frozen ABBA/ACCA/ADDA samples 01-12 (A B B A A C C A A D D A): all
candidate/writer/commit/count/allocation/GC/CPU/memory metrics NOT RUN.

First failed case: `write_cost_closed_writer_complete_durable_publication`.
Exact initiating error preserved by receipt:

`write_cost_closed_writer_complete_durable_publication: Rice.UnityResDB.ProjectService.ProjectServiceContractException: Fast Worker coverage policy identity is unsupported.`

Receipt stack: `SourceEpochWorkerFastHandoff.Create` at
`SourceEpochWorkerGate.cs:127`, `ProductionFixture..ctor` at
`FastRouteIntegrationContractTests.cs:566`, `Publication` at
`CandidateWriteCostContractTests.cs:302`, then focused `Run`. Failure occurred
while constructing the publication fixture, before the declared dynamic
publication assertions. No further diagnosis, repair, retry, Attempt 4,
additional build/test or Verifier dispatch followed this first failure.

### Executed acceptance and limits

- Explicit policy/default case PASS: unchanged standalone/scoped DELETE/FULL,
  explicit fresh v2 Full DELETE/OFF, invalid standalone/baseline fast admission
  rejection, preserved-baseline incremental DELETE/FULL.
- Nullable/canonical A/B/C/D case PASS: exact alternating nullable values and
  SQL NULL across attempts and transactions; 2 identities, 2 completed attempts,
  8 Evidence, 2 edges, zero provisional Facts, valid_complete and identical
  canonical result. These are correctness candidates, not performance samples.
- Repaired isolation case PASS: duplicate INSERT triggered the original
  SQLite-constraint error and rolled back the entire transaction; distinct
  failed and cancelled sources left zero provisional Facts and zero Evidence;
  the subsequent healthy source produced exactly one Evidence and zero
  provisional Facts. Existing UNIQUE(source_guid,provider) remains enforced.
- Failed-rollback invalidation case PASS: injected connection closure caused
  rollback disposal to fail and candidate validation rejected failed rollback.
- Healthy/pre-switch/post-switch/cancellation publication acceptance remains
  unproven by this run. The fifth case failed before its dynamic checks; three
  later cases were not started. Prior static inspection is not substituted for
  the missing dynamic publication evidence.

### Stable source, evidence and cleanup

Source digest at execution and read-only terminal recheck:
`03751c268faf03d2bbe3b3dd0d5c99ab96a56f3a53c51fea4c7befdb85f0b3eb`.
Changed fixture SHA256:
`b8a0d8054c6712a31b728c81aec5cb7a12517a2ea739338b979e8074c1c08712`.
The nine other implementation/wrapper hashes in the prior corrective stable
table were read-only checked and remain exactly unchanged. No implementation
edits followed execution. Harness/Production build hashes were computed by the
unchanged wrapper before child launch but not durably persisted because the
comparison/report entry was never reached; cleaned outputs cannot supply a
later binary binding. Compile/graph output and source digest are the available
attributable evidence; no complete performance/build-hash binding is claimed.

Durable receipt:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task091-fixture-repair-20261013/result.json`.
Receipt SHA256:
`13c54c52708028abb27c1d2703ecef8fd60413ff6eee43b4db003642540ac7ec`.
It retains the initiating error/stack, all four PASS markers, fifth start,
`candidate_write_cost_artifact=none;completed_samples=0`, and terminal state.
Prior receipts remain present with read-only hashes:
initial=`9a9ef8cea9856793a02ab593ace6487cca79f219c044bdb415fae391a0a3ac2b`;
corrective=`75667696d987807208c3bcca4c9e51fa1960a5220bd6b68a11fa3b1fda280a82`.
The existing earlier Results were not rewritten or reinterpreted.

Wrapper cleanup_outcome=removed, cleanup_error=none,
persistent_environment=unchanged. Owned run root
`.codex-artifacts/unityresdb-validation/runs/project-service/task091-fixture-repair-20261013`
was read-only verified absent. Only the new receipt remains in this attempt's
evidence directory; protected prior evidence was preserved. No extra cleanup
or process kills were performed.

NOT RUN: remaining 3 primary, Candidate Cost11, all 12 performance samples,
independent Verifier, full regression, private Dataset/Assets, Unity/MCP,
FixtureProject operation, Runtime release/install/activation, ZT Full Rebuild,
physical power-loss tests, persistent environment/PATH writes, external process
termination, AIServer Memory/Wiki, stage/commit/push. No ten-minute real-project
acceptance or production-adoption claim is made.

Verifier admission: NOT SATISFIED. Stable source and released writer are
available, but focused publication failure and incomplete frozen evidence
prevent the complete declared read-only Verifier gate. Parent must not admit
that Verifier from this partial Result.
next_handoff: User/Planner; assess the preserved publication-fixture admission
failure and decide the next bounded scope/grant. Current allowance is consumed;
no automatic extra run or source correction is authorized.

Completed: authorized fixture-only repair applied; one bounded chain stopped
on its first failure, evidence preserved, stable PARTIAL Result appended and
sole writer released.
Next actor: User/Planner.
Next action: decide a new bounded response to publication-fixture admission
failure; no further Coder or complete Verifier action under this consumed grant.

## Planner bounded attribution - publication fixture - 2026-10-13

Stable Coder Result and writer release received; no complete Verifier admission,
source repair, build/test or further run followed. Read-only tracing of the
reported constructor rejection found a fixture configuration omission:

- CandidateWriteCostContractTests.Cancellation and .Publication pass
  MetaCoveragePolicyIdentity/full_rebuild_coverage_v2 but omit deferLargeYaml.
- ProductionFixture defaults that argument to false and forwards it unchanged.
- SourceEpochWorkerFastHandoff.Create rejects v2 combined with !deferLargeYaml.
  The existing FullRebuildMetaCoverageContractTests.CreateV2 passes true.
- Active v2 coverage already explicitly defers large YAML; the two new fixtures
  must express that same contract. No product requirement or validation change
  is supported by this failure. Later publication behavior remains untested.

Proposed next grant, NOT AUTHORIZED: only set deferLargeYaml:true at both new
ProductionFixture calls in CandidateWriteCostContractTests.cs. Keep production
code, assertions, coverage identity, dynamic publication/cancellation scenarios,
sample order and all previously approved behavior unchanged. Confirm these two
fixture inputs against the existing v2 factory before executing the same full
focused chain; no broader audit, new coverage or weakened checks.

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-v2-fixture-repair-20261013 -HardTimeoutSeconds 600`

One chain maximum, hard600 seconds, first failure stops with no retry. Stable
complete evidence and writer release admit the declared read-only Verifier.
Previous Results and receipts remain immutable; Runtime/Unity/ZT/Git exclusions
remain. The consumed fixture-repair grant does not authorize this new run.

Completed: rejection attributed to frozen v2 fixture inputs; design unchanged.
Next actor: User.
Next action: authorize or decline the two-call fixture correction and single
bounded validation chain.

## V2 fixture execution authorization - 2026-10-13

User authorized exactly the two-call `deferLargeYaml:true` correction and the
named `task091-v2-fixture-repair-20261013` focused chain above. One chain,
hard600 seconds, first failure stops with no retry or broader source change.
All previous Results/receipts, assertions, production coverage validation and
performance design remain unchanged. Complete stable Coder evidence and writer
release admit the already declared independent read-only Verifier automatically.

Next actor: `resdb.coder.deep`.
Next action: apply the two fixture parameters, run the bounded full chain,
append immutable Result and release writer ownership.

## Immutable Coder Result - v2-fixture-repair terminal - 2026-10-13

Role/profile: `resdb.coder.deep`, GPT-6.1-sol/high. The single authorized
`task091-v2-fixture-repair-20261013` chain is consumed. Sole writer is released
after this append; implementation is stable. Functional verdict: PASS for the
executed generated cases. Evidence status: PARTIAL; overall frozen acceptance
is incomplete because comparison-artifact publication failed. Earlier Results
and all three earlier receipts remain immutable. No retry, repair, extra
build/test, Verifier dispatch or operational action followed the failure.

### Exact repair and command

Only implementation change in this grant:
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidateWriteCostContractTests.cs`.
`Cancellation` and `Publication` each explicitly pass `deferLargeYaml: true`
alongside the existing MetaCoveragePolicyIdentity. Inputs match the existing
`FullRebuildMetaCoverageContractTests.CreateV2` factory and active v2 contract.
No production validation/code/schema, assertion, scenario, helper, performance
sample order or other behavior changed. This append is the only documentation
change in this Coder grant. Extensive unrelated dirty/protected state preserved.

Exactly one command executed:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-v2-fixture-repair-20261013 -HardTimeoutSeconds 600`

Locked Harness Release and real Production dependency graphs PASS, each with
0 warnings / 0 errors; reported build elapsed 13.60 s and 13.59 s respectively.
All declared graph-output assertions passed. The validation child completed
with exit 0 (the wrapper passed its exit-code check and reached artifact
publication). Wrapper exit 1. Immutable receipt elapsed 64288 ms (64.288 s),
hard limit 600 s. Existing pinned toolchain/wrapper remained unchanged.

First failure is final evidence publication, not a functional fixture failure:
`validation_workspace_evidence_too_large`, reported at
`Packages/com.rice.unity-resdb/Tools~/common/ValidationWorkspace.Common.ps1:283`.
The size guard rejected serialized evidence. No size-limit/source change,
artifact regeneration, retry or subsequent acceptance run was performed.

### Executed functional acceptance

Primary 8/8 PASS, unchanged Candidate Cost adjacent 11/11 PASS, declared
ABBA/ACCA/ADDA comparison samples 12/12 completed. The console reported each
primary/adjacent PASS and all sample completion; the retained receipt tail
records `Candidate write-cost comparison samples: 12/12` and last durable
phase completed. These execution observations do not replace the missing
complete source/build-bound comparison artifact.

- Explicit/default policy and nullable/canonical A/B/C/D cases PASS, preserving
  standalone/scoped/incremental durable defaults and fresh scoped/v2 Full fast
  admission, exact SQL NULL/optional values across attempts and transactions,
  canonical equality and existing content/accounting validation.
- Constraint rollback, failed/cancelled contribution isolation, subsequent
  healthy transaction and failed-rollback candidate invalidation PASS.
- Healthy publication PASS: writer closed and complete final DB before durable
  copy; active generation converged; final DB valid_complete, 2 assets,
  1 Evidence, 1 edge, no WAL/journal dependency.
- Pre-switch injection at AfterActivePointerTempWrite preserved the prior
  active generation; failed outcome/source_epoch_worker_failure, writer closed.
- Post-switch injection preserved the newly active generation while reporting
  failed/write_cost_post_switch_injected and requiring recovery, writer closed.
- Cancellation before publication preserved the prior active generation and
  did not report successful publication.
- Adjacent11 exercised the unchanged mixed routes, partial failure/cancellation
  counters, pre-session unavailable metrics, digest/canonical/size rejection,
  nested timing meanings, enabled/disabled comparison, optional/malformed/
  containment Editor receipt reads and immutable terminal/timing boundaries.

### Generated comparison and evidence limits

A=DELETE/FULL original SQL; B=DELETE/OFF original SQL;
C=DELETE/FULL reused SQL; D=DELETE/OFF reused SQL. Every sample completed the
same 512 ordinary YAML + 64 identity-only workload with producer batching
disabled, fresh owned candidate and unchanged grouping/diagnostics controls.
Console sample assertions reported canonical equality, 576 assets, 512 edges,
512 Evidence, 512 completed ordinary attempts, zero provisional Facts and
valid_complete. Sample 12's durable tail contains these exact values and
canonical SHA256 `76dfb24e4d006e24f621d5b40cc082203ddd42ffeaa1b408de9d23af1c9dae22`.

No complete `candidate-write-cost.json` survived in the durable evidence
directory. Owned cleanup removed the staging report and build outputs after
publication failure. The following table preserves metrics visible in the
returned console output; only row12 is also present in the immutable receipt
tail. Missing metrics are UNAVAILABLE, not NOT RUN. Rows03-10 executed but
their detailed console JSON was truncated in the tool return and is absent
from the retained tail; it is not reconstructed or replaced by another run.

| Ordinal | Mode/pair | Candidate ms | Writer ms | Commit ms | Transactions/commits | CPU ms | Allocated bytes | GC 0/1/2 | Process WS peak / observed private peak bytes | Retention |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 01 | A/ABBA | 2321.539 | 1808.379 | 1133.049 | 363/363 | 2046.875 | 556223192 | 110/110/110 | 82497536 / 44138496 | Console observation |
| 02 | B/ABBA | 1644.030 | 1099.524 | 148.337 | 608/608 | 2296.875 | 556361312 | 110/110/110 | 91422720 / 37486592 | Console observation |
| 03 | B/ABBA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 04 | A/ABBA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 05 | A/ACCA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 06 | C/ACCA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 07 | C/ACCA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 08 | A/ACCA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 09 | A/ADDA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 10 | D/ADDA | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | UNAVAILABLE | Executed, incomplete retention |
| 11 | D/ADDA | 1281.675 | 873.998 | 109.968 | 435/435 | 1500.000 | 553570592 | 110/110/110 | 105304064 / 44257280 | Console observation |
| 12 | A/ADDA | 2126.600 | 1738.245 | 1082.693 | 352/352 | 1562.500 | 555175592 | 109/109/109 | 105304064 / 37564416 | Immutable receipt tail |

Recorded effective PRAGMAs are delete/2 for A/C and delete/0 for B/D; SQL
control is original for A/B and reused for C/D. Sample12 also retains
transaction duration64.108ms, end-to-end2429.960ms and candidate observer
envelope1759.765ms. Candidate/writer/commit/provider times are nested or
overlapping and must not be added. CPU/allocation/GC are cumulative process
deltas over the resource observation interval, not an exclusive wall partition.
Process peak working set is a process-lifetime high-water value; private peak
is sampled and can miss transient peaks. Writer/transaction/commit/drain
boundary timestamps remain unavailable under the unchanged instrumentation.

Functional generated assertions passed; generated benefit is INCONCLUSIVE
because the required complete paired evidence and binary bindings were not
retained. No speedup/adoption recommendation is made from selected rows,
commit times/counts or allocations. Real-project ten-minute acceptance and
physical power-loss durability remain unproven.

### Stable source, evidence and cleanup

Execution source digest:
`13d08b1822b7612bd438ad0d8707917faeaeca53a3fa5d8c7b9a7a2e5daa9919`.
Wrapper source/lock checks passed after child completion before its final
artifact stage. Changed fixture SHA256 before execution and terminal read-only
recheck: `23c85e1873dc7e51c6fb0d4c8e4f8f759a5d5af20619bbc46b7961a9d4885d02`.
All nine other implementation/wrapper SHA256 values from the earlier stable
table were read-only rechecked and remain unchanged. No implementation edits
followed execution. Harness/Production hash bindings were computed for staging
report use but were not persisted by successful artifact publication; cleaned
outputs cannot supply later binary hashes. No complete binary binding is claimed.

Only new durable evidence file:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task091-v2-fixture-repair-20261013/result.json`.
Size9219 bytes; SHA256
`b096b2aa1c63c47696d124b2d2b519939957a8bae8f1b22764386b772dad0cdb`.
It preserves initiating error, execution source binding, sample12 tail,12/12
completion marker, elapsed time, cleanup and persistent-environment outcome.
Prior receipt hashes remain unchanged: initial
`9a9ef8cea9856793a02ab593ace6487cca79f219c044bdb415fae391a0a3ac2b`,
corrective `75667696d987807208c3bcca4c9e51fa1960a5220bd6b68a11fa3b1fda280a82`,
fixture-repair `13c54c52708028abb27c1d2703ecef8fd60413ff6eee43b4db003642540ac7ec`.

Wrapper cleanup_outcome=removed, cleanup_error=none;
retained tail persistent_environment=unchanged. Owned run root
`.codex-artifacts/unityresdb-validation/runs/project-service/task091-v2-fixture-repair-20261013`
was read-only verified absent. No extra cleanup or external process termination.
The removed owned outputs/report are rebuildable but were not retained; this
attempt's missing evidence is not recovered by rerunning under a consumed grant.

NOT RUN: independent Verifier, full regression, private Dataset/Assets,
Unity/MCP, FixtureProject operation, Runtime release/install/activation,
ZT Full Rebuild, physical power-loss tests, persistent environment/PATH writes,
external process termination, AIServer Memory/Wiki, stage/commit/push.

Verifier admission: NOT SATISFIED. Stable functional PASS and writer release
are available, but final wrapper failure and missing complete comparison/build
evidence prevent the declared stable complete PASS gate. No Verifier dispatched.
next_handoff: User/Planner; assess final evidence-size failure and decide a
separately authorized bounded evidence-publication repair or disposition.
This allowance is consumed; no automatic extra run or broader audit is authorized.

Completed: two-call v2 fixture repair, all generated cases/samples executed,
final evidence failure preserved, immutable PARTIAL Result appended, writer released.
Next actor: User/Planner.
Next action: decide the bounded response to evidence publication failure.

## Planner evidence-publication attribution - 2026-10-13

Stable Coder Result and writer release received. Functional generated result
is PASS (primary8/8, adjacent11/11, samples12/12, both Release graphs), while
evidence remains PARTIAL and performance benefit INCONCLUSIVE. Parent did not
rerun, modify source or dispatch complete Verifier.

Read-only tracing identified an inconsistent artifact-specific size boundary:
Publish-CandidateWriteCostArtifact admits staging JSON up to262144 bytes and
validates its12 samples plus source/build bindings, but its final
Write-ValidationAtomicJson call omits MaximumBytes. That shared helper defaults
to32768 bytes and rejects this report with validation_workspace_evidence_too_large.
The report is then removed during owned cleanup. Its exact full byte size is
unavailable; the failure establishes that final serialized bytes exceeded the
shared default, not that source data or product publication was invalid.

Proposed next grant, NOT AUTHORIZED: only align this artifact's final write to
its existing262144-byte admission cap by passing MaximumBytes262144 at the
Publish-CandidateWriteCostArtifact call to Write-ValidationAtomicJson in
Run-Contract-Tests.ps1. Keep shared default32768, all source/build/sample/canonical
checks, atomic write/flush behavior, production implementation, fixtures and
sample design unchanged. No global limit increase, instrumentation expansion
or publication/lifecycle redesign. Parse the edited script before execution.

The previous report/binaries no longer exist, so complete evidence cannot be
recovered by republishing that attempt. One new attributable full chain is
required and must remain distinct from the prior functional PASS:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-evidence-repair-20261013 -HardTimeoutSeconds 600`

One chain maximum, hard600 seconds, first failure stop/no retry. Complete durable
comparison JSON, source/build bindings, receipt and cleanup must survive the
chain before the independent read-only Verifier is admitted automatically.
Earlier Results/receipts are immutable, and all Runtime/Unity/ZT/Git exclusions
remain. No new performance conclusion is made from retained selected rows.

Completed: terminal handoff consumed and exact evidence-scope repair proposed.
Next actor: User.
Next action: authorize or decline the artifact-local cap correction and one
fresh bounded evidence-producing validation chain.

## Evidence-repair execution authorization - 2026-10-13

User authorized the artifact-local explicit262144-byte final write cap in
Publish-CandidateWriteCostArtifact, preserving the shared32768-byte default,
all checks and production behavior. Parse the edited script, then run exactly
the named task091-evidence-repair-20261013 full chain above, hard600 seconds,
first failure stop with no retry. Earlier Results/receipts stay immutable.
Complete durable source/build/sample evidence and writer release automatically
admit the declared independent read-only deep Verifier; no Runtime/Unity/ZT
or repository publication scope is added.

Next actor: resdb.coder.deep.
Next action: apply the single artifact write-cap fix, run the bounded chain,
append a stable Result and release writer ownership.

## Immutable Coder Result - evidence-repair terminal - 2026-10-13

Role/profile: `resdb.coder.deep`, GPT-6.1-sol/high. The single authorized
`task091-evidence-repair-20261013` chain is consumed. Functional verdict: PASS
for the frozen generated acceptance. Evidence status: COMPLETE for this chain.
Generated storage/combined benefit was observed; SQL reuse alone did not show
a consistent candidate-wall benefit. Production adoption and real-project
<=600-second acceptance remain separate, unrun gates. Sole writer is released
after this append; no implementation edit follows execution. Coder did not
dispatch Verifier. Earlier failed/partial Results remain immutable.

### Exact evidence repair and executed commands

Only implementation delta:
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1:158`,
in `Publish-CandidateWriteCostArtifact`, now calls
`Write-ValidationAtomicJson -Path $path -Value $record -MaximumBytes 262144`.
The existing staging admission is still262144 bytes; the shared helper default
is still32768 bytes. All source/build/sample/canonical, containment/ownership,
atomic-write and durable-flush checks are unchanged. Production code, fixtures,
sample design and previous Results/receipts are unchanged. This append is the
only documentation edit in this grant; unrelated historical dirty/protected
state was preserved.

Before execution, `[System.Management.Automation.Language.Parser]::ParseFile`
parsed the edited script: exit0, zero parse errors. Exactly one acceptance
command executed, with no retry or extra repair/build/test:

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-write-cost -RunId task091-evidence-repair-20261013 -HardTimeoutSeconds 600`

Wrapper exit0, validation child exit0; receipt status=success,
original_error=none, elapsed80727ms (80.727s), hard600s. Locked Release Harness
and Production dependency graph builds PASS, both0 warnings/0 errors; build
output elapsed16.30s and20.80s. All Harness/Production graph-output assertions
passed. Existing pinned SDK10.0.300/runtime10.0.8 and safe wrappers were reused;
DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false remains forced. Source and lock checks
passed before launch and after child completion. No external process kills or
persistent SDK/environment/PATH registration were performed.

### Executed functional acceptance

Primary8/8 PASS, unchanged Candidate Cost adjacent11/11 PASS, declared
ABBA/ACCA/ADDA samples12/12 PASS. The chain returns nonzero on the first primary
or adjacent failure and cannot reach Comparison unless all19 passed; child and
wrapper both returned0. Primary PASS markers and publication observations were
also present in the returned console output.

- Explicit storage/default case: fresh explicit Full candidate reads DELETE/OFF;
  standalone, scoped default and preserved v2 incremental remain DELETE/FULL;
  invalid standalone/baseline fast admission is rejected.
- Nullable/canonical case: A/B/C/D preserve alternating optional values and
  SQL NULL across attempts/transactions, exact identities/Facts/Evidence/edges
  and coverage, zero provisional Facts, valid_complete and canonical equality.
- Isolation: duplicate INSERT retains SQLite-constraint failure and whole
  transaction rollback; failed/cancelled sources contribute zero provisional
  Facts/Evidence; later healthy transaction succeeds. Failed rollback invalidates
  the candidate rather than permitting reuse/publication.
- Healthy publication: writer closed before durable copy and final DB complete;
  active generation converged, with2 assets,1 Evidence and1 edge, no required
  WAL/journal sidecar. Existing durable-copy/manifest/validation/pointer sequence
  is exercised without production publisher/gate changes.
- Pre-switch AfterActivePointerTempWrite injection: failed/source_epoch_worker_failure,
  prior active generation preserved, writer closed before copy. Post-switch
  injection: failed/write_cost_post_switch_injected, newly active generation
  preserved with recovery required, writer closed. Pre-publication cancellation
  preserves prior active and does not claim success.
- Adjacent11 retain mixed routes, partial failure/cancellation counters,
  pre-session unavailable metrics, digest/canonical/size rejection, nested timing
  meanings, enabled/disabled comparison, optional/malformed/containment Editor
  receipt handling and immutable terminal/timing boundaries.

Generated failure injection is software ordering/error-handling evidence;
physical host power-loss durability is not accepted by these fixtures.

### Complete generated comparison

A=DELETE/FULL original SQL; B=DELETE/OFF original SQL;
C=DELETE/FULL reused SQL; D=DELETE/OFF reused SQL. Effective observed values are
journal_mode=delete, synchronous=2 for A/C and0 for B/D; original_sql=true for
A/B andfalse for C/D. Mode sequence is exactly A B B A A C C A A D D A.
All12 use fresh owned candidates, immutable512 ordinary YAML +64 identity-only
generated sources, unchanged parser/queue/writer/grouping/diagnostic controls,
and disabled producer batching (grouped=false, producer.enabled=false).

Every sample matches this run's canonical SHA256
`e589b3079ec647f4d3dba4fd92f9ed80e6e490d39292be8eb1b3c7788b1a9eb9`:
576 assets,512 edges,512 Evidence,512 completed ordinary attempts,64 identity
routes,512 ordinary routes,zero provisional Facts and valid_complete. This is
the new attributable generated-source run; the canonical value is not substituted
from or required to equal a different attempt's generated source identities.

Values below are from the retained complete JSON, rounded to3 decimals for ms;
the artifact retains exact integer microseconds/bytes and all other diagnostics.

| Ordinal | Mode | Candidate ms | Writer ms | Commit ms | Transactions/commits | CPU ms | Allocated bytes | GC0/1/2 | Process WS peak / observed private peak bytes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 01 | A | 2943.343 | 2243.042 | 1258.912 | 382/382 | 3187.500 | 556049200 | 110/110/110 | 82456576 / 30666752 |
| 02 | B | 2153.352 | 1482.705 | 201.896 | 652/652 | 3062.500 | 556146472 | 110/110/110 | 91185152 / 38039552 |
| 03 | B | 1919.951 | 1309.279 | 209.728 | 571/571 | 2843.750 | 555505608 | 109/109/109 | 96108544 / 40452096 |
| 04 | A | 2393.706 | 1926.016 | 1143.466 | 360/360 | 3109.375 | 554983056 | 109/109/109 | 99151872 / 41455616 |
| 05 | A | 2200.698 | 1792.465 | 1092.728 | 354/354 | 1828.125 | 554872520 | 110/110/110 | 103559168 / 46104576 |
| 06 | C | 2157.941 | 1749.784 | 1097.607 | 358/358 | 1875.000 | 553401072 | 110/110/110 | 104460288 / 50282496 |
| 07 | C | 2249.969 | 1802.688 | 1056.716 | 352/352 | 1796.875 | 553374640 | 105/105/105 | 104460288 / 41558016 |
| 08 | A | 2233.918 | 1771.869 | 1065.444 | 355/355 | 1781.250 | 554891520 | 110/110/110 | 104460288 / 39702528 |
| 09 | A | 2116.500 | 1727.378 | 1075.385 | 354/354 | 1656.250 | 554875648 | 109/109/109 | 104460288 / 43159552 |
| 10 | D | 1453.332 | 990.070 | 151.858 | 479/479 | 1765.625 | 553419952 | 109/107/106 | 104460288 / 38199296 |
| 11 | D | 1494.352 | 1054.675 | 184.534 | 477/477 | 1781.250 | 553540592 | 107/104/101 | 104460288 / 41271296 |
| 12 | A | 2221.715 | 1736.112 | 1038.216 | 359/359 | 1828.125 | 555060856 | 105/101/99 | 104460288 / 41095168 |

For additional attribution, candidate observer envelope and transaction timings
remain separate from the recorded candidate-inclusive metric:

| Ordinal | End-to-end ms | Transaction ms | Candidate observer envelope ms |
| --- | --- | --- | --- |
| 01 | 3328.688 | 97.007 | 2329.226 |
| 02 | 2601.302 | 68.977 | 1644.337 |
| 03 | 2254.058 | 56.457 | 1475.505 |
| 04 | 2703.366 | 71.751 | 1965.161 |
| 05 | 2595.442 | 53.881 | 1819.020 |
| 06 | 2514.128 | 60.047 | 1777.785 |
| 07 | 2570.034 | 84.718 | 1849.750 |
| 08 | 2567.949 | 93.661 | 1798.351 |
| 09 | 2437.257 | 46.819 | 1745.050 |
| 10 | 1803.950 | 48.899 | 1084.421 |
| 11 | 1857.095 | 38.973 | 1148.581 |
| 12 | 2593.511 | 33.199 | 1759.998 |

Pair-local arithmetic means use each quartet's flanking A controls, without
pooling all six As or comparing B directly with D across different quartets:

| Pair | A mean candidate ms | Variant mean candidate ms | Observed reduction | A/variant | A mean commit ms | Variant mean commit ms |
| --- | --- | --- | --- | --- | --- | --- |
| ABBA (01-04) | 2668.525 | 2036.652 | 23.679% | 1.310 | 1201.189 | 205.812 |
| ACCA (05-08) | 2217.308 | 2203.955 | 0.602% | 1.006 | 1079.086 | 1077.162 |
| ADDA (09-12) | 2169.108 | 1473.842 | 32.053% | 1.472 | 1056.801 | 168.196 |

Both B samples are below both local A controls, and both D samples are below
both local A controls: this small generated run demonstrates lower measured
candidate time for OFF storage and for the combined OFF/reuse variant. ACCA
overlaps: C06 is below the two As while C07 is above both;0.602% mean movement
does not demonstrate a consistent SQL-reuse wall-time benefit. Mean allocations
for ACCA fall from554882020 to553387856 bytes (1494164 bytes, about0.269%);
allocation reduction alone is not speedup evidence. Distinct transaction/commit
counts emerge from unchanged scheduling/grouping, not a new batching limit.
ABBA's first A is materially slower than its last A, so warmup/time drift and
two samples per variant limit effect-size/generalization confidence. Do not
attribute the ADDA-vs-ABBA difference to an interaction or additive reuse gain.

Candidate/writer/commit/provider metrics overlap or nest and must not be added.
CPU/allocation/GC are process-wide deltas over the observation interval, not
exclusive wall partitions or operation-only cost. Process WS peak is a
process-lifetime high-water measure; sampled private peak can miss transients.
Worker resource fields are available for all12, with these limitations.
Writer dequeue/start/finish, transaction/commit and drain interval timestamps
remain unavailable; aggregate timings/counts are retained without causal
critical-path attribution. No separate instrumentation/overhead experiment was
added. The generated benefit is limited to this workload and does not prove
real/private Dataset throughput, production adoption, or a real <=600s rebuild.

### Stable source, durable bindings and cleanup

Execution source digest, terminal read-only recheck, receipt and artifact agree:
`65d29672b89185b2c2ea92a9f11bcdaad6d180c241a58be9e69b70305f496862`.
Edited wrapper SHA256 is
`9f1aaeea897d9eea1fcaa64d53328b665297b2ae4cd8905472246efa34cf236e`
(previously133b2aba83d2a4c3c422411af3e8227c72f5e708cd2cc10205c3478d41865e71).
All nine other implementation/fixture hashes were read-only rechecked unchanged
from the prior v2 fixture snapshot; CandidateWriteCostContractTests.cs remains
`23c85e1873dc7e51c6fb0d4c8e4f8f759a5d5af20619bbc46b7961a9d4885d02`.
Shared ValidationWorkspace.Common.ps1 before/after SHA256 is
`c4fa369b2abe6b7edb9624b498099456bbda0653774d76636e3fd97d70dc0924`.

The artifact retains independently computed pre-launch build hashes, validated
against this wrapper's build environment before atomic durable evidence write:

- Harness UnityResDB.ProjectService.Poc.dll:
  `95dd011fa5da66f85b0c26c59515902dee1ae46c32c2c5b176aab6b34f611e23`.
- Production UnityResDB.Sidecar.exe:
  `6d5b7088ad69709013151f10cce725767990efa767a82f2fb4e0a359ae6e02db`.
- repository_identity:
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.

Owned build binaries were cleaned by the wrapper after recording their hashes;
the surviving evidence provides bindings rather than retained executable files.
Complete new evidence root:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task091-evidence-repair-20261013/`.

| Evidence | Bytes | SHA256 |
| --- | --- | --- |
| candidate-write-cost.json | 65809 | b3c4705c851b7bdd158785feaddd040c0ff1d89363ecb26354cbc8bc86d93866 |
| result.json | 9182 | cd9e1b502e6f94beb701547c515dbc4f8c2072438ad61780f08be4331b6e336c |

The report exceeds the unchanged shared32768-byte default while staying below
the artifact-local262144-byte cap. Its status=complete, partial_reason=none,
expected/completed_sample_count=12, all12 source/build-bound rows retained.
Receipt binds the exact artifact hash, completed_samples=12 and terminal phase
completed. Receipt cleanup_outcome=removed, cleanup_error=none and retained
persistent_environment=unchanged. The exact owned run root
`.codex-artifacts/unityresdb-validation/runs/project-service/task091-evidence-repair-20261013`
was read-only verified absent. No extra cleanup or external process termination.
Removed owned generated sources/candidates/logs/build outputs are rebuildable;
the immutable comparison JSON/receipt survived that cleanup.

Previous four receipts were read-only hashed before and after and remain exact:
initial9a9ef8cea9856793a02ab593ace6487cca79f219c044bdb415fae391a0a3ac2b;
corrective75667696d987807208c3bcca4c9e51fa1960a5220bd6b68a11fa3b1fda280a82;
fixture-repair13c54c52708028abb27c1d2703ecef8fd60413ff6eee43b4db003642540ac7ec;
v2-fixture-repairb096b2aa1c63c47696d124b2d2b519939957a8bae8f1b22764386b772dad0cdb.
The historical card prefix was unchanged before append:52118 bytes, SHA256
`febf337c4aaa3ad171f9f99e2d02436cb88d3e67615a5b3339299b8043f89f57`.
Earlier missing evidence was not reconstructed, replaced or retroactively passed.

NOT RUN: independent Verifier (parent's next declared gate), full regression,
private Dataset/Assets, Unity/MCP, FixtureProject operation, Runtime release/
install/activation, ZT Full Rebuild, real-project <=600s acceptance, physical
power-loss tests, persistent environment/PATH writes, external process kills,
AIServer Memory/Wiki, stage/commit/push. No dependencies/design changes.

Verifier admission: SATISFIED for the declared independent read-only deep
Verifier: stable implementation, full frozen chain PASS, complete attributable
durable artifact/receipt, successful cleanup/environment evidence, writer released.
Parent alone starts that role and transports its consolidated report; no rebuild,
performance rerun or broader audit is authorized. Acceptance and any later real
Runtime/ZT adoption authorization remain with User/Planner.
next_handoff: parent Planner -> resdb.verifier.deep, review frozen TASK-091
scope/evidence once without changing files or contacting Coder for immediate repair.

Completed: artifact-local cap aligned, script parsed, one full bounded chain
PASS, complete comparison/receipt preserved, stable immutable Result appended,
sole writer released.
Next actor: resdb.verifier.deep via parent Planner.
Next action: perform the declared read-only stable-snapshot verification.

## Immutable Verifier Result - 2026-10-13

Role/profile: `resdb.verifier.deep`, GPT-6.1-sol/high. Verdict: **PASS** for
the frozen TASK-091 acceptance; Findings: none. The review was read-only and
made no source, task-card, evidence, configuration or Git changes.

Evidence independently bound to card SHA256
`37550d65dc0fea07953bd3723c8e2a3dc50d251a43ec29bcce6c1d9d177787d2`, source
snapshot `65d29672b89185b2c2ea92a9f11bcdaad6d180c241a58be9e69b70305f496862`,
complete artifact `candidate-write-cost.json` (65809 bytes,
`b3c4705c851b7bdd158785feaddd040c0ff1d89363ecb26354cbc8bc86d93866`) and
receipt `result.json` (9182 bytes,
`cd9e1b502e6f94beb701547c515dbc4f8c2072438ad61780f08be4331b6e336c`). Receipt
status is success, original_error none, elapsed 80.727s; cleanup removed,
owned run absent and persistent environment unchanged.

Frozen results were verified as primary8/8, Candidate Cost adjacent11/11 and
comparison12/12. The explicit fresh Full candidate reaches production
SourceEpochProductionWorkerSession and SingleWriterFactAggregator, selects and
reads back DELETE/OFF, while standalone/default and baseline incremental paths
remain DELETE/FULL. Reusable provisional Fact SQL is writer/connection-owned,
rebinds the current transaction, assigns every nullable and non-null value
including SQL NULL, and is disposed with its owner. Rollback failure invalidates
the candidate; failed/cancelled contributions remain isolated and a later
healthy transaction succeeds.

The publication cases verified writer closure, complete final database, durable
copy/flush, manifest and generation validation, pre-switch preservation of the
prior active generation, post-switch preservation of the new generation with
recovery reason, and cancellation before publication. All twelve samples have
the same canonical result (`e589b3079ec647f4d3dba4fd92f9ed80e6e490d39292be8eb1b3c7788b1a9eb9`),
576 assets, 512 edges, 512 Evidence, 512 completed attempts, zero provisional
Facts and `valid_complete`; producer batching/grouping remain disabled.

Generated pair attribution: DELETE/OFF original SQL (B) reduced mean candidate
time 23.679%; DELETE/FULL reused SQL (C) changed 0.602% and showed no consistent
standalone SQL reuse benefit; combined DELETE/OFF plus reuse (D) reduced 32.053%.
Nested/concurrent measurements are not additive, and no real-project forecast
or production adoption conclusion follows.

Remaining limits are non-blocking and explicitly NOT RUN: real/private Dataset
or Assets, Unity/MCP, FixtureProject, Runtime release/install, ZT Full Rebuild,
real-project <=600s acceptance, full regression and physical power-loss tests.
This PASS establishes the generated candidate-write contract and evidence only;
TASK-090 remains the separate real-project acceptance gate.

Completed: TASK-091 frozen review PASS with no findings.
Next actor: User/Planner.
Next action: decide whether to persist/commit this completed task and whether
to authorize a separate Runtime/ZT operational acceptance.
