# TASK-095: Memory incident evidence

## Status

DONE

- Parent task: `TASK-090`
- User aligned bounded process/system-memory and cancellation-source evidence
  on2026-10-14 and authorized continuation: "同意 继续".
- One source/generated Coder -> independent read-only Verifier chain authorized.
  No operational retry, release/install, Unity or real-project sampling authorized.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: cross-process identity, bounded sampling, cancellation
  ownership and failure-safe evidence span Service/Worker terminal consumers.

## Objective

TASK-090 Attempt5 ended unpublished with OperationCanceledException and a
user-reported memory incident/Unity crash. Existing Worker Working Set and
available-physical-memory observations cannot identify system commit exhaustion,
bound process growth or the cancellation source. Add one bounded diagnostic
record for the existing production Full Rebuild v2 path. Preserve unknowns;
do not retroactively assign a cause to Attempt5 or change protection thresholds.

## Scope

- Project-service-poc production Full Rebuild v2 admission/Worker wait/terminal
  diagnostic integration and its direct existing result/diagnostic consumers.
- Exact bound Unity, Service and Worker process probes; Windows physical and
  system commit usage/limit probe, with direct stable-reader dependency only
  where required. Prefer one job-scoped Service collector over new daemons.
- Existing cancellation entry points directly used by this Full Rebuild and
  their worker-local source attribution. Shared primitives may be extended
  without a blanket ordinary-worker/query migration.
- One versioned bounded diagnostic schema, direct codec/readers and the governing
  production execution-profile contract addendum; existing profile tuples,
  memory budget/summary meanings and hashes remain unchanged.
- Harness-only deterministic fixtures, selector/runner dispatch and direct
  production/Harness graph references. No unrelated selector migration.

## Constraints

- This is observational evidence, not a new policy: retain launch-quarter
  ceiling capped2GiB, warning512MiB, sustained below256MiB/3000ms stop,
  250ms guard sampling and existing run-budget/cancellation grace semantics.
- Sample diagnostics no more frequently than once per2000 monotonic ms,
  plus bounded admission/terminal observations. Keep a fixed recent ring of
  at most32 samples, baseline/latest and fixed extrema/counters for the run.
  Bound the entire canonical UTF-8 diagnostic record to32768 bytes. No periodic
  disk writes, per-resource observations or unbounded history. Sampling runs
  outside parser/resource hot paths; no growing sample/task/thread lists.
- Process observations are limited to the three existing bound roles. Bind
  exact PID and process-start identity to this job/launch and Editor session;
  never enumerate all processes, infer identity from process name, or sample
  a reused PID. Record Working Set and private bytes for each role; null plus
  explicit unavailability reason means unobserved, not zero or process death.
- Record system available physical bytes and system commit-used/commit-limit
  bytes with documented Windows counter semantics and units. Use actual system
  counters (for example GetPerformanceInfo), not process virtual memory or
  pagefile file size as substitutes. Derive remaining commit only from valid
  readings and retain missing/invalid readings explicitly.
- Diagnostic probe errors, process exit, record-size/serialization/output errors
  must not turn a successful build into failure, mask initiating failure,
  trigger cancellation or claim complete evidence. Use existing secondary-error
  handling and explicit partial/unavailable status. Required policy probe errors
  keep their existing resource-memory behavior; do not weaken them.
- Record the first observed cancellation source with its owning monotonic clock,
  stage and source-domain identity through existing Service/Worker evidence.
  Distinguish normal User Cancel, Editor-close observation, actual run-budget
  expiration, explicit Service shutdown and Worker resource-guard cancellation
  where those entry points are genuinely observed. Internal linked/local
  cancellation with no source evidence is unknown; do not guess. Later signals
  cannot overwrite the first observation. Across processes, preserve separate
  clock domains rather than claiming globally exact order.
- Attribution records observed initiation, not proof of Unity crash cause or
  root cause. Preserve exact initiating code/classification/exception and any
  secondary failures. Local parser timeout must retain its existing local
  meaning, not become User Cancel. No private path/content in the new record.
