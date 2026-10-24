# TASK-129: Direct candidate summary construction

## Status

COMPLETE — 2026-10-19. Attempt3 passed the frozen functional gates and the
independent read-only review found no BLOCKER/P1/P2. Attempts 1 and 2 remain
immutable failed history; performance, Unity/ZT, real Full Rebuild and release
acceptance remain outside this task. Historical status follows:

BLOCKED — 2026-10-19. The authorized single executable attempt stopped at its first Harness assertion failure. No source repair or retry was performed. Original preparation follows:

PREPARED — 2026-10-19. Records the accepted next construction-path direction
after TASK-128 analysis. This preparation changes documentation only; no Coder,
Verifier, executable attempt or production implementation started.

- Parent task: `TASK-128`
- Current stage: implementation contract prepared for the next execution handoff.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: one bounded candidate-construction slice; sole-writer Coder
  followed by an independent read-only Verifier after stable completion.

## Objective

Make the ordinary Worker's candidate validation construct a production summary
and DegradationView directly from SQLite, without first constructing the complete
StagingDatabaseSnapshot. Keep detailed inspection explicitly available, canonical
hashing unchanged, and every existing publication verification in place.

Strategic constraint: TASK-128 decoupled consumption but still materializes full
rows, scans Assets/Attempts and allocates new compact records. TASK-126 identifies
evidence materialization as substantial generated work, while canonical evidence
hashing also remains material. This slice removes unnecessary construction on one
production path; it does not remove canonical hashing or establish a speedup.

## Scope

Under `Packages/com.rice.unity-resdb/Tools~/`:

- fact-aggregator-poc: `AggregatorDatabase.cs`, `SingleWriterFactAggregator.cs`,
  `ImmutableGenerationPublisher.cs`, and one dedicated summary/type file if useful.
- project-service-poc: `IndexWorkerRuntime.cs`; one Harness-only
  `DirectCandidateSummaryContractTests.cs`; scoped updates to
  `SummaryDegradationProjectionContractTests.cs` if needed for the shared factory;
  guarded selector/dispatch/exclusion wiring in `Program.cs`, project file and
  `scripts/Run-Contract-Tests.ps1` only as needed.
- This card and a concise `docs/ROADMAP.md` result.

### S1 — Direct construction and explicit result modes

- Introduce immutable candidate summary values for existing scalar metadata,
  counts, logical digest, observed database/WAL/journal sizes, integrity results
  and bounded coverage evidence. Carry the compact degradation view alongside.
- Read compact asset/attempt fields directly from the validated read connection;
  preserve ordering, multiplicity, cardinality/state cross-checks and all TASK-128
  factory rejection predicates. Share validation/ownership logic with the existing
  FromSnapshot adapter instead of creating two divergent admission contracts.
- Summary construction must not invoke full Inspect/FromSnapshot or construct
  StoredAssetState, StoredFileAttempt, StoredEvidence or StoredEdge collections.
  Read all rows required by the compact view; do not silently filter them to a
  degraded subset or weaken completeness proof.
- Reuse existing metadata, coverage, counter and canonical hash behavior. Summary
  collection reads and counts use one validated read connection. Preserve failure
  ordering/error semantics where applicable; record unavoidable differences.
- Aggregator result exposes Summary and Degradation explicitly. Existing detailed
  mode remains the default for unmigrated callers and retains its exact Database
  view. An absent detail is explicit and access must reject; no empty collections
  standing in for omitted detail and no lazy getter that silently runs full Inspect.
- The ordinary Worker explicitly selects summary mode. Fast/coordinator/incremental
  callers keep their existing detailed mode and API behavior in this slice.

### S2 — Ordinary Worker and publisher integration

- Worker applies the same degradation/RequireCompleteCandidate rules to the direct
  summary/view and reports the same terminal status. It does not use a detailed
  snapshot to recreate the compact projection.
- Publisher reads the original candidate comparison fields from Summary. Its
  candidate acceptance, copied-file, staging-directory, final-generation,
  old-active and query-entry checks continue to execute exactly as before.
  Their Inspect implementations and invocation counts remain unchanged.
