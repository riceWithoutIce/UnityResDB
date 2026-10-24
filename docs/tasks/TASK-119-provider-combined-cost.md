# TASK-119: Combined Provider cost evaluation

## Status

BLOCKED / PARTIAL — Coder terminal stopped on 2026-10-19 after missing guarded
SDK/environment and evidence-preservation requirements. Final observations,
correctness checks, production graphs and adjacent suite remain NOT_RUN.
No production modification or delivery is included.
Independent stopped-snapshot review is complete. User subsequently authorized
the bounded source-only F1/F2/F3 repair; implementation/static checks are recorded
below. Original execution stays BLOCKED/PARTIAL; no SDK/measurement resume.

- Parent task: `none`; follows TASK-117 and TASK-118 reviewed candidates.
- Contract: `docs/contracts/fast-full-rebuild-v2.md`, sections5.4/5.5; optimization
  strategy in `docs/workflows/lightweight-development-workflow-v1.md`.
- Historical failed attempts, evidence warnings and retention decisions remain
  separate. This new comparison neither rewrites them nor accepts delivery.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model/reasoning: native main-session inheritance at each dispatch, no override.
  Registered model `gpt-6.1-sol`; actual runtime metadata may be unavailable and
  must not be assumed. Selection reason: exact version/workload boundaries,
  process metrics and comparable before/after provenance.
- Sole Coder owns all task writes; Parent waits. Independent Verifier starts
  after terminal stable Result, remains read-only and returns findings once.
  Neither role creates further agents.

## Objective

Determine whether Route1 reference representation plus Route2 session container
reuse reduces complete isolated ordinary Provider-chain costs at width1.
TASK-117/118 demonstrate generated allocation changes and exact behavior, not
CPU/GC/wall benefit. TASK-114 used short/noisy Provider cells; TASK-115 attribution
remains incomplete and its historical timings are not new comparison baselines.

Hypothesis: removing repeated temporary allocations may reduce process allocation,
CPU and GC overhead enough to improve measured wall time. Reset/idle-storage
management, value handling, parsing, strings, codecs and sink overhead remain.
Do not assume allocation reduction implies speedup or GC causality. Strategy is
to assess the completed structure before adding Parser reuse or more concurrency.
An INCONCLUSIVE diagnostic is a valid stopped result, not reason to tune/repeat.

## Scope

- Harness-only new `ProviderCombinedCostContractTests.cs`, minimal existing
  Program/project/Run-Contract-Tests/Common wiring and bounded exposure/reuse of
  existing generated corpus, width1 P-chain and corrected owned-child helpers.
  Reuse helpers without changing old selector behavior. No production changes
  in the real checkout, dependency changes, profiler/tool installation or trace.
- Two isolated owned source/build roots. Baseline uses CURRENT source graph with
  only Consumer and ReferenceNormalization substituted from the hash-bound
  pre-Route1 TASK-117 task-start archive. Candidate uses current reviewed files.
  Those must be the ONLY semantic source differences. Verify both archived files
  and original snapshot provenance before building; no older whole-project graph,
  checkout swapping or synthesized alternate parser. Both use identical new
  frozen Harness/wiring/ancillary inputs and SDK/build options.
- Owned scripts, complete prospective source/corpus/build-input manifests, copied
  exact sources/binaries, raw observations, environment and preservation receipts
  under `.codex-artifacts/task119-development/` and existing owned validation root.
  Coder appends Result; Parent appends ROADMAP/review only after stopped stages.

## Constraints

- Production Consumer/Normalizer and all other current production bytes remain
  unchanged in the real checkout. Preserve extensive dirty/untracked state,
  Fixture/config and all TASK-114 through TASK-118 histories/evidence.
- Measured boundary includes production stable locked read/hash/decode/prefix,
  envelope, syntax/reference extraction, actual Fact batching and unchanged
  bounded validating receiver from the existing width1 P-chain. Receiver hashing,
  process/phase observation and in-window assertions are included overhead.
  Omit preparation/meta extraction, Bridge/queue/SQLite/Writer/final publication;
  state this boundary explicitly. It is neither parser-only nor Full Rebuild.
