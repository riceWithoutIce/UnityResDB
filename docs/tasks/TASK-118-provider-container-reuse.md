# TASK-118: Provider session container reuse

## Status

VALIDATION AND REPAIR REVIEW COMPLETE — Attempt2 Functional PASS / Evidence
WARNING. Original F1/F2 are CLOSED; no new finding. Route2/combined retention and
historical evidence limitations remain User/Planner decisions. Original stopped
attempt and its historical evidence limitations remain recorded below.
Independent stopped-snapshot review completed; F1/F2 and evidence gaps below
remain open. No route2 optimization acceptance or source failure is claimed.

Attempt2 IN PROGRESS — User authorized the consolidated corrective chain on
2026-10-19 ("授权"). Original stopped Result/Verdict and evidence limits remain
unchanged; the amendment below defines the only resumed scope.

- Parent task: `none`; follows TASK-117's reviewed Route1 candidate.
- Governing contract: `docs/contracts/fast-full-rebuild-v2.md`, sections5.4/5.5,
  and Route2 lifecycle alignment in `docs/ROADMAP.md`.
- Current grant covers the declared implementation, bounded self-checks and
  independent stable-result review. TASK-117 retention remains pending; this
  task does not automatically accept the combined optimization or delivery.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model/reasoning: native main-session inheritance at dispatch, no override.
  Registered model `gpt-6.1-sol`; disclose unavailable actual runtime metadata.
- Selection reason: reusable work-state ownership, callback ordering and failure
  lifetimes. One sole writer, then one read-only stable-result reviewer. Neither
  role delegates further; Parent waits while Coder owns task writes.

## Objective

Strategic direction: reduce repeated per-resource work before pursuing higher
concurrency. Route1 removes independent reference wrappers but increases ordinary
Mapping allocation; Route2 reuses remaining work frames within the parse session.

Source evidence: Consumer currently creates a Mapping/Sequence frame at every
entry and stops needing it after normal pop/path restoration. Provider creates a
new Consumer per Execute, which may traverse multiple documents. Outputs own
independent immutable data. Hypothesis: reuse by type reduces creation toward
peak simultaneous frames of each type instead of cumulative node count. Free-list
allocation, reset writes, retained high-water capacity and initial frames remain;
net allocation and CPU/GC/wall benefit are unproved. Generated comparison measures
incremental Route2 allocation only, not representative combined-route performance.

## Scope

- Production: only `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlReferenceEventConsumer.cs`.
- Keep active stack. Add Consumer-owned, type-specific idle storage for Mapping
  and Sequence frames, growing on demand. Acquire/reset using current entry data;
  normal return clears reference fields and resets transient state. No preallocation
  proportional to node count, hard depth limit, shared pool or framework.
- Harness: one conditional `ProviderContainerReuseContractTests.cs` under Project
  Service; minimally expose/reuse existing TASK-117 semantic methods and structural
  metadata comparator. Freeze all shared-helper changes before baseline. Existing
  selectors retain behavior; do not rewrite TASK-117 reports or acceptance.
- Minimal Program/project/Run-Contract-Tests/Common selector and phase wiring.
  Owned ignored scripts, task-start bytes, source/build archives, receipts and
  ledger under `.codex-artifacts/task118-development/` and owned validation root.
  Coder appends Result; Parent alone appends ROADMAP/returned review after stops.

## Constraints

- Mapping normal exit: analyze/output -> scalar accounting -> active pop -> path
  restore -> clear/return. Sequence return follows existing pop/path work. Never
  reset/return a frame while a callback or path restoration still needs it.
- Clear scalar text, PendingKey and RelationFieldName references at idle return.
  Reset PendingReferenceKey, ReferenceKeys, unknown/complex flags, ScalarCount and
  NextIndex; initialize parent path, root flag, start/selected positions on entry.
  Do not reset Consumer cumulative counters or peaks. No stale parent/sibling/
  document state and no simultaneous reuse of an active frame.
- Preserve exact syntax/reference validation, fileID/type/GUID failure precedence,
  positions/paths/relations/diagnostics, malformed-event handling and callback
  propagation. Parsing failure/cancellation ends this Consumer; no finally-based
  active return, error masking, continuation or cross-resource Consumer reuse.