- Preserve detailed public/internal inspection entry semantics and explicit test
  access. Do not introduce publication-proof caching or a new file-identity promise.
- Existing diagnostic stage names retain their meaning: omitted materialization
  is explicitly absent/marked as such, never reported as measured zero work.

## Constraints

- Keep canonical SQL, sort order, field sequence, null/numeric encoding, table
  labels and schema branching unchanged. SHA content traversal remains mandatory.
- Preserve SQLite schema, integrity/foreign-key checks, terminal/failure behavior,
  transactions, Writer, queue, storage settings and cancellation ownership.
- Protect ordinary scene-timeout admission, non-scene rejection, source drift,
  RequireCompleteCandidate and preservation of the previous active generation.
- No publisher inspection optimization, proof reuse, hash/materialization merge,
  indexing, pooling or concurrent/lazy database reads.
- Preserve dirty/untracked and historical evidence. No stage, commit, push,
  reset/clean, Unity, MCP, BatchMode, real project/ ZT access, package publication,
  installation or Full Rebuild acceptance.
- Tests depend on production implementation; Harness selectors/dependencies stay
  excluded from Production. No AIServer Memory/Wiki access.
- Sole-writer Coder; independent Verifier reviews a stable result only and returns
  findings once to User/Planner without contacting Coder or writing fixes.

## Non-goals

No migration of every route, bounded-size projection claim, whole-index speedup,
standalone CPU/allocation benchmark or performance adoption gate. Projection may
still grow with asset/attempt count. Source/build identity in diagnostics remains
provenance, not authority to trust a file or skip database validation.

## Acceptance Criteria

- [ ] Ordinary production candidate reaches publication through direct summary and
  compact projection, without detailed construction or FromSnapshot adaptation.
- [ ] Default detailed mode and explicit Inspect retain original rows, ordering,
  schema/coverage metadata, counts and canonical digest.
- [ ] Fixed SQLite content yields identical summary scalars and DegradationView
  through direct versus detailed adapters. Use a single read-only database for
  exact comparisons; do not require independently built files to have equal bytes.
- [ ] Focused coverage includes empty, repeated evidence/duplicate policy inputs,
  complete, stale/degraded, malformed/incomplete projection and coverage-summary
  boundaries. Summary-read compatibility covers v4/v5/v6/v7; no legacy writer is
  invented and no unsupported branch is silently skipped.
- [ ] A Harness-only observer or equivalent structural evidence proves production
  summary mode executes zero detailed materialization stages and still executes
  canonical hashing. Test source and branch selection, not timing thresholds.
- [ ] Existing detailed-versus-direct degradation rejection/error behavior remains
  covered; no missing projection is treated as empty/complete.
- [ ] New/replacement synthetic publication and source/copy tamper/cancellation
  checks preserve old active and original publisher verification stage counts.
- [ ] Harness/Production builds, focused fixtures, retained TASK-128 eleven-case
  compatibility checks and the named nine-case ordinary adjacent suite pass.
- [ ] Result separates removed work, remaining hash/publisher work and unmeasured
  benefit. A diagnostic snapshot or fewer constructors is not a speedup claim.

## Gate Classification

- Functional hard gates: direct-path structural evidence, exact summary/view/hash
  compatibility, detailed API behavior, fail-closed policy, unchanged publication
  checks and independent graph builds.
- External prerequisites: guarded local SDK and owned generated fixture storage.
- Evidence warnings: structural/generated correctness evidence; allocation and
  representative/end-to-end performance remain unmeasured.
- Functional verdict: `NOT_RUN`
- Evidence status: `DEFERRED`

## Verification

Planned Harness selector: `focused-direct-candidate-summary`; fresh RunId:
`task129-direct-candidate-summary`. Neither is implemented or run at preparation.

```powershell
& './Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1' -Selector focused-direct-candidate-summary -RunId task129-direct-candidate-summary -HardTimeoutSeconds 600
```

- One total 600-second executable attempt from guarded setup, restore and both
  serial graph builds through all checks. Children inherit the remaining deadline;
  no separate per-phase resets, unguarded SDK/version calls or hidden warmup runs.