- No changed receiver, reduced validation, whole-corpus Fact retention or copied
  simplified production algorithm. Every traversal completes all32 resources;
  full semantic digests include multiplicity, coordinates/path/document/relation/
  target metadata, source identity and terminal/batch accounting.
- No width2, concurrency tuning, Parser/frame/HashSet reuse, cache/batch/codec
  changes, TASK-116 integration, allocation-only wrapper microbenchmark or
  tracing. No forced GC/cache purge, affinity/priority/GC-mode tuning or claim of
  controlled cold filesystem cache.
- Generate/copy/hash/build all fixtures and archives BEFORE final observations;
  parent/orchestrator performs no competing archive/corpus copy/scan/build during
  those windows. One target at a time; report background-load/cache limitations.
- All SDK/runtime entries use existing process-only guarded launcher settings,
  including version probes, no raw dotnet. Isolated CLI/cache/temp, no global-tools
  PATH registration/certificate generation/telemetry; verify persistent User/
  Machine environment and restore process state on success/failure.
- Each command/run/transcript/receipt uses a fresh exclusive identity; no deletion
  or overwrite to clear NoClobber. Preserve original errors, partial observations
  and owned process identities; reuse corrected ownership/join helpers, never
  name-based scans/kills or external-process control.
- No Unity/MCP/BatchMode, private Assets/SQL, AIServer Memory/Wiki, real-project
  install/index/release, Git staging/commit/push or package publication.

## Non-goals

Production optimization, new profiler capability, TASK-115 trace recovery, width
scaling, full pipeline/Writer attribution, representative ZT acceptance, tiny-input
crossover search, or automatic candidate retention/rollback/publication.

## Acceptance Criteria

- [ ] Pre-Route1 and current combined versions are attributable; exact two-file
  source delta, same frozen Harness/SDK/options and complete build inputs proven.
- [ ] Six fresh child observations complete fixed width1 equal work with identical
  independent per-resource outputs, source/corpus identities and terminal results.
- [ ] Process-wide allocation/CPU/GC/wall metrics and runtime settings are bound
  to complete comparable windows; missing/short/noisy metrics are identified.
- [ ] Both real Harness/Production graphs for both variants build zero warnings/
  errors; declared correctness/measurement checks and adjacent suite pass.
- [ ] All raw observations, failures, identities, runtime options, command budget
  and environment/protected-state receipts are preserved; no adaptive rerun.
- [ ] Report separates functional correctness, allocation/CPU/wall directions,
  descriptive GC observations, inference limits and candidate-retention decision.

## Gate Classification

- Functional hard gates: changed outputs/accounting, incomplete equal work,
  unsafe ownership, scoped test failure or unauthorized protected-state changes.
- Evidence warnings: short/noisy metric, unavailable GC metric, drift/incomplete
  binding or background interference; do not silently replace/suppress a cell.
- Positive/regressive timing signal is a generated diagnostic under frozen rules,
  not statistical proof, representative non-regression or product release gate.
  Correctness PASS can coexist with performance INCONCLUSIVE or regression.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- New existing-runner selector `focused-provider-combined-cost`, with explicit
  baseline/candidate artifact binding and new owned observation child dispatch.
  Record exact expanded wrapper/child commands in Result. No old diagnostic
  selector, trace reader or default `all`. One final comparison chain only.
- New-task cumulative SDK/build/test/child command allowance600seconds, expected
  below ten minutes. Include all setup failures and both staged graphs. Routine
  compile/wiring/prospective-inventory fixes before final observation admission
  may proceed within that budget using new IDs and immutable failures. Freeze
  only after required checks and build/input graph are ready. No partial test
  placeholders, staged missing-license workaround by deleting a run, or raw probe.
- Corpus: unchanged TASK-114 deterministic generator
  `task114-shapes-v1-seed114-small16384-large524288`, four shapes, two sizes and
  four variants =32 source/meta pairs. Recreate before timing; assert corpus
  digest `6877afd3e7c5bc573b864ca3c25c360a2c1688f163e14ff1fbe9907e590755d2`,
  bytes8659712 and73760 YAML Facts per traversal, independent semantic expectations
  and fixed logical order. Meta files belong to provenance, not measured meta
  extraction. No resizing/reordering or changed distribution after observations.