- Frames own only transient work. Facts/Evidence/Diagnostics/batches and their
  document identities stay independently immutable. Existing path-list removal
  and normal document state transitions remain; no whole-document cache.
- Preserve task-start dirty/untracked/protected/Fixture/config state, TASK-117
  current production and old evidence except the declared Consumer delta. No
  reset/checkout/staging/commit/push, Unity/MCP/BatchMode, private Assets/SQL,
  AIServer Memory/Wiki, delivery/install/index operations or process termination.
- Existing guarded SDK runner only: process-scoped global-tools PATH/certificate/
  telemetry prevention, isolated CLI/cache/temp, persistent User/Machine before/
  after comparison and process restoration, including failures. No dependency,
  download, persistent environment or machine configuration changes.

## Non-goals

Syntax-parser Mapping/HashSet reuse, Normalizer redesign, Route1 rework, global
pool, buffer/codec/batch/Writer/concurrency changes, profiling and representative
performance or delivery. No TASK-114/115/116/117 performance selector reruns.

## Acceptance Criteria

- [ ] Typed idle frames are session-owned, cleared on return, fully initialized
  on reuse and never shared between active nodes/Consumer instances.
- [ ] Repeated same-depth siblings reuse identities; observed creations match
  per-type peak active needs in the focused traces, not cumulative node count.
- [ ] Exact outputs/counters, callbacks/errors/cancellation and path restoration
  remain valid across sibling/type/depth/document transitions; emitted outputs
  remain stable after reuse. Idle frames retain no previous node strings.
- [ ] Twelve focused primary groups and one nine-case adjacent suite pass;
  affected real Harness/Production builds have zero warnings/errors.
- [ ] One fixed24-cell comparison binds equal work, full outputs, runtime and
  corpus; report tiny overhead plus ordinary/sparse/dense incremental net costs.
- [ ] Stable stopped Result binds changed source/build/raw inventory, budget and
  environment/protected-state receipts for independent bounded review.

## Gate Classification

- Functional hard gates: stale/shared work state, changed outputs/counters/error
  behavior, mutable escape, retained idle references or failing scoped tests.
- Evidence warnings: net allocation increases/insufficient reduction, mismatch
  or incomplete cells. Report each shape independently. Functional PASS alone
  does not accept allocation tradeoffs or establish speedup.
- Retention: User/Planner decides after review from actual deltas, small-input
  overhead and complexity. No automatic tuning, rollback of unrelated state,
  combined-route acceptance or new run. Historical TASK-117 remains unchanged.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Add existing runner selector `focused-provider-container-reuse`, with explicit
  `-ProviderContainerReusePhase CollectBaseline|Accept`. Run once per phase with
  distinct task118 run IDs, remaining `-HardTimeoutSeconds` and no `all` selector.
  Record expanded exact commands/source/build identities in Result.
- New task cumulative SDK/build/test allowance600seconds, expected below ten
  minutes, including setup failures. Routine compile/wiring/pre-sampling setup
  repairs are allowed before frozen acceptance; preserve original errors and
  charge all commands. This does not permit repeated collected cells, altered
  fixtures or a second frozen Accept after failure. Stop for semantic/scope
  conflict or budget exhaustion. A complete/rejected/inconclusive run is not
  repeated to obtain a preferred outcome.
- Finish Harness and all minimal shared-helper changes before baseline; capture
  task-start Consumer bytes, verify production unchanged, freeze comparison code/
  fixtures and archive baseline sources/builds. Then change Consumer only; freeze
  must match candidate. No source swapping/staging needed for this serial pair.
  Review actual declared ancillary build inputs when archiving; do not repeat the
  earlier license-copy omission. Preserve all old evidence files.