- Focused entry includes new direct-summary checks and TASK-128's eleven primary
  checks; sole adjacent suite is existing
  `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused` (nine cases), run
  once. Reuse the primary-only entry of TASK-128 or factor its Harness runner to
  avoid accidentally running adjacent twice. No whole regression suite.
- First executable failure/timeout stops the attempt; no automatic retry, source
  fix followed by rerun, budget reset or new performance observations.
- Preserve source/build/corpus identities, original errors, raw logs, partial
  results and command ledger before owned cleanup; no overwritten prior receipts.
- Verifier checks frozen implementation/evidence only; no SDK/test reruns. User
  decides disposition of findings. Stop after original scoped gates are resolved.

## Result

Preparation complete. Source inspection confirms AggregatorRunResult currently
requires StagingDatabaseSnapshot and Publisher reads candidate.Database fields.
The task explicitly bounds that integration change while leaving Publisher's
fresh Inspect calls intact. No implementation, performance or execution evidence
exists for TASK-129 yet.

## Next

- Completed: direct-summary construction scope and acceptance prepared.
- Next actor: User/Planner.
- Next action: execution handoff for the frozen task, followed by serial Coder
  implementation/checks and stable-result independent read-only review.


## Coder implementation checkpoint — 2026-10-19

- Shared inspection core selects explicit Detailed/Summary construction. Summary
  reads compact asset/attempt fields directly, shares the projection admission
  factory, and preserves metadata, coverage, counts and canonical SQL/hash paths.
- Ordinary Worker alone requests Summary. Database access without details rejects;
  existing detailed constructor/with adapter remains available for existing callers.
- Publisher changes only the three candidate comparison-field reads to Summary;
  fresh candidate/copy/staging/final/old-active/query inspection stays intact.
- Summary diagnostics mark omitted InspectMicroseconds as null and expose separate
  SummaryMicroseconds/ResultMode. Detailed materialization stages are absent.
- Planned new Harness: twelve primary checks (one calls all eleven TASK-128
  primary checks), ordinary nine-case adjacent suite once, v4 fixture copied from
  existing read compatibility fixture without introducing a legacy writer.
- Executable attempt has not started at this checkpoint. No SDK/test invocation,
  Unity/MCP, real resources, package delivery or installation performed.


## Coder Result — 2026-10-19, attempt 1

- Execution: sole-writer `resdb.coder.standard`, native parent model/reasoning
  inheritance, no override. Runtime model identifier and numeric reasoning level
  are not independently observable here; do not infer them from the profile.
- RunId: `task129-direct-candidate-summary`; total runner elapsed **45.201 s** of
  the one authorized 600-second budget. First failure stopped this attempt; the
  unused time does not authorize a repair/retry.
- **Functional verdict: FAIL; Evidence status: PARTIAL / WARNING.** Stable failed
  Coder output is available for diagnosis; normal Verifier admission is not met.
- Independent Harness and Production restores/builds completed, each build with
  0 warnings and 0 errors. Harness selectors/tests and observer remain excluded
  from Production. SDK command ledger reports persistent environment unchanged;
  runner cleanup outcome is `removed` and raw logs/receipts remain in evidence.
- New primary: **7 PASS, 1 FAIL, 4 NOT_RUN** out of 12 planned checks. The first
  seven cover empty and repeated-evidence direct construction, exact same-file
  summary/view/hash equivalence, default detailed and explicit inspection, scene
  timeout, stale retained facts, v4 and v6 read compatibility. Canonical hashing
  remains executed; summary detailed-materialization stages are absent rather
  than zero-duration measurements.
- The eighth check completed legal v7 33-conflicted-path construction, exact
  summary/detail/view/digest comparisons and read-only coverage ownership checks,
  then failed in its deliberately corrupted coverage negative control. Do not
  report that combined check as PASS.
- Original failure: `System.IO.InvalidDataException: SQLite meta coverage evidence
  is invalid.` The new Harness at `DirectCandidateSummaryContractTests.cs:69`
  expects `AggregatorContractException` for a copied database with
  `paths_truncated=0`. Existing `RequireValidatedMetadata` rejects this corruption
  earlier with `InvalidDataException`, before the later coverage-check contract
  branch. Source inspection and stack evidence identify an incorrect Harness
  exception expectation; no production fix is justified by this failure.