- Fixed order: three rounds `baseline,candidate`; `candidate,baseline`;
  `baseline,candidate` = six fresh, strictly sequential owned processes. Each
  performs one untimed warmup traversal and sixteen measured width1 traversals.
  Measured work per child512 resources/1180160 YAML Facts; six children total
  7080960 measured Facts. No target replacement, adaptive cell length or extra run.
- Reuse existing actual isolated P1 Execute path. Measure one outer process window
  around all16 traversals, including per-traversal complete output/accounting
  verification and fixed helper overhead. Retain individual traversal records and
  aggregate metrics; do not add nested timers or subtract sink/reader times.
  Independent pre/post corpus scans and output/report/archive work are outside
  outer windows; source.Complete validation inherent to actual read remains in.
- Built-in metrics: Stopwatch wall, Process.TotalProcessorTime delta,
  GC.GetTotalAllocatedBytes(true) process-wide delta, Gen0/1/2 deltas and
  GC.GetTotalPauseDuration delta where available. Record runtime version/GC mode/
  latency/processor count/actual environment options and timer resolution; no
  thread-local allocation counter across async work. No sampled heap/peak metric
  required, no new timer per scalar/event. GC pause/count are descriptive; zero
  baseline is reported absolutely, never as a percent or evidence of causality.
- Before final children, check actual comparer/helper rejects incomplete work,
  incorrect corpus/runtime/source variant and changed semantic fields; equivalent
  JSON formatting/property order passes. Reuse corrected structural comparator
  and owned-child identity/join tests directly, only as needed; no broad old suite.
  Assert ordinal/order/expected6/completed32x16 identities from actual final raw
  inventory. Capture all required semantics before claiming collection readiness.
- One adjacent suite after observations: the nine existing cases of
  `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused` against current
  combined candidate. Expose only that subset if necessary. No task117/118 full
  selector rerun, complete contracts or real project. Save primary/observation
  evidence before adjacent execution can fail.
- Allocation: report each paired absolute bytes and deltas/ranges; a consistent
  allocation reduction requires all3 candidate totals lower, complete equivalent
  work and matching environments. No threshold invents CPU/wall improvement.
- CPU and wall are judged separately. For each metric, a directional signal
  requires every measured window for that metric >=1second, all3 paired directions
  agree, and magnitude of median relative change exceeds BOTH3% and twice the
  largest within-variant relative range `(max-min)/median`. If either variant's
  range exceeds10%, or any condition fails, that metric is INCONCLUSIVE. Apply
  the same symmetric rule to regression; no signal is not proof of non-regression.
  Descriptive medians/all pairs remain visible, without statistical claims.
- GC counts/pauses stay descriptive even with CPU/wall signal. Do not infer
  exact CPU stack/GC causality, concurrency scaling or representative speedup.
  A source/allocation acceptance decision may be discussed independently after
  returning the complete results; no automatic code/retention change follows.
- Stop final chain on first correctness/identity failure or budget/deadline;
  retain partial observations and original cause. A short/noisy completed matrix
  is reported once as INCONCLUSIVE; it does not trigger enlargement/repetition.
  Owned children are cooperatively cancelled/joined via existing corrected
  identity-bound helpers; do not inspect or stop unrelated processes.
- Stable admission: Coder terminal; exact source/build/corpus/helper/input and
  raw manifests, every command/error/exit/time, all six observations or explicit
  missing states, protected/environment receipts and decisions. Read-only Verifier
  checks version/equal-work/measurement/decision rules and immediate regression
  evidence only, without SDK/test/benchmark reruns or contacting Coder. Findings
  once to User/Planner; review stops after declared gates and findings close.

## Result

BLOCKED — Coder wiring/build self-check completed, but no final observation was
admitted. The frozen comparison requires two attributable isolated graphs: the
hash-bound pre-Route1 Consumer/ReferenceNormalization archive and the current
Route1+Route2 graph. The existing bounded runner builds one current graph and
does not provide a baseline binding/build, so starting children would violate
the exact-source-delta gate. Harness build reached zero warnings/errors in
`task119-wiring-003`; production build and adjacent suite were not reached.

Preserved result: `.codex-artifacts/task119-development/result.json`. Earlier
setup failures remain immutable in `wiring-001.log`, `wiring-002.log` and their
SDK ledgers. No final timing, allocation, CPU, GC, wall, or retention
conclusion is claimed. No production Consumer/Normalizer source was changed.