- Corpus: reuse the exact TASK-117 ordinary/sparse/dense YAML construction and
  independent expected output shape (256 siblings;0/8/256 triple-member references,
  six orders), without invoking its performance selector. Add tiny YAML equal to
  its header plus `  value: 7\n` (two mappings, no references). Keep SourceGuid,
  SourcePath, AttemptId and batch limits identical to those constructors for all
  four shapes. Freeze UTF-8 bytes/hashes before baseline, verify TASK-117 three
  corpus hashes match preserved reports, and keep both phases identical.
- Actual synchronous Provider.Execute boundary, same reader/provider/output
  collectors and options per parse; summaries/diagnostic events disabled. Two
  warmups per shape; three rounds in tiny/ordinary/sparse/dense order, eight parses
  per cell:12 per phase,24 total. Same-thread allocation with thread identity
  check; construct inputs before and compare/hash/report complete outputs and all
  counters outside measurement. Record elapsed ticks descriptively only. No forced
  GC, asynchronous sink, tuning, trace, adaptive duration or CPU/GC/wall threshold.
- Primary groups in Accept (12): reuse Golden, Dense, Diagnostics, Coordinates,
  DiagnosticEvents, Failures(false), Failures(true) (7); add sibling reset/idle
  reference clearing/identity reuse (8), alternating nested Mapping/Sequence and
  index/path restoration (9), cross-document type/root/position reset with stable
  retained outputs (10), callback sentinel propagation at Fact and Diagnostic
  sinks (11), and independent Consumers plus depth32-to-shallow reuse and per-type
  high-water identity counts (12). Direct Consumer traces may inspect frames via
  Harness-only read-only inspection outside timed Provider runs; no new production
  per-event instrumentation. Keep original default/validation contracts intact.
- Reuse the repaired structural environment comparator and its12 direct cases
  in both phases. True changed/missing/extra metadata stays rejected; whitespace/
  property order cannot fail identity checks. Primary receipt closes before
  allocation/adjacent failures can obscure passed groups. Save every raw cell.
- One adjacent suite: `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`
  (nine cases). No aggregate Reduction/full contracts/old timing matrices. Frozen
  Accept stops on first required failure with partial evidence preserved.
- Report absolute bytes/parse, medians/ranges and per-shape delta for the new pair.
  Include first-use/per-parse idle storage costs; this is no cross-parse warmed
  pool. Do not subtract historical cross-run deltas to assert an accepted combined
  result, infer retained heap size from allocated bytes or extrapolate to ZT.
- Stable admission: stopped sole writer, source/build/helper/corpus and raw hashes,
  every command/error/exit/time, baseline/candidate outputs/counters and tradeoffs,
  task-start/final protected-state/environment receipts. Verifier read-only checks
  changed lifecycle/reset boundaries and declared evidence without SDK/test/
  benchmark reruns. Findings once to User/Planner; repair re-review only original
  findings plus immediate regressions. Stop after agreed gates and findings close.

## Result

### Coder stopped result — 2026-10-19

- Functional verdict: `BLOCKED`; Evidence status: `PARTIAL`.
- Model/reasoning: native main-session inheritance, no override; registration
  `gpt-6.1-sol`, actual runtime model/reasoning metadata unavailable.
- Current production Consumer equals task-start Route1 bytes, SHA256
  `e015f9dc628ba6e9866d056a847c3a511ef74a1b85dc2524ea1818a8d1bd5f7d`.
  Prepared reuse candidate exists only in owned ignored `candidate-consumer.cs`;
  it was initially edited before baseline, then immediately restored against a
  verified TASK117 final archive before any SDK/build/sample. No candidate or
  frozen Accept was executed. Production reuse is not implemented/accepted.
- New selector/phase/build archive wiring and new conditional Harness source
  remain. TASK117 comparator methods changed only private-to-internal access.
  Five new methods do not satisfy the declared identity, idle-clear, alternating
  index, cross-document ownership, both callback sentinels and depth32 peak
  coverage. Completing these after collection changes the frozen helper, so
  Coder stops rather than treating minimal checks as acceptance coverage.
- Initial pre-sampling build failed with five CS0103 missing method errors,
  followed by a NoClobber setup failure. Stub-level methods were added before
  successful baseline collection; no cell had been collected in failed attempts.
  Both successful baseline Harness/Production graphs: zero warnings/errors.