- Not reached: later malformed/cardinality control, generated publication and
  exact Publisher inspection-count assertions, retained TASK-128 eleven-primary
  entry, and the ordinary nine-adjacent suite/production-Worker branch observer.
  These gates remain NOT_RUN, not inherited from old-task evidence.
- Implementation still selects direct Summary only on ordinary Worker, rejects
  absent detailed access, preserves default detailed construction and the existing
  detailed result constructor/with adapter. Publisher reads the original three
  candidate comparison fields from Summary; canonical SQL and Publisher fresh
  Inspect implementations/call sites were preserved. Ordinary end-to-end
  publication and invocation-count acceptance are not yet demonstrated.
- Removed work demonstrated only on the generated direct candidates: no four
  Stored* detailed collections. Compact asset/attempt records, schema/coverage/
  counters and all canonical hash traversal remain. Publisher detailed inspection
  work remains; allocations and representative/end-to-end benefit are unmeasured.
  No performance improvement, real Unity/ZT, package delivery or installation
  claim is made.

Evidence (repository-relative, original receipts retained):

- `.codex-artifacts/unityresdb-validation/evidence/project-service/task129-direct-candidate-summary/result.json`
- Same directory: `direct-candidate-summary.json`, `source-inputs.json`,
  `build-outputs.json`, `sdk-command-ledger.jsonl`, `build-and-suite-transcript.log`
  and `dotnet-1.log` through `dotnet-4.log`.
- Frozen failed implementation/evidence manifest:
  `.codex-artifacts/task129-stable-coder-20261019/stable-snapshot.json`.

Unavoidable adapter difference: summary construction intentionally does not
convert unused detailed columns into Stored* records. Those full-row conversion
checks still execute in the unchanged Publisher full Inspect before publication;
summary completeness uses the same compact row cardinality/state factory and
canonical traversal. No proof cache or publication trust boundary was introduced.

## Next — after attempt 1

- Completed: implementation and both graph builds; failed attempt preserved at
  first error, with partial direct-construction/compatibility evidence.
- Next actor: User/Planner.
- Next action: decide a narrow Harness repair of the coverage negative control's
  expected exception type/message, and separately authorize a fresh whole-attempt
  budget and RunId. Preserve this failed receipt and source snapshot. No automatic
  repair, rerun or Verifier dispatch is authorized by this Result.


## Attempt 2 authorization and narrow repair — 2026-10-19

User explicitly authorized only the coverage negative-control expectation repair
and one new complete frozen verification attempt. Attempt 1 Result, raw errors,
receipts and stable snapshot remain immutable and are not superseded as PASS.

- Sole writer: same Coder, native main-session model/reasoning inheritance, no
  override. No production implementation change is authorized for this repair.
- Repair: in `DirectCandidateSummaryContractTests.cs`, require the existing
  `InvalidDataException` and exact message `SQLite meta coverage evidence is
  invalid.` from both detailed and summary adapters for the deliberately
  corrupted coverage database. Keep the corruption and fail-closed assertion.
- New RunId: `task129-direct-candidate-summary-attempt2`.
- Selector: `focused-direct-candidate-summary`; new independent total budget:
  600 seconds, from guarded setup/restore through serial Harness/Production
  builds, twelve new primary, retained eleven TASK-128 primary and ordinary
  nine adjacent, once under the common absolute deadline.
- First executable failure/timeout stops the attempt; no automatic correction,
  retry, hidden probe, scope expansion or performance observations.
- On complete PASS, parent admits one independent read-only Verifier against the
  new stable result. On failure, preserve partial evidence and return to User/
  Planner without repairs or Verifier dispatch.

This authorization does not permit Unity/MCP, real ZT/resources, publication,
installation, staging, commit/push, dirty-state cleanup or AIServer Memory/Wiki.


## Coder Result — 2026-10-19, attempt 2