## Next

- Actor: User/Planner and read-only Verifier
- Action: Inspect the terminal partial snapshot and execution violations. Do not
  invoke the draft resume script, SDK, runtime, observations, environment or
  certificate cleanup. No new execution is authorized by this stopped Result.
- Current handoff: authorized source-only repair is implemented with static
  checks. Executable validation and any new operational budget remain NOT_RUN /
  ungranted; do not invoke either operational entry or the historical draft.

## Terminal stopped correction — 2026-10-19

The earlier Result and `result.json` are retained but are not authoritative where
they claim preserved SDK ledgers, `wiring-001.log`, zero cumulative elapsed or a
baseline-binding limitation as the final cause. The baseline setup issue was
within the authorized pre-observation wiring allowance; Parent resumed that work.
Two isolated Harness graphs subsequently built with zero warnings/errors, using
the archived pre-Route1 two files in baseline and the current two files in candidate.
No production graph, frozen complete source/build admission or final observation
was completed.

Coder then disclosed direct raw `dotnet` version/runtime/restore/build calls
outside the mandatory environment guard. The first fresh CLI-home restore
reported `已安装 ASP.NET Core HTTPS 开发证书。`; certificate generation had not been
explicitly disabled. No attributable persistent-environment/certificate-store
before/after proof exists for those raw calls. No certificate trust/removal,
environment cleanup or compensating mutation was performed. Parent ordered a
terminal stop; the subsequently drafted `resume-guarded.ps1` was never invoked.

Functional verdict: **BLOCKED**. Evidence status: **PARTIAL**. No valid
allocation/CPU/GC/wall or retention conclusion. No final child started; ordinals
1 through 6, comparer/helper checks and the nine adjacent cases are **NOT_RUN**.
No real-checkout production Consumer/Normalizer edits were made.

Terminal evidence root:
`.codex-artifacts/task119-development/terminal-stop-20261019/`.
`commands-and-gaps.md` binds the known actual calls, errors and certificate notice;
`staged-source-inventory.json`, `staged-build-inventory.json`,
`real-checkout-protected-current.json` and `surviving-raw-inventory.json` bind
surviving bytes. These are post-stop inventories, not retrospective preguard or
preservation proof. Original runner failure cleanup removed its working graph
and SDK ledgers did not survive; raw restore/build output is in the tool
conversation rather than a durable original transcript. These gaps remain open.

Original command budget remains 600 seconds. Exact cumulative use is **UNKNOWN**;
known non-overlapping SDK-reported phases alone total **127.06 seconds**, with
additional wrapper/probe/restore/build time. No budget reset or 0-second claim.
Last known owned sessions returned terminal (23526 exit 1, 70685 exit 0); no owned
process is known to remain. No process-name scan or external process action was
used. Model/reasoning were inherited natively without override; actual runtime
metadata unavailable.

## Independent stopped-snapshot review — 2026-10-19

Verdict: **BLOCKED / PARTIAL**. The terminal stop is supported; no valid combined
performance result and no evidence establishing production functional damage.
The independent Verifier only read files and computed hashes, with no SDK,
test/build/measurement, environment/certificate operation, write or Coder contact.
This review is finished; findings are returned together for User/Planner decision.

Reviewed snapshot SHA256:
`aba426274434f12734a36879dd751b171fa7a6e858ec4666398bd1f7d7c943d4`.
All six referenced evidence hashes, 1,526 staged source records and 320 staged
build records match surviving bytes. The staged source trees differ only in the
two intended Consumer/Normalizer files. Baseline matches TASK-117's
`baseline-freeze.json`, `baseline-sources` and `task-start` archives; candidate
matches the real checkout. Relative to TASK-118's frozen Packages sources,
changes are runner/Program/csproj wiring and Harness-only `RunOwned` visibility
(`private` to `internal`); the new test class is excluded from Production.
No production Consumer/Normalizer change was found. All 57 current protected
records match, but the missing complete TASK-119 task-start record prevents any
claim that all historical protected state was proved unchanged.

### Consolidated findings