- Baseline completed 12 cells (four shapes, three rounds, eight parses/cell),
  12 comparator cases, full output/counter equality against independent expected
  data. Three existing corpus hashes match TASK117. New 12 primary groups and
  nine adjacent cases remain NOT_RUN; candidate half of 24-cell pair NOT_RUN.
- Commands: owned `run-phase.ps1 -Phase CollectBaseline` invoked the declared
  selector/phase, RunId `task118-baseline`, HardTimeoutSeconds600/578/577 for
  the two failed setup commands and successful collected command respectively.
  Exact expanded commands, elapsed/error/exit/environment records in
  `commands.jsonl`; per-SDK records in `CollectBaseline-sdk.jsonl`.
- Guarded commands charged65.7640828seconds/600. One erroneous raw
  `dotnet --version` probe outside the guard cost0.3781516seconds, so known
  cumulative SDK/build/test usage66.1422344seconds. No persistent before/after
  proof exists for that raw probe. Guarded commands show unchanged persistent
  environment and restored process environment; this does not repair the gap.
- Preservation violation: task118 failed pre-sampling evidence/run directories
  were deleted to clear NoClobber, and same-phase transcript was overwritten.
  Commands/SDK ledgers and tool conversation retain partial failure evidence;
  original failed transcripts/results are unavailable. Earlier TASK117 evidence
  and protected/Fixture/config files were hash-compared unchanged. This result
  does not claim complete immutable failure preservation.
- Successful baseline build outputs archived (167 files), raw successful evidence
  inventoried (nine files), final source/ancillary inventory archived (382 files).
  Ancillary licenses were archived after baseline, not in a prior freeze receipt;
  complete prospective freeze admission therefore remains unmet.
- Stable artifacts under `.codex-artifacts/task118-development/`:
  `stable-snapshot.json`, `preservation-receipt.json`, `task-owned-changes.json`,
  `final-source-inputs.json`, `build-inventory.json`, `raw-evidence-inventory.json`,
  `corpus-receipt.json`, `commands.jsonl`; successful raw report under owned
  validation `evidence/project-service/task118-baseline/`.
- No allocation delta, combined-route acceptance, CPU/GC/wall speedup, Unity,
  delivery/install or real-resource run is claimed. No further SDK run planned.

### Independent stopped-attempt Verdict — 2026-10-19

- Functional BLOCKED / Evidence PARTIAL. No production correctness failure or
  release BLOCKER evidenced. Native inherited settings, no override; actual
  runtime model/reasoning metadata unavailable. Reviewer stopped after bounded
  read-only inspection; no writes, SDK/test/benchmark or Coder contact.
- F1 (P2): five new lifecycle groups in ProviderContainerReuseContractTests
  lines223-272 do not implement frozen requirements. No frame identity/idle-clear/
  per-type high-water/depth32 assertions; alternating case lacks exact path/index
  assertions; cross-document case does not exercise differing roots/state reuse.
  Callback check fails at FileStarted, not Consumer Fact or Diagnostic callbacks.
  Passing these methods would not establish lifecycle correctness. Completing
  them changes frozen helper identity, requiring a newly frozen comparison.
- F2 (P2): Run-Contract-Tests.ps1 line728 requires12 adjacent cases while task and
  actual Harness require9. A compliant Accept would fail at the wrapper. The
  broad preparation-script substitution caused this unexecuted wiring defect;
  repair precisely this selector's adjacent count, preserving primary/cell counts.
- Evidence WARNING: deleted failure directories and overwritten transcript are
  not recoverable original evidence; command/SDK ledgers retain partial failures.
  The unguarded version probe has no persistent-environment before/after proof;
  later receipts do not fill that gap. Ancillary input archive was made only
  after sampling, so prospective freeze completeness is unproved. Preserve these
  original limitations permanently; do not relabel them as product damage.
- Current Consumer and task-start bytes share SHA256
  `e015f9dc628ba6e9866d056a847c3a511ef74a1b85dc2524ea1818a8d1bd5f7d`.
  Reviewed1569 task-start entries,382 final archived source inputs,167 builds and
  nine successful raw files. Only four declared existing Harness/wiring files
  differ; TASK-117 helper exposure is two private-to-internal changes. Historical
  TASK-11719-file raw inventory and protected Fixture/config match.