- Repair was limited to the three Harness coverage-expectation lines declared in
  the authorization. Production implementation is unchanged from attempt 1.
  The original failed attempt and snapshot remain intact.
- Same sole-writer Coder/native parent model and reasoning inheritance; no
  override. Exact runtime model identifier/numeric reasoning is not independently
  observable, and is not inferred from the profile.
- RunId: `task129-direct-candidate-summary-attempt2`; independent total runner
  elapsed **46.802 s** of its 600-second budget. No extra SDK/test run or retry.
- **Functional verdict: FAIL; Evidence status: PARTIAL / WARNING.** Normal
  Verifier admission is not met. Source is stable for User/Planner diagnosis.
- Harness and Production graphs independently restored/built successfully, each
  with 0 warnings and 0 errors. SDK ledger reports persistent environment
  unchanged; owned runner cleanup is `removed` and logs/receipts are retained.
- New primary: **11 PASS / 1 FAIL**, all 12 reached. Retained TASK-128 primary:
  **11/11 PASS**, with its adjacent entry disabled to avoid duplicate execution.
  Named ordinary adjacent suite: **9/9 PASS**, run once.
- Passing coverage includes empty/complete/repeated evidence, default detailed
  access, exact fixed-file summary/view/digest comparison, recorded scene timeout,
  stale retained facts, v4/v5/v6/v7 readers, legal 33-path bounded coverage and
  malformed coverage rejection, malformed projection/cardinality/state rejection,
  new/replacement generated publication, original Publisher inspection counts,
  query entry, source/copy tamper, cancellation and old-active preservation.
- First failure is the final `ordinary_worker_selects_direct_summary` primary:
  `System.InvalidOperationException: ordinary_adjacent_or_summary_branch_failed`.
  Its nine adjacent fixtures all passed, but `ordinary_summary_observations=0`.
  The new observer is `AsyncLocal` in the parent Harness; ordinary fixtures launch
  Workers through `IndexWorkerLauncher` into independent child processes. The
  callback cannot cross that process boundary. No production behavior regression
  is demonstrated by the missing callback; the required ordinary-Worker structural
  proof is nevertheless absent and the gate remains FAIL.
- Read-only source/evidence attribution: the ordinary graph fixture invokes
  `worker.Launcher.ExecuteAsync` (`IndexWorkerOrdinaryYamlSingleStreamContractTests.cs:237`);
  launcher process construction lives in `IndexWorkerRuntime.cs:234`.
  The parent Harness observer and zero-count assertion live in
  `DirectCandidateSummaryContractTests.cs:78` and `:87`. Existing child terminal
  results contain `Performance.Aggregator.ValidationBreakdown`; a future narrowly
  authorized Harness repair should obtain equivalent structural evidence across
  the process boundary rather than remove the gate or alter production behavior.
- Generated direct summary candidates still prove absent detailed construction
  and mandatory canonical hashing. Ordinary functional publication/degradation/
  RequireComplete/drift/regression cases pass, but their branch observation was
  not transported into the new receipt. No ordinary production-mode structural
  PASS, representative allocation saving or end-to-end speedup is claimed.
- First-failure stop honored. No automatic repair, replay, Unity/MCP, real ZT,
  publication/installation, staging, commit/push or AIServer access occurred.

Attempt 2 evidence:

- `.codex-artifacts/unityresdb-validation/evidence/project-service/task129-direct-candidate-summary-attempt2/result.json`
- Same directory: `direct-candidate-summary.json`,
  `summary-degradation-projection.json`, `source-inputs.json`, `build-outputs.json`,
  `sdk-command-ledger.jsonl`, `build-and-suite-transcript.log`, and the four SDK
  restore/build logs. This directory is independent of attempt 1.
- Frozen source/evidence manifest:
  `.codex-artifacts/task129-attempt2-stable-coder-20261019/stable-snapshot.json`.

## Next — after attempt 2

- Completed: authorized coverage-expectation repair, two successful graph builds,
  11 new primary, retained 11 TASK-128 primary, and ordinary 9 adjacent; the final
  cross-process branch-proof gate failed and its original evidence is preserved.