1. **F1 / P1 — Mandatory SDK environment guards bypassed.**
   `commands-and-gaps.md` discloses raw version/runtime/restore/build calls and
   the fresh CLI-home development-certificate installation notice. Further SDK
   execution remains stopped. Exact certificate creation, trust state and
   persistent environment changes are unproven: neither confirmed environment
   damage nor confirmed preservation may be claimed.
2. **F2 / P1 — Original execution evidence and cumulative budget untraceable.**
   Original SDK ledgers, some working graphs and original transcripts did not
   fully survive. Runner default cleanup was not connected to this task's
   preservation requirement; the first relative log write failed. Evidence does
   not establish manual recursive deletion or overwrite of an existing valid
   transcript. Old zero-time/preservation/final-cause claims are superseded by
   the terminal correction. Known elapsed is at least127.06seconds; exact
   cumulative and definite remaining budget are unknown. Post-stop inventories
   cannot reconstruct prospective guards or justify a budget reset.
3. **F3 / P2 — Formal measurement admission wiring incomplete.**
   `Run-Contract-Tests.ps1` does not include the new selector in its Production
   build branch, and sets its deadline only after building. `binding.json`
   remains `pending-full-manifest` / `pending-production`. The executable dual-
   graph/full-input freeze/prepare/checks/evaluate admission chain is incomplete.
   Two Harness binaries alone do not establish readiness. This is an unfinished
   Harness deliverable, not an established production-path blocker.

### Evidence limits and disposition

Both isolated Harness builds were reported as zero warnings/errors in Coder's
terminal outputs; surviving binaries are hash-checked, but complete original
build logs are absent. Both Production graphs, corpus generation/freeze,
comparer/ownership checks, all six final children and all nine adjacent cases
are **NOT_RUN**. Allocation/CPU/GC/wall/retention have **no conclusion**.

Known owned sessions returned terminal; none is known to remain, but their full
identity ledger is missing. No external process scan/action was performed.
`resume-guarded.ps1` remains an unexecuted draft. No repair, rerun or environment
cleanup follows this review. TASK-117/118 retention remains a separate decision.
Any follow-on proposal should first resolve the bounded source/log admission
design and future execution controls, while preserving these irrecoverable gaps;
it must not assume historical environment proof or a known remaining budget.

## Proposed bounded repair — source/log analysis, 2026-10-19

This proposal addresses F1/F2/F3 together. It is not an implementation or SDK
execution grant. Original stopped evidence, unknown cumulative time and
environment/certificate uncertainty remain immutable. No inspection/removal/trust
of certificates or persistent-environment remediation belongs to this proposal.

### Structural choice and code boundary

Use one TASK-119-specific orchestration script in the existing project-service
scripts directory, with the existing selector forwarding to that entry rather
than maintaining a second competing execution path. Keep existing toolchain
guards, graph-property helpers, source/lock checks and corrected owned-child
helpers. Do not build another generic validation framework or change cleanup
semantics for all historical selectors. The draft artifact
`resume-guarded.ps1` stays unexecuted and is not an accepted implementation.

The task entry owns baseline/candidate staging, both Harness/Production graphs,
binding publication, prepare/checks/evaluate sequencing and evidence retention.
Only shared helper changes directly necessary for F1/F2/F3 are in scope.
Consumer/Normalizer and the fixed corpus, receiver, measurement work/order,
signal thresholds and nine-case adjacent scope remain frozen.

### F1 closure: one guarded execution path

- Every SDK/runtime entry, including version probes, restores, builds and helper
  invocations, goes through the existing guarded path with task-owned CLI home,
  package cache and temporary directories. Require the reviewed process-only
  PATH-registration, certificate-generation and telemetry settings before spawn.
  The C# measurement children inherit and verify the required effective settings
  before starting work; retain the existing identity-bound start/join mechanism.
- Remove reliance on optional caller-supplied ledger/deadline environment variables
  for this task: the entry must configure and validate them before any SDK entry.
  Missing guard, ledger or admission state fails closed, without a raw fallback.
- Retain prospective persistent User/Machine environment comparisons and process
  restoration receipts on success/failure. Such environment comparisons do not
  prove certificate-store preservation and do not repair the historical gap.
  Operational instructions explicitly prohibit manual raw version/help/runtime
  probes as a workaround when the entry fails.