- Baseline12 cells/12 comparator checks and zero-warning/error real builds are
  attributable. New primary groups, adjacent9, candidate cells and Accept remain
  NOT_RUN. Known total66.1422344/600seconds includes disclosed raw probe; no
  route2 allocation delta or combined-route CPU/GC/wall conclusion exists.

### Proposed corrective chain — completed under Attempt2

Completed F1's five actual lifecycle groups and precisely fixed F2 before freezing
new helper/corpus/source/ancillary manifests. Use new run IDs and append-only
ledgers/transcripts; never delete a failed run for NoClobber or issue unguarded
SDK probes. Recollect baseline with unchanged Route1 Consumer, then implement
Consumer reuse and execute one frozen Accept with original24-cell/12-primary/
12-comparator/9-adjacent scope. Keep original failed evidence/limitations intact.
No new input families, iteration increases, performance threshold or broad audit.
Continue one cumulative600second allowance, charging known66.1422344seconds and
all new setup work; no reset. A stable corrective Result admits review of F1/F2
and declared immediate regression/evidence only. This was executed only after the
User authorization recorded above; it is not authority for a later rerun or delivery.

### Attempt2 authorization — 2026-10-19

User authorizes the proposed consolidated F1/F2 corrective chain. Implement the
five genuinely asserted lifecycle groups and precise wrapper adjacent-count fix
before freezing new comparison code. Coder must check the actual assertions
against each declared coverage requirement before baseline; placeholder/success-
only methods are not coverage. No additional primary group or workload required.

- Keep production equal to task-start Route1 until a new prospective baseline is
  fully recorded. Freeze helper/fixtures plus all declared ancillary inputs BEFORE
  sampling. New baseline and Accept use the same frozen helper, original four
  shapes/iteration counts/measurement boundaries and declared12-primary/
  12-comparator/9-adjacent scope. Then implement Consumer-only reuse as originally
  authorized. Do not sample a baseline while required tests remain unfinished.
- Each command gets a new exclusive run ID and transcript path, including setup
  failures; Never clear NoClobber by deleting a run or overwrite earlier receipts.
  All SDK entries use the existing guarded wrapper, including any version probe;
  no raw dotnet execution. Correct only the selected F2 count, not broad textual
  replacement. No historical evidence/limitations may be overwritten or upgraded.
- One cumulative600second SDK/build/test allowance remains; known original
  66.1422344seconds stays charged, leaving at most533.8577656seconds. Charge all
  new setup/compile failures. Routine pre-sampling setup/compile/wiring fixes are
  allowed within this bound with fresh IDs and preserved original errors. Frozen
  collected cells and Accept do not repeat; stop on their first required failure.
- Retain a distinct `.codex-artifacts/task118-attempt2/` snapshot/receipts and all
  surviving original records. Explicitly retain the original lost-transcript,
  unguarded-probe and late-ancillary-freeze warnings; new complete evidence cannot
  fill those historical gaps. Verify current protected/source/history state.
- One sole Coder, native main-session inherited settings/no override, then
  terminal stable Result. Independent Verifier checks F1/F2 and the originally
  declared immediate lifecycle/semantic/evidence scope only, with no SDK/tests or
  broad new audit. No production-path expansion, tuning, delivery or real run.
- New results do not automatically settle Route1/combined retention or establish
  representative CPU/GC/wall gains. Both successful and blocked results return
  once with explicit functional/evidence status and any allocation tradeoff.

### Attempt2 Coder stable Result — 2026-10-19

- Functional verdict: `PASS`; Evidence status: `WARNING`. Sole Coder is stopped;
  no further SDK/test/sample or source writes. Native main-session inheritance,
  no override; registered `gpt-6.1-sol`, actual runtime model/reasoning unavailable.
