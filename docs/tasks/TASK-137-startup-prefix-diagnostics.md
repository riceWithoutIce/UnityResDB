# TASK-137: Startup prefix aggregate diagnostics

## Status

SOURCE FUNCTIONAL PASS / EVIDENCE WARNING — 2026-10-21. Independent read-only
review complete; source diagnostic slice closed with the evidence limits below.
User authorized temporary source instrumentation
with “好的 同意” after the TASK-136 read-only diagnostic design. No consumer
installation or real-project run is authorized by this source task.

## Execution Profiles

- Execution mode: subagent; no cross-session dispatch.
- Coder: resdb.coder.deep, sole source writer.
- Verifier: resdb.verifier.deep, independent read-only after stable Coder result.
- Reasoning: inherit main session at dispatch; no separate override.
- Selection reason: observations span startup, concurrent status and durable I/O.
- Actual model/reasoning visibility must be reported honestly in Results.

## Hypothesis and objective

TASK-136 reaches the common processed prefix approximately 92–123 seconds
later than TASK-132. Manifest baseline grew 48.119 seconds and manifest
preparation 51.839 seconds; nested component times are not additive wall time.
Low available memory, filesystem waiting and downstream backpressure remain
confounders. New status persistence inside progress.sync is a structural
candidate with no measured lock/flush duration. Root cause remains INCONCLUSIVE.

Add opt-in bounded in-memory aggregate diagnostics sufficient to discriminate
Inventory/proof/boundary, manifest preparation, first dispatch/provider and
status lock/durable I/O. Instrumentation is observational, not an optimization.

## Scope and constraints

- Continue the unverified parent draft in StartupPrefixDiagnostics.cs,
  FastFullRebuildProduction.cs, FastFullRebuildCoordinator.cs,
  SourceEpochProductionWorkerSession.cs and IndexWorkerProtocol.cs.
  The draft is incomplete and is not a stable accepted implementation.
- Direct instrumentation dependencies, narrow tests, selector wiring and guarded
  validation scripts may change as necessary. Preserve all pre-existing dirty
  source, config, fixture and evidence. Retain a pre-edit task snapshot.
- Default off, explicit process-only opt-in. Off path must preserve existing
  behavior and avoid CPU sampling, timing allocations and extra persistence.
- Measure elapsed/CPU at meaningful aggregate phase boundaries. CPU is process
  cumulative CPU, not per-thread cost or blocked time. Avoid per-file CPU probes.
- Inventory remains zero-content: count signatures/sizes only; do not read
  source/meta bodies just to fingerprint or instrument Inventory.
- Capture enumeration/sort, presence/identity capture and initial proof/boundary
  work; manifest collection/meta counts/observed bytes; first dispatch and first
  ordinary provider completion; relevant existing queue/capacity snapshots.
- Measure progress lock wait by actual callback kind, snapshot construction,
  status write, durable Flush and replace/move (including retry). Retain lock
  order, synchronous durable phase/ack/terminal semantics and status sequence.
- Bounded aggregates/milestones, explicit partial/missing/CPU semantics,
  source/binary/request/result/config/profile/scope binding sufficient for later
  comparison. One owned diagnostic receipt at terminal; no per-resource writes.
  Diagnostics failure must not replace initiating result or skip cleanup.
- No fix for suspected lock coupling, tuning, behavior change, schema weakening,
  source resource reads in consumer, Unity/MCP, install/publish/commit/push, or new
  1800-second Full Rebuild. Prefix experiment execution is a separate gate.

## Acceptance and verification

1. Production and Harness compile independently using existing guarded tooling,
   isolated outputs/locked dependencies and process-only SDK settings. Force
   DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false before any SDK entry; preserve persistent
   User/Machine environment and existing local-only state.
2. Narrow meaningful focused fixtures prove default-off behavior; aggregate and
   partial terminal receipt binding; unchanged cancellation/terminal ordering;
   slow status writer lock attribution; diagnostics failure containment; actual
   startup/manifest integration, without consumer/Unity or representative claims.
3. Up to two focused selectors with 300-second budgets each, including required
   direct regressions; routine compile/wiring corrections within this grant.
   Preserve every failed run. Stop on semantic conflict/protected-state impact;
   notify User if any check exceeds 10 minutes before further checks.