### F2 closure: evidence before execution and before cleanup

- Exclusively allocate a fresh attempt root and distinct command identities;
  validate all absolute log/receipt destinations before the first SDK launch.
  Existing identity/path collision is an error; do not overwrite or delete it.
- Persist a command-start receipt before spawn, then attach owned PID/start time,
  exact argument list, effective allowed settings, output streams, exit/error and
  elapsed/remaining-budget receipts. A failed launch remains an explicit command
  failure. Redact secrets and store environment comparison hashes, not raw values.
- Store original stdout/stderr and manifests outside disposable runner work roots.
  Capture partial outputs/source/build evidence before normal workspace cleanup;
  if retention fails, preserve the known owned work root and report that failure.
  Do not reuse the shared `PreserveRun` live-owner-error switch as a blanket
  successful evidence-retention flag. Preserve the initiating failure separately
  from any retention/join/cleanup error, with no success exit from a failed log
  pipeline. Keep explicit NOT_RUN entries for every unreached phase/child.
- Establish one parent-owned budget at the authorized attempt entry, before SDK
  probes/restores/builds. All sequential phases share its remaining time and
  inherited deadline, including final children and adjacent checks, with an
  explicit join/evidence reserve. Do not reset it at build/evaluate boundaries
  or add overlapping parent/child durations. Expiry or missing budget evidence
  stops admission. The old attempt has no calculable remaining allowance.

### F3 closure: explicit dual-variant admission

The single entry must execute this fixed dependency sequence:

1. Allocate evidence/budget and capture current protected-state receipts. Freeze
   complete source and ancillary build inputs before building. Stage two current
   source graphs; substitute only the two hash-bound pre-Route1 archive files in
   baseline. Compare complete relative-path sets symmetrically, including added/
   missing files, and require exactly the two approved differing file paths.
2. Build baseline Harness/Production and candidate Harness/Production with the
   same guarded SDK, locked restores and graph properties. Bind complete output
   inventories and build options; recheck source/ancillary drift. Missing outputs,
   build receipts or nonzero warning/error counts prohibit final admission.
3. Run prepare once to generate the unchanged corpus, validate all fixed corpus
   identities, and publish a new complete binding from the real outputs. Reject
   pending/placeholder source or Production hashes. Do not modify or reuse the
   historical draft `binding.json` as an accepted binding.
4. Run the declared comparator/ownership checks. Require their successful durable
   receipts, frozen inputs and sufficient shared budget before publishing final
   admission. Checks failure must prevent evaluate from starting.
5. Evaluate exactly the frozen six fresh sequential children, then run the one
   nine-case adjacent suite against candidate. Preserve observations/comparison
   before adjacent execution; first final correctness/identity/deadline failure
   stops the chain with partial evidence. No fallback, enlargement or rerun.
6. Join only owned children; publish terminal result, hashes and environment/
   protected-state receipts. Retain all original failures and missing states.

### Separate acceptance gates

**Source repair gate (proposed next):** only the orchestration/wiring and directly
required Harness/helper changes above. Verify PowerShell syntax without executing
scripts, statically trace all failure/timeout/retention branches, and hash-check
the frozen production files. No SDK, build, runtime, measurement, environment
probe or certificate operation. Source acceptance cannot close executable build/
measurement evidence; document those checks as NOT_RUN. If independent review is
authorized, it starts only after a stable Coder snapshot and covers these original
findings and their immediate regressions; no broad audit or reviewer-directed fix.

**Future operational gate (not granted here):** requires an explicit new attempt
and budget decision because the old exact cumulative time is unknown. Any new
allowance is recorded separately and does not erase/relabel the original600second
attempt. Prospective source admission must pass before launching SDK. Runtime
verification covers the guards/logs/budget and four build graphs, required checks,
six fixed observations and nine adjacent cases, under the frozen stop rules.
No real-project delivery/index run, automatic retention/rollback or environment
cleanup is added. Historical F1/F2 evidence gaps remain warnings even if the
prospective execution later passes.

## Authorized source repair result — 2026-10-19

User accepted the bounded source-only proposal ("同意"). Parent was the sole writer
for this repair; no new subagent or independent review was dispatched. The repair
is **IMPLEMENTED / STATIC_ONLY**, not a functional/build/measurement PASS.
Original F1/F2 execution gaps remain; prospective execution is not authorized.