- Evidence binds job/command/launch/profile/source/request/result where available
  and distinguishes prelaunch/postexit. Reuse existing owned terminal diagnostic
  storage, containment and reader limits; no new controller or health service.
- Preserve heavily dirty source, protected consumers, prior index/old releases
  and immutable TASK-090/094 receipts. No compatibility migration for historical
  generated records; use an explicit schema boundary if needed, never rewrite
  old evidence or active profile bindings. Historical defaults are not silently
  changed to enable diagnostics.
- Coder is sole writer; parent waits. Verifier is read-only after stable Result,
  reports findings once and never contacts Coder. No extra agents or sessions.
- No User/Machine environment/PATH writes, process kill/reset, protected cleanup,
  Git stage/commit/push, AIServer Memory/Wiki or broad project scans.

## Non-goals

- Unity crash root-cause proof from historical incomplete observations.
- Changes to thresholds, dynamic concurrency/budget, memory reservation, GC,
  caches, pagefile settings, automatic resume or forced process termination.
- Unity/MCP/BatchMode launch/actions, ZT/private resources, Dataset/SQL,
  release/install/profile activation, Full Rebuild or real performance tests.
- General process inventory, an Editor memory profiler or new settings UI.

## Acceptance Criteria

- [ ] Actual production Full Rebuild v2 Service path attaches and closes the
  bounded collector; tests exercise that integration, not only a test collector.
- [ ] Generated probe/clock fixtures prove2s rate limiting, fixed32-entry ring,
  baseline/latest/extrema retention, canonical size bound and nullable evidence.
- [ ] Exact bound role identity, PID reuse/exit and probe unavailability are
  handled without sampling an unrelated process or affecting build outcomes.
- [ ] System commit counters and remaining arithmetic are documented/validated;
  Working Set/private/physical/commit quantities remain distinct.
- [ ] Production cancellation entry fixtures prove first-observation retention,
  distinct source/stage/clock domain, unknown fallback and original outcome
  preservation; simultaneous signals do not invent global ordering.
- [ ] Generated terminal success/failure/cancellation paths and a diagnostic
  write/probe failure prove result/active-generation/cleanup remain authoritative,
  with attributable partial evidence and real direct reader coverage.
- [ ] Both production and Harness dependency graphs build; focused suite and
  original named adjacent memory-policy assertions pass. Stable independent
  Verifier returns one frozen-scope verdict.

## Gate Classification

- Functional hard gates: boundedness, correct units/identity/clock ownership,
  trustworthy missing/source reporting, outcome/publication/cleanup preservation,
  production wiring and named focused/adjacent fixture correctness.