- Next actor: User/Planner.
- Next action: decide a narrow Harness-only repair providing ordinary child-
  process structural evidence and, separately, a new attempt/budget/RunId. Retain
  both failures. No production change, gate removal, retry or Verifier dispatch
  follows automatically from this Result.

## Planner diagnosis and proposed repair — after attempt 2

Bounded read-only diagnosis confirms a test-observation ownership mismatch:
`DirectCandidateSummaryContractTests` installs an AsyncLocal callback in the
parent process, while the ordinary graph fixture awaits a separate Worker via
`Launcher.ExecuteAsync`. The callback does not cross that boundary. This does
not establish a production failure, but it leaves the required ordinary-path
structural gate unproven. The two failed Results remain FAIL.

Proposed next slice, awaiting User authorization:

- Replace only the ordinary-path parent callback gate with evidence obtained
  from the actual child terminal result. If needed, allow a Harness-only result
  capture seam in `IndexWorkerOrdinaryYamlSingleStreamContractTests.cs`, in
  addition to the existing direct-summary Harness file. Preserve the default
  fixture behavior, all nine assertions and a single execution of that suite.
- Bind the observation to the actual ordinary fixture/request. Require Summary
  result mode, explicitly absent detailed inspection, a present summary stage,
  no detailed materialization stages and executed canonical hash stages. Missing
  or incomplete child evidence must fail; do not substitute timing thresholds,
  parent-only fixture evidence, skipped assertions or another Worker run.
- Keep production implementation unchanged. Preserve attempts 1 and 2, their
  source manifests, receipts and errors. Do not perform SDK/tests during diagnosis.
- Proposed fresh RunId: `task129-direct-candidate-summary-attempt3`, independent
  total 600-second budget for the same complete guarded restore/build/check chain,
  first executable failure/timeout stops without automatic repair/retry. Admit
  independent read-only Verifier only after complete stable PASS.

Completed: scoped read-only cause alignment and concrete repair proposal.
Next actor: User.
Next action: authorize or revise the Harness-only observation repair and the
fresh bounded attempt. No implementation or executable authorization is inferred
from this Planner note.

## Verifier Verdict — 2026-10-19, attempt 3

- Independent read-only review completed against the frozen attempt3 result;
  no BLOCKER, P1 or P2 findings. No files, tests, SDK commands or measurements
  were run by the Verifier, and no Coder was contacted.
- **Functional verdict: PASS. Evidence status: WARNING.**
- The stable manifest matches the seven implementation/evidence code files.
  `ReadCandidate` constructs only compact assets/attempts in Summary mode;
  Detailed mode alone creates the four Stored* collections. Canonical hashing
  still executes `reference_evidence_query` on the same validated read
  connection. Ordinary Worker is the only explicit Summary caller; other routes
  retain Detailed defaults. Omitted detail rejects explicitly. Publisher only
  changes candidate comparison fields to Summary; all fresh candidate/copy,
  staging, final, old-active and query Inspect checks remain.
- Frozen evidence supports new primary **12/12**, retained TASK-128 primary
  **11/11**, ordinary adjacent **9/9**, both graphs 0 warnings/errors, and
  48.705 seconds of the 600-second attempt. Child terminal receipts prove
  Summary, DetailedInspectionAbsent, SummaryStagePresent,
  DetailedMaterializationAbsent and CanonicalHashExecuted. v4/v5/v6/v7,
  malformed/coverage, publication tamper/cancel/old-active checks passed.
- Provenance warning: the stable manifest's task-card and ROADMAP hashes differ
  from the current worktree because those documents were appended after the
  execution snapshot. Implementation and evidence hashes match; no repair is
  required for this review.
- Performance allocation, representative end-to-end speedup, Unity/ZT, real
  Full Rebuild and release/package acceptance remain unmeasured and unrun.

Completed: TASK-129 implementation, bounded verification and independent review.
Next actor: User/Planner.
Next action: record disposition; any performance or real-project acceptance is a
separate task and requires its own scope and authorization.


## Attempt 3 authorization — 2026-10-19

User authorized the Harness-only cross-process structural-evidence repair and
one fresh complete attempt. Attempts 1 and 2, their errors and stable snapshots
remain immutable.