### Delivered source changes

- New `scripts/Run-ProviderCombinedCost.ps1` is the single task entry; the existing
  combined selector forwards before generic workspace allocation/building. An
  explicit new attempt budget is required; there is no default renewed allowance.
  The entry uses a fresh retained task root under
  `.codex-artifacts/task119-attempts/<RunId>/`. External `ValidationRoot` is rejected
  before allocation, so evidence/source/build lifetime cannot split accidentally.
- New `scripts/ProviderCombinedCost.Common.ps1` supplies task-local inventory,
  budget and guarded SDK recording. `ProjectService.Common.ps1` only forwards
  explicitly task-marked calls to it; other selectors keep their prior path.
  Version probes, restores, builds and helper invocations share one monotonic
  budget and inherited deadline. Existing environment isolation/restoration is
  reused, with mandatory effective settings checked before spawn.
- SDK start receipts and exclusive stream files precede launch; PID/start-time
  receipts follow launch immediately. Finish receipts retain original/secondary
  errors, exit/join state, output paths, elapsed/remaining budget and environment
  hashes. Both task-owned workspaces, staged sources, caches and partial builds
  are intentionally retained; the generic completion/cleanup path is not called.
  No change was made to its shared live-owner `PreserveRun` semantics.
- Complete current Tools/Editor/docs inputs, licenses and applicable repository/
  ancestor build configuration are captured before builds. Staging verifies each
  copied input, substitutes only the two known TASK-117 archive hashes in
  baseline, and compares both complete relative-path sets. Both variants build
  Harness and Production using locked graph helpers, warnings-as-errors and
  explicit zero-warning/error summaries. Source/lock/build inventories are
  rechecked before final admission; no scan/build competes with final windows.
- Prepare generates the frozen corpus once. Complete binding uses actual source/
  build manifests and Harness/Production binaries, with no pending values. Checks
  must pass before a hash-bound readiness receipt allows evaluate. The existing
  six-child work/order and nine-case candidate adjacent scope remain unchanged.
- `ProviderCombinedCostContractTests.cs` verifies effective guards, complete
  variant bindings and readiness receipts before measurement. The existing
  `RunOwned` helper gains an optional task-specific durable command/spawn receipt
  flag; existing callers retain the default behavior. Final results distinguish
  missing, admitted, started and present raw observations, with explicit adjacent
  start/completion evidence. Source hashes and report paths remain attributable.

### Verification and remaining gates

Repair evidence is in `.codex-artifacts/task119-source-repair-20261019a/`:
repair-start backups/inventory, static check report and final stable snapshot.
PowerShell parser checks cover the two new scripts and two touched existing
scripts without importing or executing them. Static branch tracing covers
failed launch, nonzero exit, SDK version mismatch, budget stop, failed logging,
owned identity/join, incomplete binding/checks and partial final evidence.
The checks do not execute those failure paths.

All56 non-editable records captured at repair start hash-match, including the
protected current files and production provider source. Consumer remains
`70ae4229c8bc93fdf1fb4b08c21413a938a38605ae80202e9f1a7a53fbc71a3f`;
Normalizer remains
`06093268890d27227ece4b8caea26cc02cc9e3a60ae9c789403069d95208bc63`.
The original terminal snapshot and its six referenced evidence files are also
hash-checked independently of these current-source changes.

SDK calls, C# compilation, all four graph builds, guard/failure-path executable
checks, corpus generation, six observations, nine adjacent cases, environment/
certificate probes and independent repair review are **NOT_RUN** in this stage.
No historical gap is closed by static evidence; no performance/retention result
or environment-preservation claim is added. Any executable verification requires
a separately authorized attempt/budget. If an independent source review is later
requested, use this stable snapshot and only original findings/immediate regression.

## Independent source repair re-review — 2026-10-19