4. Stable Coder Result lists changed files, actual entries tested, source hashes,
   logs/exit codes and limitations. Independent Verifier then checks frozen
   requirements and evidence once, read-only, without running tests or contacting
   Coder. Parent appends consolidated verdict and returns findings to User.

## Handoff

Completed: task contract frozen; unverified draft handed to Coder.
Next actor: Coder
Next action: finish aggregate instrumentation and bounded local verification.

## Coder Result — 2026-10-21

Functional verdict: PASS (bounded source/contract checks).
Evidence status: WARNING (execution deviation below; no representative run).

Actual model/reasoning: native inheritance, no override. This Coder's exposed
metadata does not identify the actual model/reasoning values; they are not
invented from the routing Profile.

### Stable implementation

- Process-only opt-in `RESDB_STARTUP_PREFIX_DIAGNOSTICS=1` or `true`; default off.
  The off path creates no diagnostic object/receipt, samples no additional CPU,
  allocates no timing scopes and calls no additional Stopwatch probes. It retains
  the existing synchronous status write/lock order and durable phase/ack/terminal
  sequence. This task makes no optimization or suspected-lock-coupling fix.
- Inventory enumeration/sort and total capture have aggregate elapsed/process CPU
  spans. Presence/identity capture use elapsed-only aggregates, with no per-file
  CPU probes. Signature byte lengths are observed from existing identities;
  Inventory still reports zero source/meta content bytes read.
- V2 configuration/fence and initial proof are measured separately. Initial
  Inventory proof identity binds the receipt. The real lazy manifest Publish has
  an inclusive elapsed/process CPU span, record classification counts and
  observed source/meta read bytes. Existing four preparation component spans are
  attached instead of pretending that nested timings are independent wall time.
- First route dispatch, actual first ordinary provider FileCompleted (before
  route finalization/bridge completion), first completed route, first completed
  ordinary route and terminal milestones include bounded existing queue/capacity
  snapshots where available. No per-resource snapshot history is retained.
- Actual progress callback kind/phase identifies lock wait; snapshot construction,
  status serialization/write total, Flush(true), and Replace/Move are aggregated.
  Replace duration includes existing sharing retries. Failed operations retain
  elapsed duration and incomplete counts. A timing callback cannot replace the
  initiating error or skip the original temp-file cleanup.
- At terminal, after authoritative result persistence, one owned receipt is
  attempted. It binds handoff SHA, actual result file SHA, loaded primary assembly
  SHA, configuration/profile/scope/binding/fence, execution limits and memory
  admission; it carries source digest provenance, OS/runtime/processor summary,
  missing/partial semantics and hard bounds (128 spans, 16 milestones, 256 KiB).
  Source SHA is explicitly process-supplied and requires its matching build
  manifest; unavailable source or Inventory identity remains partial. This is not
  an independently verified binary dependency closure. Diagnostic output failure
  preserves the result and cleanup.