- Repair is limited to a Harness-only result evidence seam: the successful
  ordinary child Worker terminal result carries Summary mode, absent detailed
  Inspect, present summary stage, no materialization stages and completed
  canonical-hash evidence. The parent captures this actual child receipt after
  `Launcher.ExecuteAsync`; missing or incomplete evidence fails the gate.
- The nine ordinary assertions remain and execute once. Parent AsyncLocal is no
  longer the sole structural proof. Production behavior and publication checks
  are unchanged; the result field and callback are excluded from Production.
- RunId: `task129-direct-candidate-summary-attempt3`; selector
  `focused-direct-candidate-summary`; independent absolute 600-second budget
  covers guarded setup/restore, serial Harness/Production builds, 12 new primary,
  TASK-128's 11 primary and ordinary 9 adjacent.
- First executable failure/timeout stops immediately. No retry, extra probe,
  Unity/MCP/real ZT, publication/installation, stage/commit/push or Memory/Wiki.
- Only a complete stable PASS admits the independent read-only Verifier.


## Coder Result — 2026-10-19, attempt 3

- Authorized repair was Harness-only and added a child terminal result evidence
  seam. Production behavior and publication logic remain unchanged; the new
  evidence property/capture seam is excluded from the Production graph.
- RunId `task129-direct-candidate-summary-attempt3`; one complete executable
  attempt elapsed **48.705 s / 600 s**. No retry or extra probe was run.
- Harness and Production restores/builds: **0 warnings, 0 errors**. Persistent
  environment remained unchanged; owned runner cleanup was `removed`.
- **Functional verdict: PASS; Evidence status: WARNING.** New primary **12/12**;
  retained TASK-128 primary **11/11**; ordinary adjacent **9/9** once. The
  independent Verifier is now admitted against the frozen snapshot.
- Cross-process evidence came from the actual child Worker terminal result,
  not parent AsyncLocal state: `ResultMode=summary`, `DetailedInspectionAbsent`,
  `SummaryStagePresent`, `DetailedMaterializationAbsent`, and
  `CanonicalHashExecuted` all passed; the completed stage set included
  `validation.summary.logical_hash.reference_evidence_query`. Missing or
  incomplete evidence would fail the gate.
- All prior direct construction, v4/v5/v6/v7 compatibility, coverage and
  malformed fail-closed checks, detailed/default compatibility, publisher exact
  inspection counts, tamper/cancellation/old-active preservation, TASK-128
  primary and ordinary functional assertions passed.
- Evidence remains generated correctness/structure evidence. No allocation,
  representative end-to-end performance, Unity/ZT, release, package or install
  acceptance claim is made.

Attempt 3 evidence:

- `.codex-artifacts/unityresdb-validation/evidence/project-service/task129-direct-candidate-summary-attempt3/result.json`
- Same directory: `direct-candidate-summary.json`,
  `summary-degradation-projection.json`, `source-inputs.json`, `build-outputs.json`,
  `sdk-command-ledger.jsonl`, `build-and-suite-transcript.log`, and four SDK logs.
- Stable Coder manifest:
  `.codex-artifacts/task129-attempt3-stable-coder-20261019/stable-snapshot.json`
  (SHA256 `83b30246d4c7f4783c8ba0dbcd40d2e99e86552fbfafc46ab8b9f55b3151cf3e`).
- Source snapshot SHA256: `e19350452ebe028b17abe1115225fb9239e5789c8c0bed37d5099f9bf4b964e6`.
  Harness build SHA256: `7ebd656fef5a6160d101c5ab3c5e6b4dd8d9d6f685b9cfd9b621602715c67fef`.
  Production build SHA256: `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.

## Next — after attempt 3

- Completed: full authorized implementation and frozen acceptance evidence with
  cross-process structural proof. Attempts 1 and 2 remain immutable historical
  FAIL results; attempt 3 is the stable PASS.
- Next actor: independent read-only Verifier.
- Next action: review the frozen attempt-3 implementation/evidence once, limited
  to TASK-129 acceptance and immediate regression; no Coder changes or test rerun.