- External prerequisites: none for deterministic source/generated verification.
- Evidence warnings: no historical cause proof, real-project overhead/calibration,
  successful complete index, crash prevention or production-safety acceptance.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Frozen command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-memory-incident-evidence -HardTimeoutSeconds 600`.
- Add this Harness-only selector; primary generated cases cover the acceptance
  criteria above. Exactly one adjacent suite: `focused-worker-memory-policy`,
  retaining all existing assertions. No other suite/full regression.
- Serial pinned locked restore and Release/win-x64 builds of actual production
  and Harness graphs through existing environment-safe owned validation runner.
- Allow cumulative600 seconds of development self-check process execution;
  routine compile/wiring/fixture corrections within scope may rerun affected
  checks within that allowance, preserving original failures. Then one frozen
  acceptance chain with total600s budget, first failure stops PARTIAL. No
  automatic Attempt2, assertion weakening or undisclosed budget reset.
- Record source snapshot, changed files, exact commands/exit codes, fixture
  counts, evidence size/hash/cleanup and environment checks. Isolated build/test
  output stays under the existing G-drive owned validation roots; no C-drive
  artifact expansion. Parent/Verifier do not repeat the accepted tests.
- Stable passing source Result and released writer admit independent deep
  read-only Verifier automatically under this same grant.

## Result

Coder appends immutable Result: schema/clock/collector ownership, actual
production entries exercised, changed files, source snapshot, checks and
original errors, functional/evidence verdicts, cleanup, NOT RUN and next_handoff.
Verifier returns its report for parent persistence without modifying files.

## Next

- Actor: Coder.
- Action: implement the frozen bounded source/generated slice, verify and
  release writer; parent then admits independent Verifier on stable PASS.
- Gate: source/generated only; real release/installation/one ZT observation
  requires a separately aligned operational grant after this task completes.

## Result — Coder Attempt 2026-10-14 (frozen first-failure)

Stable source snapshot: working tree `G:\RiceProgram\UnityResDB-clean`, shared
dirty state preserved; no Git mutation. Writer released after the first frozen
fixture failure. Functional verdict: `INCONCLUSIVE`. Evidence status: `PARTIAL`.

Implemented the bounded source/generated slice: `resdb-memory-incident-evidence-v1`
collector with exact bound Unity/Service/Worker PID plus process-start identity,
Windows `GetPerformanceInfo` page-to-byte conversion for available physical and
system commit used/limit/remaining, 2,000ms periodic rate limit, fixed 32-entry
ring, baseline/latest/extrema/counters, nullable unavailable values, and a
32,768-byte canonical bound. Service and Worker retain separate first-observed
cancellation domains; existing terminal result/publication/cleanup remains
authoritative. Actual fixture output recorded `MEMORY_INCIDENT_BOUND` 16,085
bytes (41 samples, ring 32, SHA-256
`db566cbd7919c2f12f7cb289994125fb3049d1812f1e54c29a3c69748e0721e5`) and
actual Service success/cancel/probe entries of 3,208/3,422/3,098 bytes.

Touched for this attempt: `MemoryIncidentEvidence.cs`,
`MemoryIncidentEvidenceContractTests.cs`, `FastFullRebuildProduction.cs`,
`FastFullRebuildCoordinator.cs`, `SourceEpochProductionWorkerSession.cs`,
`IndexWorkerRuntime.cs`, `ProductionProjectService.cs`,
`ExternalControlAdapter.cs`, `Program.cs`, the project `.csproj`, and
`scripts/Run-Contract-Tests.ps1`. These paths already contained unrelated dirty
work; no unrelated edits were cleaned, reset, or attributed to this attempt.

Checks: an initial direct `dotnet build ... --no-restore --no-incremental`
Harness command exited 1 with 4 compile errors; a second direct invocation exited
1 with 1 compile error; a third direct invocation exited 0 with 0 warnings. These
three commands wrote only existing G-drive `FixtureProject/Library/ResDB/poc`
build outputs and did not provide the runner's persistent-environment evidence.
The required runner then started at approximately 17:53 CST with
`Run-Contract-Tests.ps1 -Selector focused-memory-incident-evidence
-HardTimeoutSeconds 550 -RunId task095-dev01`; locked Harness and Production
restore/build both passed (0 warnings), then the frozen primary fixture chain
stopped at the first failure: `11/12` fixtures passed and
`actual_control_editor_close_first` failed with `NullReferenceException`.
The wrapper subsequently emitted its bounded stderr handling error at script
line 505 and exited nonzero. No retry, repair, Unity/MCP launch, runtime,
consumer, device, release, or Verifier run was performed.

Passed entries: bounded 2s/ring/extrema/size, nullable clock/probe faults,
system counter arithmetic, exact identity reuse/exit, first-cancel domains,
actual Service success/cancel/probe/output paths, actual Worker guard cleanup,
and actual user-cancel control. Not run after first failure: remaining budget
fixture and any adjacent `focused-worker-memory-policy` suite. The runner's
environment checks were not reached for the three direct builds; no claim is
made about their persistent-environment delta. Existing dirty/generated state
and all prior evidence remain untouched.

Completed: bounded source/generated implementation and one first-failure frozen
acceptance attempt; source Result is PARTIAL and writer is released.
Next actor: Planner/User.
Next action: decide whether to authorize a narrowly scoped repair/recheck for
the editor-close fixture; do not infer release or runtime safety from this
partial evidence.

## Result — Coder Attempt 2 2026-10-14 (editor-close repair, frozen first-failure)

Attempt 1 remains immutable and unchanged. Attempt 2 was authorized only for
the `actual_control_editor_close_first` NullReference and its direct production
wiring. The fixture now writes a protocol-valid `ExternalEditorSession` in
`closing` state using the exact current process PID/start identity. The direct
production observation path now records `editor_close_observed` and invokes the
existing coordinator `RequestCancellation()` before `EditorClosed()`, preserving
the existing draining lifecycle and first-source semantics. No collector,
memory policy, other fixture, or unrelated dirty file was redesigned.

The first Attempt 2 runner after fixture-only repair reached the targeted case
and exposed the direct wiring gap: `actual_control_editor_close_first` failed
with `InvalidOperationException: Production control source was guessed or
unavailable`. That check was not treated as a new task; the narrowly authorized
production call above repaired it. The final safe-runner command was:

`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-memory-incident-evidence -HardTimeoutSeconds 600 -RunId task095-attempt2-final`

Harness and Production locked restore/builds passed with zero warnings and
runner-owned G-drive evidence under
`.codex-artifacts/unityresdb-validation/runs/project-service/task095-attempt2-final`.
Primary fixtures reached `12/13` and the repaired editor-close entry passed.
The first subsequent failure was the pre-existing budget fixture:
`actual_worker_budget_source_cleanup` failed with
`Rice.UnityResDB.ProjectService.ProjectServiceContractException: Index Worker
immutable control file already exists`. The runner then emitted its bounded
stderr wrapper error at script line 505 and exited nonzero. The focused chain
stopped there; no automatic Attempt 3 and no adjacent
`focused-worker-memory-policy` run occurred.

Attempt 2 functional verdict: `INCONCLUSIVE`. Evidence status: `PARTIAL`.
Attempt 2 changed only the direct editor-close fixture and wiring in
`MemoryIncidentEvidenceContractTests.cs` and `ExternalControlAdapter.cs`.
Observed final hashes: bounded record 16,085 bytes,
`adffb4b7ac0efce6273ae09ecc2a7312d3af41d43079b1b8cb16e0197e07aa52`; Service
success 3,216 bytes,
`ab11fc319abcede8cfa3225f4e2011df50ba6f4242653f9c9a425a968327509d`;
cancel 3,432 bytes,
`f434ee1dd62a37505492615824f6ac7c869afc0477bc0ecf24cb59332d922edb`;
probe 3,098 bytes,
`458f97586bb3fa72655b1a3da8bf208b061e130ea762091848fb48f0c82edd92`.

Completed: authorized editor-close repair and one final bounded frozen chain;
targeted fixture passes, later out-of-scope fixture blocks completion, writer
released.
Next actor: Planner/User.
Next action: decide whether to authorize a separate narrowly scoped repair for
the budget fixture; do not infer full focused completion or runtime safety.

## Result — Coder Attempt 3 2026-10-14 (budget fixture repair)

User authorized this bounded repair/recheck after Attempt 2. Attempts 1 and 2
above remain immutable. The original failure was
`actual_worker_budget_source_cleanup: ProjectServiceContractException:
Index Worker immutable control file already exists`. Its exact cause was
fixture setup: `ActivationHarness.WriteHandoff()` already published the
immutable handoff, then the budget fixture changed its `RunBudget` and attempted
a second publish to that same owned path. No product writer weakening or
cleanup/reset was needed. The helper now takes an optional `RunBudget` with the
unchanged null default and supplies it to the original production `Create()`;
the budget fixture supplies its expired budget before the single immutable
write. Its Worker/terminal/cleanup assertions remain unchanged.

Attempt 3 changed only these source files under the ProjectService source root:

- `MemoryIncidentEvidenceContractTests.cs`:
  SHA-256 `4d2e61bb72f5d0f34d8ac4a297ee4f894c19954c2d70527025b95d43e9f39e26`.
- `FullRebuildV2ActivationContractTests.cs` (direct shared fixture setup helper):
  SHA-256 `e38af2e0a429ae49fb4c6a5190c8bca486a99f63157cdef97a6fe6e930028adc`.

No collector, cancellation schema, editor-close production wiring, policy,
other fixture, or frozen runner was altered in this attempt. This Result append
is the only documentation change. No development check rerun was necessary
before the frozen chain.

Frozen commands, both through the existing environment-safe owned runner:

1. `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-memory-incident-evidence -HardTimeoutSeconds 600 -RunId task095-attempt3-primary`
   exited **0**, primary **13/13**, elapsed **43,182ms**.
2. After primary completion, the remaining total budget was535s:
   `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-worker-memory-policy -HardTimeoutSeconds 535 -RunId task095-attempt3-adjacent`
   exited **0**, original memory-policy **22/22**, elapsed **48,694ms**.
   This existing named selector also dispatches its existing failure-attribution
   cases, **15/15**; no additional selector or assertions were introduced.

Both runs independently performed pinned locked restores and actual Harness
and Production Release/win-x64 dependency graph builds with zero warnings and
zero compiler errors. Both bind exactly the same stable implementation source
snapshot **`95428a1e60b2fa4c204aa071bf502b4d70cbad0d49180f847c40e0f7ead45058`**.
Both evidence receipts report `persistent_environment=unchanged`,
`original_error=none`, `cleanup_outcome=removed`, `cleanup_error=none`. The
wrapper stderr failure did not recur because both child runs passed; no claim
is made that its earlier failure handling was repaired. Run artifacts were
cleaned by the existing owned runner; durable evidence stays on G drive under
`.codex-artifacts/unityresdb-validation/evidence/project-service/`:

- `task095-attempt3-primary/result.json`: **2,119 bytes**, SHA-256
  `529f03f4df985a92f95e6fb6bad2b45196af0ebbd92c5fd535acd309987c254b`,
  completed `2026-10-14T10:35:34.6585792Z`.
- `task095-attempt3-adjacent/result.json`: **9,062 bytes**, SHA-256
  `8eade820b42d8fb928ab2875ead304077699328175cc88df3032c13863543eff`,
  completed `2026-10-14T10:36:44.4389079Z`. Its evidence directory also retains
  the existing runner's15,544-byte full build/suite transcript and four dotnet
  logs. No direct `dotnet` invocation occurred during Attempt 3.

Actual generated primary entries covered the production
`ProductionFastFullRebuildJob.RunAsync` admission/launch/wait/terminal collector,
real child Worker success and cancel, nullable diagnostic probe and output
failure preservation, the real `ReadFastResult` and bound incident reader,
actual Service terminal acknowledgement, actual Worker resource guard failure,
production User Cancel and Editor closing control paths, and actual expired
Worker budget terminal source plus cleanup. Deterministic probe/clock fixtures
also passed2s rate limiting, fixed32 ring, baseline/latest/extrema,32768-byte
canonical admission/refusal, system commit pages/units/invalid overflow,
exact PID-start mismatch/missing handling, and first cancellation/domain
retention with concurrent observations. The previously failed budget fixture
now reaches actual `FastFullRebuildWorkerProcess.RunAsync`, returns2 with
`stop_budget_expired` and `run_budget_expired`, preserves active generation,
removes candidate staging and completes through the Service terminal consumer.

Generated bound record: **16,085 bytes**,41 samples with32 ring entries,
SHA-256 `49b19f55222608a3460ff3ff7553c65545d1d8ac9e75facd6569d32fc0dc8241`.
Service success/cancel/probe records were3,218/3,432/3,098 bytes. They truthfully
reported `partial` for unavailable bound role observations in the generated
environment; a generated PASS does not make those records complete evidence
about a real Unity Editor. The existing memory-policy suite confirms retained
profile hashes/thresholds and its normal/recovery Worker/Service/lifecycle/timing
consumers; candidate hash remains
`7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`.

Functional verdict for this source/generated check chain: **PASS**.
Evidence status: **WARNING** pending independent Verifier and operational gates.
NOT RUN: Unity/MCP/BatchMode, real project/resource observations, real process
incident/crash/root-cause proof, Runtime release/install/activation, full index
or performance acceptance, broad regression, Git/env mutation, cleanup of
protected state or AIServer Memory/Wiki. Earlier direct-build and first-failure
history is not reclassified by this passing attempt.

Completed: one authorized narrow budget fixture/setup repair and one passing
frozen primary plus named adjacent chain. Stable snapshot above; writer released.
Next actor: independent `resdb.verifier.deep` through parent Planner.
Next action: perform the declared read-only review of this stable source and
attributable evidence; no repeated tests or runtime actions are authorized.

## Result — Independent Verifier Attempt 3 review 2026-10-14

Profile: `resdb.verifier.deep`; execution mode `subagent`; read-only review after
the stable Coder Result and writer release. No files, source, evidence, tests,
Unity, Runtime or repository state were modified by the Verifier.

Evidence bindings are self-consistent: primary receipt `task095-attempt3-primary`
13/13, exit0, 43,182ms, SHA-256
`529f03f4df985a92f95e6fb6bad2b45196af0ebbd92c5fd535acd309987c254b`; adjacent
receipt `task095-attempt3-adjacent` 22/22 plus its existing failure-attribution
15/15, exit0, 48,694ms, SHA-256
`8eade820b42d8fb928ab2875ead304077699328175cc88df3032c13863543eff`.
Both use source snapshot
`95428a1e60b2fa4c204aa071bf502b4d70cbad0d49180f847c40e0f7ead45058`, locked
Harness/Production Release/win-x64 graphs with zero warnings/errors,
`persistent_environment=unchanged`, and owned cleanup removed.

The Verifier confirmed real production coverage: `ProductionFastFullRebuildJob`
collector construction for MetaCoverage v2, prelaunch/admission, Worker
launch/wait periodic and terminal-postexit observations, exact PID/start binding,
Windows `GetPerformanceInfo` page-to-byte conversion, direct result/incident
reader, Service terminal acknowledgement and Worker cleanup. Editor-close,
expired-budget and probe/output failure fixtures retain real production entry
points and their original assertions. The generated record is 16,085 bytes with
41 samples and a 32-entry ring; partial unavailable role observations remain
explicit. No assertion weakening or skipped primary fixture was found.

**F-01 — P1 functional contract gap.** TASK-095 explicitly requires a versioned
governing `production-execution-profile` contract addendum defining
`resdb-memory-incident-evidence-v1`, system physical/commit units and remaining
arithmetic, fixed bounded sample meaning, exact bound-role identity and the
first-cancellation source/clock semantics. No such addendum is present in
`docs/contracts`; the existing profile contract contains TASK-094 memory policy
only. The task card and roadmap describe the intended meaning but do not make it
a governing contract. Source/generated tests therefore cannot close this frozen
acceptance criterion. Verifier verdict: **INCONCLUSIVE pending F-01**; evidence
status **WARNING**. No other functional blocker found.

FOLLOW-UP only: real Unity/process completeness, historical Unity crash/OOM and
cancellation causality, Runtime/release/performance and broad regression remain
NOT RUN/WARNING. The earlier direct-build environment-evidence gap remains an
immutable historical limitation and is not retroactively passed by Attempt 3.

Completed: independent frozen-scope review; reviewer released.
Next actor: User/Planner.
Next action: decide whether to authorize a bounded governing-contract addendum
for F-01, followed by a finding-only recheck; do not change source or rerun the
operational Full Rebuild before that decision.

## Result — Coder Attempt 4 2026-10-14 (F-01 governing-contract addendum)

User authorized a documentation-only closure of Verifier finding F-01. The
governing contract now contains the dated subsection
`TASK-095 bounded memory-incident evidence addendum — 2026-10-14` in
`docs/contracts/production-execution-profile-v1.md`. It defines
`resdb-memory-incident-evidence-v1`, the existing Full Rebuild v2 diagnostic
scope and one owned terminal sidecar boundary, 2,000ms monotonic periodic rate
limiting, a fixed maximum 32-entry ring plus baseline/latest/extrema/counters,
and a maximum 32,768-byte canonical UTF-8 record.

The addendum defines exact bound Unity/Service/Worker PID and process-start
identity, separate nullable Working Set/private values and explicit unavailable
reasons; Windows `GetPerformanceInfo` page-to-byte physical/commit units and
remaining-commit arithmetic; separate Service/Worker monotonic clock domains;
first cancellation source/stage/domain retention, recognized source values,
unknown fallback, and no cross-domain global ordering. It also states that
probe, sampling, serialization, and write failures remain partial/unavailable
secondary evidence and never mask initiating outcomes, trigger cancellation,
alter active generation, or claim complete evidence.

The addendum explicitly leaves TASK-094 limits, policy values, profile tuples,
configuration hashes, historical requests/results/receipts and all Runtime,
release, installation, activation, Unity, and real-project gates unchanged.
No source, generated fixture, memory policy, editor-close wiring, or historical
Result was edited. Changed files for Attempt 4 are only this task card and
`docs/contracts/production-execution-profile-v1.md`.

Documentation-only checks:

- `rg -n -C 2 'TASK-095 bounded|resdb-memory-incident|2,000ms|32,768|GetPerformanceInfo|separate monotonic|unknown|TASK-094 limits' docs/contracts/production-execution-profile-v1.md`
  found every required addendum term.
- `git diff --check -- docs/contracts/production-execution-profile-v1.md`
  exited 0; no whitespace error was reported (Git emitted only its existing
  LF-to-CRLF advisory).
- No build, test, Unity, MCP, Full Rebuild, release, install, environment, Git
  mutation, or broad scan was run. The implementation source snapshot remains
  `95428a1e60b2fa4c204aa071bf502b4d70cbad0d49180f847c40e0f7ead45058`.

The governing contract file is 20,078 bytes with SHA-256
`47f228ec8fd3d76db1c04281ce477258eab850098bfcad8c4e1ebad7568dcd25`.
F-01 is closed at the contract layer. Functional verdict for this bounded
addendum: **PASS**. Evidence status remains **WARNING** for the previously
recorded source/generated and operational boundaries; no claim is made that
real Unity or crash/root-cause acceptance ran.

Completed: versioned governing TASK-095 addendum and documentation checks;
writer released.
Next actor: independent `resdb.verifier.deep` (finding-only, read-only).
Next action: verify F-01 closure against this addendum without modifying files
or rerunning tests.

## Result — Attempt 4 finding-only Verifier review 2026-10-14

Profile: `resdb.verifier.deep`; read-only review of the original F-01 only.
No tests, build, restore, Unity, Runtime, source or evidence were changed or
rerun.

Verdict: **PASS / COMPLETE** for F-01. The dated governing addendum at
`docs/contracts/production-execution-profile-v1.md:278-329` defines
`resdb-memory-incident-evidence-v1`, exact scope and terminal sidecar boundary,
2,000ms monotonic sampling, max-32 ring plus baseline/latest/extrema/counters,
the 32,768-byte canonical UTF-8 bound, exact Unity/Service/Worker PID and
process-start identities with nullable Working Set/private bytes and unavailable
reasons, and Windows `GetPerformanceInfo` page-to-byte physical/commit units
with valid remaining arithmetic.

It fixes the separate Service/Worker monotonic clock domains, first cancellation
source/stage/domain, unknown fallback and no cross-domain global ordering.
Probe, sampling, serialization and write errors are partial evidence only and
cannot mask the initiating outcome, cancel the run, alter generation or claim
complete evidence. TASK-094 limits/profile tuples/configuration hashes and old
results/receipts remain unchanged.

Contract bytes: **20,078**; SHA-256
`47f228ec8fd3d76db1c04281ce477258eab850098bfcad8c4e1ebad7568dcd25`, matching
the frozen Coder Result. The changed-file claim (contract plus task record) is
consistent with the bounded status read; other dirty files are pre-existing and
untouched by this review.

Remaining limits are unchanged: source/generated evidence is not real Unity
process completeness, historical crash/OOM/cancellation causality, Runtime
release/installation, performance or operational acceptance. These remain
`WARNING`/`NOT RUN` and do not block this source/generated task closure.

Completed: original F-01 finding-only recheck; reviewer released.
Next actor: User/Planner.
Next action: preserve TASK-095 as DONE and decide separately whether to plan an
operational diagnostic or Full Rebuild attempt; no automatic run or repair.