- F1 addressed before prospective freeze: five primary lifecycle groups now
  directly trace Consumer events and assert same-depth frame identities, no
  active/idle alias, every idle property reset and inherited/private node-string
  fields null, exact alternating indices/paths, differing document roots/types/
  positions/relations, retained Fact/Diagnostic stability, both Consumer sink
  sentinel exception identities, depth32-to-shallow reuse and type creation
  identities equal to high-water17 Mapping/15 Sequence, independent Consumers.
  Inspection is Harness-only reflection outside timed Provider loops.
- F2 addressed precisely: this selector requires nine adjacent cases, preserving
  primary12 and cells12. Existing selectors and TASK117 reports unchanged.
- Production delta is only `UnityYamlReferenceEventConsumer.cs`: Consumer-owned
  Mapping/Sequence idle stacks; acquire initializes all transient state. Normal
  mapping return occurs after analysis/callbacks, scalar accounting, active pop
  and parent-path restoration. Sequence return follows pop/path restoration.
  Return clears node strings and all transient scalar/flag/position/index state.
  Failure does not return active frames or continue parsing. Output ownership and
  Consumer cumulative counters/peaks remain independent of reusable frames.
- Before baseline, production SHA256 equaled original Route1
  `e015f9dc628ba6e9866d056a847c3a511ef74a1b85dc2524ea1818a8d1bd5f7d`.
  Prospective source/ancillary/runner archive384 entries and four UTF8 corpus
  files froze before sampling; ordinary/sparse/dense hashes match TASK117.
  Baseline and candidate helper/corpus/ancillary identities match; manifest delta
  is solely Consumer, now SHA256
  `70ae4229c8bc93fdf1fb4b08c21413a938a38605ae80202e9f1a7a53fbc71a3f`.
- Exactly one new baseline plus one new Accept, no setup failure or retry:

  ```powershell
  & ./Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-container-reuse -ProviderContainerReusePhase CollectBaseline -RunId task118-a2-baseline-001 -HardTimeoutSeconds 533
  & ./Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-container-reuse -ProviderContainerReusePhase Accept -RunId task118-a2-accept-001 -HardTimeoutSeconds 491
  ```

  Both commands were invoked through owned guarded `run-phase.ps1`, with unique
  run IDs, transcripts and per-SDK append-only ledgers. New command durations
  42.5459435/48.7148399seconds, both exit0. Original66.1422344seconds remains
  charged; cumulative157.4030178/600seconds. No unguarded SDK entry in Attempt2.
- Both actual Harness and Production graphs in both phases built with zero
  warnings/errors. Comparator12/phase PASS; primary12 PASS; adjacent9 PASS;
  fixed24 total cells complete, eight same-thread parses/cell and two warmups/
  shape. Full typed outputs, payloads and counters match independent expected
  values outside measurement; equal-work/runtime metadata comparator passes.
- Incremental Route2 allocation against the current Route1 baseline, B/parse:

  | Shape | Baseline median (range) | Candidate median (range) | Candidate delta |
  |---|---:|---:|---:|
  | tiny | 13,456 (13,456–13,456) | 13,592 (13,592–13,592) | +136 (+1.0107%) |
  | ordinary | 632,880 (632,880–632,880) | 608,536 (608,536–608,536) | −24,344 (−3.8465%) |
  | sparse | 647,552 (647,552–647,552) | 623,208 (623,208–623,208) | −24,344 (−3.7594%) |
  | dense | 1,096,096 (1,096,096–1,096,170) | 1,071,752 (1,071,752–1,071,752) | −24,344 (−2.2210%) |

  Each parse constructs a fresh Consumer and includes first-use idle-stack/
  backing-storage allocation. Tiny overhead is retained in the result. No
  historical-delta subtraction, retained-heap inference, representative CPU/GC/
  wall claim or extrapolation to ZT. Descriptive per-cell elapsed ticks and their
  median/ranges remain in raw reports and `result-summary.json` only.
- All16 guarded SDK entries force global-tools PATH=false, certificate=false,
  telemetry opt-out=1, isolated CLI/cache/temp; persistent environment unchanged.
  Both command-level process environments restored and persistent snapshots
  unchanged. Protected inventory3710 entries has only three declared owned
  differences (Harness, runner, Consumer); surviving TASK117/TASK118 history and
  Fixture/config remain unchanged. No failure directory deletion or transcript
  overwrite in this attempt.