Changed source/wiring files (relative to the Coder pre-edit draft, not Git HEAD):
`StartupPrefixDiagnostics.cs`, new `StartupPrefixDiagnosticsContractTests.cs`,
`FastFullRebuildProduction.cs`, `FastFullRebuildCoordinator.cs`,
`SourceEpochProductionWorkerSession.cs`, `SourceEpochWorkerGate.cs`,
`IndexWorkerRuntime.cs`, `IndexWorkerProtocol.cs`, `Program.cs`,
`UnityResDB.ProjectService.Poc.csproj`, and `scripts/Run-Contract-Tests.ps1`, under
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/` (source files are in
`src/UnityResDB.ProjectService.Poc/`). The task card and owned evidence/wrapper
were also written. `ProductionManifestScanner.Path.cs` was copied but not edited.

Stable validation source SHA-256:
`0eff309bd019c7dad33a65e7b8679194d79105b8a292e3abe5b311df14df75ac`.
Both passing selectors and their before/after guards bind this identical digest.
Per-file hashes and pre-edit paths:
[task-source-manifest.json](../../.codex-artifacts/task137-startup-prefix-20261021/task-source-manifest.json).
Review delta:
[task-delta.patch](../../.codex-artifacts/task137-startup-prefix-20261021/task-delta.patch)
(new fixture is listed in the manifest and read directly).

### Executed checks and retained failures

Entry: `.codex-artifacts/task137-startup-prefix-20261021/run-focused.ps1`, which
wraps the real guarded `scripts/Run-Contract-Tests.ps1`, forces the process SDK
setting before SDK entry, verifies persistent User/Machine environment and source
digests, and restores its process variable. Harness and Production dependency
graphs use independent locked restores/outputs; Production builds the real
Sidecar graph without Harness references.

| RunId | Selector / budget | Result | Outer elapsed |
| --- | --- | --- | --- |
| task137-startup-a | focused-startup-prefix-diagnostics / 300 s | FAIL: Harness Program local-name collision; no fixture executed | 27.974 s |
| task137-startup-b | same selector / remaining 240 s | Both graphs compile; fixture FAIL: new receipt validator rejected existing success reason `SourceEpochReason.None == ""` | 51.372 s |
| task137-startup-c | same selector / remaining 200 s | Both graphs compile; 4/6 fixtures, then generated cancel fixture parent-directory omission | 49.213 s |
| task137-startup-d | same selector / remaining 150 s | PASS: both graphs, 6/6 fixtures | 50.555 s |
| task137-regression-a | focused-full-rebuild-failure-attribution / 300 s | PASS: both graphs, 19/19 primary + 10/10 direct run-control fixtures | 97.002 s |

The first selector's guarded development checks total 179.114 s; its 300-second
allowance was not reset by routine compile/schema-wiring/fixture corrections.
Every guarded run records unchanged source digests and persistent environment.
No agreed assertion was removed or weakened; the diagnostic success-reason rule
was aligned with the existing product outcome/reason contract.

The 6 startup fixtures actually execute:

1. Off/on real Fast Worker over a generated three-resource project, production
   Inventory/proof/manifest/ordinary provider integration, unchanged result counts,
   absence of the off receipt and bound enabled terminal receipt.
2. Aggregate overflow bounds, missing CPU and interrupted scope semantics.
3. A controlled blocked status writer proving callback-specific heartbeat lock
   wait, plus existing durable-phase/cancellation-ack serialization regression.
4. A successful status with a throwing timing callback, followed by a real held
   status handle causing failed Replace/retries; partial elapsed, unchanged prior
   status and temp-file cleanup are asserted.
5. Pre-requested cancellation on the generated Worker: authoritative cancelled
   result, cancellation evidence, bound partial receipt and candidate cleanup.
6. An unwritable diagnostic target: successful authoritative result/publication
   and candidate cleanup remain successful while receipt output fails.

The 19 primary regressions include TASK-135 durable tail/ack/heartbeat serialization,
validation after drain, owned exit/lock/receipt/publication cleanup protection,
failure attribution and diagnostics failure containment. The 10 adjacent fixtures
cover explicit budget, cooperative expiry, failed/cancelled progress retention,
claimed live cancellation identity, and rejection of cancel after publication.
Exact fixture names appear in the retained logs; no Unity validation was run.

Outer command results/full transcripts/source manifests (including A/B/C failures):
`.codex-artifacts/task137-startup-prefix-20261021/<RunId>/`.
Canonical retained runner results:
`.codex-artifacts/unityresdb-validation/evidence/project-service/<RunId>/result.json`.
Successful synthetic work/output graphs were removed by the existing owned
cleanup, as recorded; retained receipts/transcripts are evidence, not a release.

### Execution deviation and limits

Before switching to the guarded runner, Coder mistakenly made three direct
`dotnet build --no-restore` development invocations, using only an MSBuild property
for DOTNET_ADD_GLOBAL_TOOLS_TO_PATH rather than forcing the process environment.
These used existing `FixtureProject/Library/ResDB/poc/*/artifacts` output roots.
The initial draft's method-group/ToMicroseconds compile failures were retained in
the conversation; the later direct failure is in `production-build.log`.
These invocations are **not qualifying validation evidence**. No prior persistent
environment snapshot or output backup exists for them, so unchanged persistent
environment and untouched pre-existing generated outputs cannot be retroactively
asserted. No blind rollback/cleanup was attempted. This deviation is also retained
in `preliminary-validation-deviation.json`.

Coder copied the touched draft files before source edits, and IndexWorkerRuntime
before its narrow callback edit. The existing runner script's pre-edit copy was
missed; its original is transparently inverse-reconstructed from the three
selector insertions and marked as such in the source manifest. It is not claimed
to be a contemporaneous snapshot. Other pre-existing source/config/fixture state
was preserved; no broad diff/reset/stage/commit occurred.

No consumer project reads, Unity/MCP launch, installation, real Full Rebuild,
prefix experiment or performance acceptance was performed. Synthetic lock waiting
proves an observable mechanism only; historical TASK-132/TASK-136 root cause
remains INCONCLUSIVE. The source/binary/receipt design does not independently
measure historical machine competition, or establish representative speedup.

Completed: opt-in aggregate instrumentation and bounded local checks are stable;
all failed checks and the execution deviation are retained.
Next actor: Verifier
Next action: one independent read-only review of the frozen task, stable source
manifest, exact executed entries and retained evidence; no test rerun or Coder
contact. Parent appends the consolidated verdict and returns findings to User.

## Independent read-only verdict — 2026-10-21

Functional PASS for the frozen source diagnostic slice / Evidence WARNING.
No blocking product finding within this scope; review stops here. Source remains
frozen. No SDK, test rerun, consumer access, Unity/MCP, install, cleanup or real
prefix experiment was performed by Verifier.

Verifier matched the 11 changed files and existing pre-edit copies to the task
manifest (SHA-256 `30f967e6a8c009be876345190b20059381a24018feb36037b0baaa97dba3f11f`).
Each passing run's 389-file source-input manifest independently recomputes to
`0eff309bd019c7dad33a65e7b8679194d79105b8a292e3abe5b311df14df75ac`
and matches current source. Startup D confirms 6/6; regression A confirms 19/19
and 10/10. Retained logs support independent Harness/Sidecar Production graphs
with zero warning/error output. The two selector budgets were respected;
startup A/B/C failures remain retained.

Reviewed behavior: default-off bypasses diagnostic object/scope/receipt and new
CPU/Stopwatch probes; zero-content Inventory and real proof/config/fence/lazy
manifest paths are instrumented; first ordinary provider milestone occurs at
actual FileCompleted before identity/meta finalization. Status observation keeps
the existing sync lock and durable sequence path. Aggregates capture actual
callback kind, snapshot, serialization, failed Flush and retry-inclusive
Replace/Move; callback failure does not skip original temp cleanup. Receipt is
attempted after authoritative result persistence and binds actual result,
handoff, primary assembly, configuration/profile/scope/fence and Inventory proof.
Process CPU and inclusive/nested elapsed semantics, missing values, incomplete
counts and bounds are explicit. Source SHA is supplied, not independent proof
of full binary dependency closure.

Consolidated evidence matters returned to User:

1. Early three direct builds violated the isolation/environment requirement.
   Later guarded before/after checks cover only their own intervals. No baseline
   exists to prove earlier persistent environment or existing FixtureProject
   outputs unchanged. Do not claim all protected state passed, and do not blindly
   roll back or clean without attributable evidence. No demonstrated product
   data damage was found, so this remains WARNING rather than product BLOCKER.
2. Runner pre-edit content was inverse-reconstructed, not contemporaneously
   captured. Its current selector changes and passing source are consistent with
   scope; another test run cannot repair this historical evidence gap.
3. Evidence correction to the Coder's startup-b explanation: the authoritative
   command result/log says `Off path persisted a receipt.` and `0/6`. The empty
   success-reason explanation above is Coder attribution, not independently
   reproduced cause. Current validator is consistent with the existing success
   contract and D's explicit off/on fixture passes. Preserve original failure
   records and that distinction.

Actual model/reasoning values were not exposed to Verifier; native inheritance
was used with no override, and no value is inferred from Profile names.

Historical TASK-132/TASK-136 root cause remains INCONCLUSIVE. Synthetic lock
waiting validates mechanism/observability, not the historical slowdown or a
representative speedup. Installation, controlled real prefix, Full Rebuild and
performance acceptance remain NOT RUN. Before a controlled prefix experiment,
align its exact target, equal-work controls, budget, stop conditions and any
delivery/operational authorization separately. No new real run is authorized.

Completed: diagnostic source implementation and bounded verification reviewed;
slice closed with the execution/evidence deviations explicitly retained.
Next actor: User / Planner
Next action: decide whether to accept these evidence limitations and freeze a
bounded controlled prefix experiment; no automatic install or run.