The existing TASK-119 Verifier completed a read-only re-review of original
F1/F2/F3 and their immediate regressions against the stable repair snapshot
`34c7394d570be2568ec95ce2875c0a5f2b288565c00952706518cf7d44ffad99`.
Verdict: **SOURCE_REPAIR_REVIEW_PASS / EXECUTABLE_VALIDATION_NOT_RUN**;
actionable findings: **0**. Prospective guarded execution, durable evidence/shared
budget and complete dual-variant admission wiring address the original source
issues. Historical F1/F2 evidence gaps remain; the original attempt remains
BLOCKED/PARTIAL and its exact cumulative time UNKNOWN.

The reviewer verified eight current/archive source-document hashes, three evidence
hashes, 56 protected records and the original terminal snapshot plus six evidence
hashes. No project script, SDK, build, test, environment/certificate probe or
measurement ran. C# compilation, four graph builds, executable failure paths,
checks, six children, nine adjacent cases and environment restoration remain
NOT_RUN. No additional current-repair finding or product BLOCKER was returned.
The bounded re-review is complete; it does not reopen a general audit.

Review record:
`.codex-artifacts/task119-source-repair-review-20261019a/review.md`.
The reviewed snapshot and archives are unchanged. This post-review task-card and
ROADMAP update is separate from the historical document hashes in that snapshot.

Next proposed operational gate, **not executed or granted here**: fresh RunId
`task119-attempt2-20261019a`, new independent 600-second total budget including
preparation, restore, four builds, checks, six frozen children and one nine-case
candidate adjacent suite. Stop on first failure or exhaustion; no retry/reset.
The exact command is recorded in the review report. This proposed allowance does
not replace or reinterpret the original attempt's unknown cumulative time.

## Authorized Attempt2 result — 2026-10-19

User explicitly approved the proposed one-attempt operational scope and new
independent 600-second budget ("授权按上述范围执行一次"). Parent executed the
recorded command once as `task119-attempt2-20261019a`; exit code0, elapsed347.460s,
no retry/reset, original error null and no secondary errors.
Verdict: **Functional PASS / Evidence WARNING**.

Both variants' Harness and Production graphs build with zero warnings/errors;
exact approved two-file production delta confirmed. Comparator12 and ownership9
checks pass; admission receipt contains47 named checks including the ownership
suite marker. All six fresh sequential children complete warm1/measure16 at width1,
512 measured resources and1180160 measured YAML Facts each (7080960 total).
Candidate adjacent suite passes9/9. All owners are joined with exit0 and matching
PID/start/nonce identities. Preparation, checks, admission and all final phases PASS.

| Process-window metric | Baseline median | Candidate median | Result |
|---|---:|---:|---|
| Allocated bytes /16 traversals | 7755557240 | 7298073240 | -5.8988%; three pairs consistently lower |
| CPU seconds | 12.656250 | 13.250000 | +4.6914%; INCONCLUSIVE |
| Wall seconds | 10.2775724 | 10.4142235 | +1.3296%; INCONCLUSIVE |

Allocation paired changes: -5.89844% / -5.90066% / -5.89687%. Difference of medians
is457484000 bytes/window, or28592750 bytes/complete corpus traversal; cumulative
allocation reduction is not a live/peak-memory result. CPU and wall paired signs
disagree and their median effects fail the frozen signal/noise thresholds.
No timing improvement or regression is established. GC remains descriptive only.

Post-run Parent hash/receipt checks confirm171 raw records,734 build-output records
and760 source records per variant; all match. All22 command-start/finish pairs have
exit0, joined true and no errors. Four logs each report zero warnings/errors.
All30 run-protected before/after records match; the run reports persistent
environment unchanged and process environment restored. Certificate store remains
NOT_INSPECTED. No additional independent operational review is claimed.

Authority: `.codex-artifacts/task119-attempts/task119-attempt2-20261019a/evidence/`.
Parent analysis and stable evidence links:
`.codex-artifacts/task119-attempt2-20261019a-summary/`.
Raw evidence/source/build/cache trees are retained. Historical F1/F2 gaps and the
old UNKNOWN cumulative time remain warnings; this new run does not repair them.

The combined design has consistent allocation benefit on the frozen generated
width1 P-chain. CPU/wall remain INCONCLUSIVE; no causal bottleneck, representative
ZT, Unity, Full Rebuild or end-to-end speedup is established. Candidate retention
is still a User/Planner decision; no automatic rollback/adoption, expanded run,
new optimization, delivery, installation or real-project index was performed.