- Original attempt warnings remain permanent: lost failed transcripts/deleted
  run directories, raw version probe without before/after environment proof and
  late ancillary freeze. New evidence does not retroactively repair those gaps.
  Evidence WARNING also preserves tiny-input overhead and pending retention.
- Stable records under `.codex-artifacts/task118-attempt2/`:
  `stable-snapshot.json`, prospective `baseline/candidate-source-inputs.json`
  and source archives, `baseline/candidate-freeze.json`, matching corpus manifests,
  `baseline-candidate-delta.json`, `coverage-before-freeze.md`,
  `preservation-receipt.json`, `environment-receipt.json`, `commands.jsonl`,
  `result-summary.json`, build inventory334 files and raw inventory19 files.
  Each phase's real build binaries and complete successful raw receipts are
  preserved in exclusive run folders. No Unity/delivery/real-resource run.
- Runtime source identities: baseline
  `fd04ecc3f36e4133c6985e2334911916e39ae8803c2ada5fc25635555259ab3b`,
  candidate `22b777685058c69db1c60567648756ae899f06809e3c53ac37683e39486ed7d6`;
  frozen Harness source `f40f733cc51e5940ad47c5c51839530785a7688b6002db2adf82e6edb3452af8`;
  candidate Harness/Production build identities
  `bcd889c31484655074f309f0db21aa674c4e1999aaba70ee17910fa195071a73` /
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.

### Attempt2 independent repair Verdict — 2026-10-19

- F1 and F2 CLOSED. Functional PASS; Evidence WARNING. No new production or
  release BLOCKER. Verifier used native main-session inheritance without override;
  actual runtime metadata unavailable. Review was read-only and stopped.
- F1 directly traces Consumer frames and verifies same-depth identities, active/
  idle disjointness, complete public/private reset, exact paths/indices, differing
  documents/roots/relations/positions, retained outputs, distinct Fact and
  Diagnostic sentinel propagation, depth32-to-shallow reuse and high-water 17
  Mapping/15 Sequence identities, plus independent Consumer isolation.
- F2 outer selector now requires9 adjacent cases; primary/cell gates remain12.
  All direct helper checks report success.
- Attempt2 snapshot SHA256:
  `4e71382a9c6e72561188d9addbce2e9ef7ea181e7c6a298e9da4152a2ed4bd17`.
  Fourteen manifests hash-match; one baseline and one Accept contain24 cells,
  12 primary/comparator and9 adjacent cases. Both graphs build zero warnings/
  errors; guarded environment receipts pass; cumulative157.4030178/600seconds.
- Production delta is exactly Consumer-owned idle Mapping/Sequence storage,
  complete initialization/clear and return ordering; failure propagation remains
  unchanged. No output ownership escape or other production delta.
- Allocation versus Route1: tiny+136B/parse(+1.0107%); ordinary−24344,
  sparse−24344 and dense−24344B/parse (−3.8465%,−3.7594%,−2.2210%). Runtime
  ticks remain descriptive; no CPU/GC/wall/end-to-end claim. Tiny overhead and
  combined retention remain User/Planner decisions.
- Permanent historical warnings remain: lost first-attempt failure transcripts/
  deleted dirs, unguarded probe without environment proof and ancillary freeze
  archived after sampling. Attempt2 does not retroactively repair them. No writes
  or reruns occurred in review.

### Current handoff after Attempt2 review

Completed: Consumer container reuse implementation, one frozen validation and
bounded F1/F2 repair review.
Next actor: User / Planner.
Next action: Decide whether to retain Route2 and the combined Route1+Route2
candidate, including tiny-input overhead and historical evidence WARNING.

## Next

- Actor: Verifier, then User/Planner
- Action: Read-only F1/F2 and immediate declared regression/evidence re-review of
  stopped Attempt2; no SDK/test/sample rerun. Return findings once. User/Planner
  decides retention; Route1/combined acceptance and delivery are not automatic.
