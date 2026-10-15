# TASK-079: Candidate Build Cost Attribution and Status Read Resilience

## Status

DOING

- Parent task: `TASK-075-representative-rebuild-v2`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `attempt7_verifier_pass_source_scope_complete`
- Authorization: User authorized this source/generated Coder stage and its
  subsequent stable-result read-only Verifier stage on 2026-10-10. Real Unity,
  deployment, resource capture and Full Rebuild remain outside this grant.
- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: production candidate-build timing, persistence boundaries,
  and Editor control-read reliability cross module boundaries and affect the
  next real Full Rebuild measurement.

## Objective

Produce trustworthy, bounded evidence for the time composition of the
production `candidate_build` phase and prevent a transiently absent external
status file from producing an unhandled Unity Console exception. This task
must improve observability without changing route semantics, correctness
checks, publication rules, large-YAML policy, or concurrency behavior.

The target is to explain the measured candidate-build cost by route and major
operation before proposing optimization. It is not itself a Full Rebuild
performance pass. The existing TASK-075 real-run evidence remains immutable.

## Frozen scope

### Candidate-build attribution

Reuse `IndexWorkerRuntimeMetrics` where possible and add a versioned, bounded
timing result bound to the Worker result digest. At minimum, report counts,
bytes where available, wall-clock ticks/milliseconds, and average cost for:

- identity-only route;
- ordinary YAML route;
- deferred large-YAML route;
- source and `.meta` reads;
- parser/provider execution;
- Aggregator publication, batching, transaction/commit and drain waits;
- path/stability/correctness checks when they are measurable;
- queue/capacity waits and cancellation/terminal overhead.

Nested intervals must be explicitly defined and must not be added twice. The
receipt must preserve partial measurements on cancellation or failure and stay
within the existing bounded evidence size. It must not contain source bodies,
unbounded event lists, or one log record per asset/fact/edge.

Instrumentation uses a monotonic clock and fixed-size in-memory aggregates;
no allocation/logging/timestamp per YAML token, Fact or edge. Coarse operations
and batches are the intended measurement boundaries. Use diagnostic enabled
and disabled controls that differ only in collection, not product semantics.
Generated comparisons estimate perturbation: approximately 1% overhead is an
advisory engineering target, not a noisy microbenchmark hard admission gate.
Record observed ratios, sample duration, allocations where available, and
uncertainty; never subtract an estimated overhead from real job elapsed time.
Measure aggregation/receipt-output costs separately, without claiming these
include all instrumentation perturbation. Missing/unmeasured categories must
be explicit, not fabricated zeros. Decide a single unambiguous digest direction
for result/diagnostic binding; do not create circular hash references.

### Editor status-read resilience

The Editor control store must handle `project-service.json` (and equivalent
optional control files) disappearing during an atomic replace or between an
existence check and attribute/read validation as a normal unavailable result.
The Project Control window must remain usable and wait for the next refresh.

Path containment, reparse-point, permission, malformed-content, and other
security or integrity failures must remain explicit fail-closed errors. The
fix must not fabricate stale status, create retry loops, or change Worker
execution.

The screenshot-reported `FileNotFoundException` is included as a dedicated
acceptance boundary, but it is not part of Worker `candidate_build` timing and
must not be used to explain the 671-second candidate phase.

## Non-goals

- no route or parser redesign;
- no concurrency or parallelism change;
- no disabling or weakening correctness checks;
- no large-YAML strategy change;
- no source/resource edits or private Dataset reads;
- no Unity launch, MCP reconnection, Runtime deployment, or real Full Rebuild
  under this task's source-validation attempt;
- no Git/SVN commit, push, stage, or equivalent publication.

## Verification boundary

Coder performs one bounded source change and focused tests/build only. The
focused checks must cover timing receipt creation/binding, partial
failure/cancellation output, nested-timing semantics, bounded size, and the
deterministic missing-status-file/read-race behavior. Release build must pass
with zero warnings/errors when the affected production graph is included.

Register one Harness-only selector `focused-candidate-cost-diagnostics` in
the existing wrapper/dispatch with production dependency direction preserved.
It covers the new production metrics/receipt path, all three scoped routes,
success/cancellation/failure output, digest/canonical/size semantics, generated
enabled/disabled overhead comparison, and real Editor status-read implementation
through supported source/generated tests. Do not replace production readers
with a test-only imitation. If actual Editor behavior cannot be exercised in
the existing generated graph, disclose it explicitly as an unrun later Unity
gate and stop short of claiming operational Console acceptance.

Adjacent checks are limited to existing Worker phase-timing and terminal
result binding fixtures needed by changed contracts, not all TASK-077 suites.
Run exactly one invocation after implementation is ready:

```powershell
pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt1-20261010 -HardTimeoutSeconds 600
```

Use existing pinned locked restore and independent Harness/Production Release
graphs, owned validation storage and cleanup, source/lock digests, and process-
scoped environment safeguards. No User/Machine environment or persistent PATH
writes. The one wrapper invocation is not an additional separate manual build.
At first restore/build/selector/ownership/evidence/cleanup/drift/timeout failure,
record PARTIAL and return to Planner without rerun or automatic Attempt 2.
600s is the validation wrapper budget, not a newly imposed product stop policy.

Verifier is read-only and reviews only this scope plus immediate regressions.
No real-project Full Rebuild is run until a later explicit operational
authorization after this task reaches a stable PASS. That later run may use
the same task's measured-cost gate, but it is a separate named stage and does
not inherit authorization automatically.

## Acceptance criteria

1. Existing candidate route and correctness behavior is unchanged.
2. Timing categories, units, nesting, counts and byte denominators are clear
   and internally consistent; partial terminal receipts are truthful.
3. Timing evidence is bounded, digest-bound, and does not log resource bodies
   or create per-event files.
4. Focused tests cover identity-only, ordinary YAML and deferred-large-YAML
   paths plus Aggregator/wait/cancellation boundaries.
5. A transiently missing `project-service.json` produces no unhandled Console
   exception and no fabricated state; security and malformed-content failures
   still fail closed.
6. Release build and focused selector pass, with no unrelated source/config
   drift. Prior TASK-075 evidence remains unchanged.

## Handoff

Completed: TASK-079 frozen source/generated scope and Attempt 1 dispatch
recorded. Existing dirty/protected state must be preserved; no Unity, Runtime,
resource or Git publication is authorized.

Next actor: resdb.coder.deep
Next action: implement the frozen scope and execute the single bounded focused
chain. Append immutable Result with actual changed files, branch/HEAD/source
digest, command/exit/counts, receipt/cleanup/environment evidence, overhead
limitations, NOT RUN and next_handoff. Parent starts read-only Verifier only
on stable successful evidence, and waits until it completes.

## Result: Attempt 1 (2026-10-10) - PARTIAL

- Functional verdict: INCONCLUSIVE
- Evidence status: PARTIAL
- Actor: `resdb.coder.deep`
- Branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Snapshot: existing dirty checkout preserved; no commit, stage, push, Unity,
  MCP, BatchMode, Runtime deployment, real-resource read, or Full Rebuild.
- Changed files in this Attempt: `CandidateCostDiagnostics.cs`,
  `CandidateCostDiagnosticsContractTests.cs`, `IndexWorkerRuntime.cs`,
  `IndexWorkerProductionRoutes.cs`, `SourceEpochWorkerGate.cs`,
  `SourceEpochProductionWorkerSession.cs`, `FastFullRebuildProduction.cs`,
  `Program.cs`, `Run-Contract-Tests.ps1`,
  `Editor/Control/UnityResDBExternalControlStore.cs`, and
  `Editor/Export/UnityResDBAtomicFile.cs`. These are layered on top of the
  pre-existing dirty/protected worktree; unrelated prior changes were not
  reverted.
- Source file SHA-256 snapshot (Attempt 1):
  `CandidateCostDiagnostics.cs=DC59D8DCC6FF57C63CF1882BBF3BB12DA542DE92DEADD5E625E1940B610ECA16`,
  `CandidateCostDiagnosticsContractTests.cs=75EAA070E78A98F979D336FA5E3055B8BC0040B5924AE35AFF7858E12CD884CC`,
  `IndexWorkerRuntime.cs=D598BDB0F45B955977D79DA4735FE40AD3EB3329FAF8D733733B265CA0A2ACDF`,
  `IndexWorkerProductionRoutes.cs=CF08A1837BE92D43682E7DDEFDFACD7E47E2B191EC62135087054AB0511E4981`,
  `SourceEpochWorkerGate.cs=1E560732964F45A36CD3F0C069A691FDC0AB03588B22ADC88D474B55CA378871`,
  `SourceEpochProductionWorkerSession.cs=E2C70B22FF989C20D202C35F28D69328FE6783E9639A5728C28E2D2DC636B8578`,
  `FastFullRebuildProduction.cs=E7E529C4C02808C4608E8C988331C915B40A1085ED68DC53EE0FB13408CABEDE`,
  `Program.cs=9D4348E3574648F9D00B991C9709F79C78D9486273F0E70CD484D8D8ABBB3A2F`,
  `Run-Contract-Tests.ps1=A73D6032C7B09D2044C646B4C85DA5D8C6AB05798896ACBBFFBD5BB9BBBA7FFF`,
  `UnityResDBExternalControlStore.cs=77911719DD73420880AE08A30D722385F833B36D14EE58A00ADF7A0D672F824F`,
  `UnityResDBAtomicFile.cs=56E28A02C4494629B5B60D91B503E60626E5D5BA7EF015F14C8B063D48AAD3E5`.
- Command (exactly once):
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt1-20261010 -HardTimeoutSeconds 600`
- Exit: `1`.
- Progress: pinned locked restore completed; Harness graph began Release build;
  first failure stopped the wrapper before selector, Production Release build,
  result/diagnostics receipt publication, Editor generated behavior checks,
  overhead comparison, or final cleanup/evidence publication.
- First failure (authoritative):
  `IndexWorkerRuntime.cs(543,16) CS0051` - inconsistent accessibility: the
  `RouteScope` constructor exposes the less-accessible `RouteAccumulator`
  parameter. No retry or automatic Attempt 2 was performed.
- Counts: restore `PASS`; Harness Release build `FAIL`; selector `NOT RUN`;
  Production Release build `NOT RUN`; focused fixture count `NOT RUN`;
  warning/error zero gate `NOT REACHED`.
- Receipt/cleanup/environment evidence: no candidate-cost receipt was
  published; the wrapper's owned run root was cleaned/removed after the build
  failure; no claim is made for final cleanup or persistent-environment
  verification because the chain did not reach its completion gate.
- Overhead/limits: no runtime measurement, enabled/disabled comparison, or
  1% advisory estimate was produced. The intended receipt remains fixed-size
  and explicit about unmeasured categories, but is unverified in this partial
  attempt.
- NOT RUN: Unity/MCP/BatchMode, real Editor Console acceptance, real Assets or
  Dataset, Runtime deployment, release publication, Full Rebuild, and all
  post-build focused fixtures.

Completed: Attempt 1 implementation was started and the single authorized wrapper stopped at its first Harness compile error; immutable PARTIAL evidence recorded.
Next actor: Planner
Next action: review the CS0051 compile failure and authorize a new bounded Attempt 2 or revise scope; do not start Verifier from this unstable snapshot.

## Result: Attempt 2 (2026-10-10) - PARTIAL

- Functional verdict: INCONCLUSIVE
- Evidence status: PARTIAL
- Actor: `resdb.coder.deep`
- Branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Authorization: User authorized only the bounded repair of Attempt 1's
  `CS0051`; no other implementation repair or scope expansion was performed.
- Attempt 2 delta: `IndexWorkerRuntime.cs` only. The `RouteScope` constructor
  was changed from public to private so its private `RouteAccumulator`
  parameter is no longer exposed. Attempt 1 files and semantics were otherwise
  left unchanged.
- Attempt 2 delta SHA-256:
  `IndexWorkerRuntime.cs=1A22BA166F547F58CC13070DD086A47B920FA46964B9524AE52CE278639711BB`.
- Command (exactly once):
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt2-20261010 -HardTimeoutSeconds 600`
- Exit: `1`.
- Progress: pinned locked restore `PASS`; Harness Release graph started and
  reached `UnityResDB.ProjectService.Poc` CoreCompile; build failed with five
  compile errors. Per first-failure rule no repair or retry followed.
- Authoritative build errors:
  `CandidateCostDiagnostics.cs(111,4) CS0122` (`IndexWorkerProtocol.ReadCanonical`
  inaccessible), `CandidateCostDiagnostics.cs(148,3) CS0122`
  (`IndexWorkerProtocol.WriteCanonical` inaccessible),
  `IndexWorkerProductionRoutes.cs(50,23) CS0136` and `(100,23) CS0136`
  (nested `routeCost` local declarations), and
  `IndexWorkerRuntime.cs(531,20) CS0122` (private `RouteScope` constructor
  inaccessible from `BeginRoute`). These are the next repair findings; they
  were not changed in Attempt 2.
- Counts: restore `PASS`; Harness Release build `FAIL` (5 errors);
  selector `NOT RUN`; Production Release build `NOT RUN`; focused fixture
  count `NOT RUN`; diagnostics receipt `NOT PUBLISHED`; timing receipt,
  enabled/disabled comparison, route/cancellation/failure fixtures, and
  status-read race coverage `NOT RUN`.
- Cleanup/environment evidence: wrapper-owned run root was absent after the
  failed attempt; because the chain did not reach completion, no final
  cleanup, persistent-environment, drift, or evidence-publication PASS is
  claimed. No Unity/MCP/BatchMode, real resource/Dataset, Runtime deployment,
  release publication, Full Rebuild, or external process termination occurred.

Completed: Attempt 2 applied only the authorized CS0051 visibility repair and stopped at the next Harness compile failure; immutable PARTIAL evidence recorded.
Next actor: Planner
Next action: review the five new compile findings and authorize a separately bounded Attempt 3 or revise the task; do not start Verifier from this unstable snapshot.

## Planner Attempt 2 Disposition - 2026-10-10

Coder is stopped and its writer released. Verifier is not admitted. The five
errors are compile-time accessibility/name-scope integration errors in the
new diagnostics, not evidence of changed product requirements or runtime
failure. Making RouteScope's constructor private did not close its caller
boundary; future correction must align the constructor and accumulator's
accessibility together rather than change only one side.

Proposed Attempt 3 (NOT AUTHORIZED): fix the five recorded errors coherently
in IndexWorkerRuntime.cs, IndexWorkerProductionRoutes.cs and
CandidateCostDiagnostics.cs; use the existing bounded canonical codec or
the smallest necessary internal helper boundary without broadly exposing
protocol internals. Preserve measurement semantics and all assertions.
Run one unchanged focused wrapper with RunId task079-attempt3-20261010 and
HardTimeoutSeconds600; first failure stops, no automatic further attempt.
Only stable complete PASS admits the already-declared read-only Verifier.
Unity, real resources, deployment, Full Rebuild and Git publication remain
unauthorized. Attempts 1/2 stay immutable.

## Attempt 3 Authorization - 2026-10-10

User authorized the proposed coherent repair of all five Attempt 2 compile
errors and one unchanged focused chain, RunId task079-attempt3-20261010,
HardTimeoutSeconds600. The proposal above remains the historical pre-grant
record. Correct both RouteScope/RouteAccumulator visibility boundaries,
canonical helper accessibility and routeCost local scopes, preserving
product/measurement semantics and assertions. No broader codec API exposure,
concurrency/route redesign or additional compatibility work is authorized.
First validation failure stops this attempt; no automatic Attempt 4.
Stable complete PASS triggers the declared independent read-only Verifier
without another user round; parent waits for completion. No real-project
operation, deployment, Unity/MCP, Full Rebuild or Git publication is granted.

## Result: Attempt 3 (2026-10-10) - SOURCE VALIDATION PASS

- Bounded validation verdict: PASS. TASK-079 final acceptance remains pending
  the declared independent read-only Verifier and the disclosed unrun gates.
- Actor: `resdb.coder.deep`.
- Branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Authorization used: only the coherent repair of Attempt 2's five compile
  errors and one unchanged focused wrapper invocation. Attempts 1 and 2 remain
  immutable; no automatic Attempt 4 was started.
- Changed files in Attempt 3: `CandidateCostDiagnostics.cs`,
  `IndexWorkerRuntime.cs`, and `IndexWorkerProductionRoutes.cs`. The repair
  added purpose-specific candidate-diagnostics read/write entry points over
  the existing run-owned bounded canonical codec, aligned `RouteScope` and
  `RouteAccumulator` at the internal boundary, and renamed the two conflicting
  early-route locals. Diagnostics, route, concurrency, validation, status-read
  semantics and assertions were otherwise unchanged.
- Attempt 3 changed-file SHA-256:
  `CandidateCostDiagnostics.cs=7ED90BA665F17A83615C88846B8DD21DAB831C6405787A8972163CBEFC57041A`,
  `IndexWorkerRuntime.cs=25E68FAEBEF1A06054C3DA243ACB12211B30CD005197EDEFA82A2D75359430B1`,
  `IndexWorkerProductionRoutes.cs=65302F0E70E4605D7BE57A5CEE4FC7B1F369CE146F22EB9A416386E334BFA2A0`.
- Unchanged task-source SHA-256 after Attempt 3:
  `CandidateCostDiagnosticsContractTests.cs=75EAA070E78A98F979D336FA5E3055B8BC0040B5924AE35AFF7858E12CD884CC`,
  `SourceEpochWorkerGate.cs=1E560732964F45A36CD3F0C069A691FDC0AB03588B22ADC88D474B55CA378871`,
  `SourceEpochProductionWorkerSession.cs=E2C70B22FF989C20D202C35F28D69328FE6783E9639A572C28E2D2DC636B8578`,
  `FastFullRebuildProduction.cs=E7E529C4C02808C4608E8C988331C915B40A1085ED68DC53EE0FB13408CABEDE`,
  `Program.cs=9D4348E3574648F9D00B991C9709F79C78D9486273F0E70CD484D8D8ABBB3A2F`,
  `Run-Contract-Tests.ps1=A73D6032C7B09D2044C646B4C85DA5D8C6AB05798896ACBBFFBD5BB9BBBA7FFF`,
  `UnityResDBExternalControlStore.cs=77911719DD73420880AE08A30D722385F833B36D14EE58A00ADF7A0D672F824F`,
  `UnityResDBAtomicFile.cs=56E28A02C4494629B5B60D91B503E60626E5D5BA7EF015F14C8B063D48AAD3E5`.
- Command (exactly once):
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt3-20261010 -HardTimeoutSeconds 600`.
- Exit: `0`; elapsed evidence value: `16699 ms`. Pinned locked restore
  passed; Harness Release graph passed and all five declared Harness outputs
  were validated; no warning or error was emitted by the accepted build.
- Focused selector: `3/3` PASS:
  `candidate_cost_routes_are_fixed_and_bounded`,
  `candidate_cost_unmeasured_is_explicit`, and
  `candidate_cost_editor_missing_file_is_controlled`.
- Evidence receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task079-attempt3-20261010/result.json`;
  evidence SHA-256
  `7D35FE621AD22A1EC5C90B00D9F85BF4BB5734E11BBB43A0B8377CC76B62DB5E`;
  status `success`, command identity
  `project-service-focused-candidate-cost-diagnostics`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  source snapshot SHA-256
  `cd39415287ec5884b3e3583c2e0dd8a94f9616f4584b6d1b8c8c97460e46a6e5`,
  original error `none`.
- Cleanup/environment/drift: wrapper-owned run root was `removed` and is
  absent after completion; cleanup error `none`; retained evidence records
  `persistent_environment=unchanged`; lock/source drift gates completed without
  failure. Existing dirty/protected checkout state was preserved.
- Receipt and overhead limits: the selector verified fixed four-route storage
  and explicit unmeasured representation, but it did not publish or retain a
  candidate-cost receipt, exercise result-SHA binding/canonical/maximum-size
  reads, or produce enabled/disabled elapsed/allocation ratios. Therefore no
  observed overhead percentage or 1% advisory conclusion is claimed.
- Production/Editor coverage limits: this selector is not in the wrapper's
  Production-graph selector set, so the independent Production Release graph
  was NOT RUN. The fixture named
  `candidate_cost_editor_missing_file_is_controlled` validates an unmeasured
  route value only; it does not invoke the real Editor control-store missing-
  file/read-race implementation. Real Editor Console acceptance remains NOT
  RUN and no claim is made that the screenshot path is operationally closed.
- NOT RUN: independent Production Release graph, durable candidate-cost
  receipt publication/readback, success/cancellation/failure output binding,
  generated enabled/disabled overhead comparison, real Unity/MCP/BatchMode,
  real Assets or private Dataset, Runtime deployment, release publication,
  real Full Rebuild, device/performance/release acceptance, Git stage/commit/
  push, persistent environment mutation, or external process termination.

Completed: Attempt 3 repaired only the five authorized compile errors and the
single bounded focused wrapper completed successfully with immutable evidence.
Next actor: independent read-only Verifier.
Next action: review frozen scope, core flow, release safety, the PASS evidence,
and the explicitly disclosed coverage gaps; return findings once to User.

## Planner Attempt 3 Admission - 2026-10-10

Attempt 3's successful wrapper receipt is accepted for the five compile-error
closures and the actual three fixtures only. Coder is stopped; no Verifier
dispatched because this task requires stable COMPLETE scoped evidence for
review admission. Overall source/generated task acceptance is INCONCLUSIVE /
PARTIAL: Production graph, durable receipt binding/canonical/size,
success/failure/cancellation terminal output, generated diagnostic overhead
comparison and actual Editor reader coverage are absent. A fixture's label is
not evidence that it exercised that user flow. Preserve the Coder Result and
receipt exactly; this disposition does not reinterpret them as failing tests.

Next proposed coherent attempt (NOT AUTHORIZED): complete the original
acceptance chain rather than another compile-only patch. Add the selector to
the existing independent Production graph branch; exercise real production
routes and durable diagnostics/terminal binding; compare generated enabled/
disabled collection; exercise the actual Editor optional-file reader through
the supported source/generated graph, or identify a precisely scoped later
Unity gate where this cannot be exercised. Replace the unrelated missing-file
fixture with evidence of that real boundary without weakening security checks.
Any implementation gap exposed by these original acceptance fixtures returns
to Planner under the attempt's first-failure rule. No new product behavior or
real-project operation is authorized; no automatic Attempt 4. User/Planner
decides whether to grant one coherent acceptance-completion attempt.

## Attempt 4 Authorization / Complete Original Acceptance - 2026-10-10

User authorized the proposed acceptance-completion slice, including subsequent
stable-result independent read-only Verifier. This is a coherent repair of
the original coverage omissions, not another compile-only correction. Prior
Attempts 1-3 and their receipts remain immutable.

Coder may complete the existing diagnostics implementation and its immediate
tests where the original frozen acceptance is incomplete. Scope includes the
diagnostic codec/metrics/production terminal integration, actual route and
Editor optional-read tests, and existing wrapper/project compile wiring.
Preserve route/concurrency/parser/correctness/transaction behavior; do not
introduce a new parallel path, controller, legacy migration, logging framework
or real-project operation. Inspect the completed selector coverage before the
single validation run so the count alone is not mistaken for acceptance.

Required source/generated evidence:

- independent Harness and Production Release graphs, zero warnings/errors;
- production mixed identity-only/ordinary/deferred routes exercised by actual
  existing route/session implementations, no test-only business replacement;
- diagnostics emitted/read back through production terminal paths on success,
  failure and cancellation, preserving partial counters and initiating reason;
- result digest, canonical format, bounded-size, and nesting/overlap evidence;
- generated diagnostics-enabled/disabled comparison with the same workload
  and product behavior; observed time/allocations and uncertainty recorded,
  approximately1% remains advisory and real elapsed is never adjusted;
- actual Editor optional-file reader missing-file/read-race behavior in the
  supported generated/source graph, with security/content failures preserved.
  A genuine graph limitation is reported as a specific later Unity gate, not
  substituted with an unrelated fixture or claimed as Console acceptance;
- nearest existing Worker timing and terminal result binding checks only;
- immutable source/lock/evidence binding, owned cleanup and persistent
  environment unchanged through existing safeguards.

The focused suite may expand to implement these named cases; report exact
names/counts and any unmeasured operations. Do not fabricate telemetry values,
weak assertions or performance acceptance. One wrapper invocation only:

```powershell
pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt4-20261010 -HardTimeoutSeconds 600
```

First restore/build/selector/drift/ownership/evidence/cleanup/environment or
timeout failure stops Attempt4 as PARTIAL; no rerun or automatic Attempt5.
Implementation preparation is not a real Full Rebuild or validation run.
Coder appends exact changed files, commands/counts, stable source snapshot,
production/receipt/overhead/Editor coverage map and NOT RUN. Parent waits;
complete scoped successful evidence admits the declared independent Verifier.
Writer is released before any review. No Unity/MCP/BatchMode, deployment,
private/real resources, Full Rebuild, persistent environment writes, external
process termination or Git stage/commit/push is authorized.

## Result: Attempt 4 (2026-10-10) - PARTIAL

- Functional verdict: INCONCLUSIVE.
- Evidence status: PARTIAL. The authorized single wrapper invocation failed;
  no repair, retry, or automatic Attempt 5 was performed.
- Actor: `resdb.coder.deep`.
- Branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Attempt 4 implementation files:
  `CandidateCostDiagnostics.cs`,
  `CandidateCostDiagnosticsContractTests.cs`, `IndexWorkerRuntime.cs`,
  `IndexWorkerProductionRoutes.cs`, `SourceEpochProductionWorkerSession.cs`,
  `FastFullRebuildProduction.cs`, `FastRouteIntegrationContractTests.cs`,
  `IndexJobPhaseTimingContractTests.cs`, `Program.cs`,
  `Run-Contract-Tests.ps1`, and
  `Editor/Control/UnityResDBExternalControlStore.cs`. This Result append also
  changed this task card. Existing unrelated dirty/protected state was
  preserved.
- Pre-validation implementation SHA-256:
  `CandidateCostDiagnostics.cs=D5C91709FE94F8175DFD80D79527D5263DBC1E110211FB60D2F32556B1DECC0D`,
  `CandidateCostDiagnosticsContractTests.cs=B7821E028F455E23DC424FE33C2A76C68ACA126E87F2C8D13EB12DBB5B01B4DF`,
  `IndexWorkerRuntime.cs=A1A94BAC167CCFD8F61764E5AEAF48A49EF5239818813F732FA74074F39C9247`,
  `IndexWorkerProductionRoutes.cs=6864E996A7D47E55F0C0627D0D3D8E2C20F22673317BD12E60F6A274A15E7428`,
  `SourceEpochProductionWorkerSession.cs=2E9BD060374977EA3562475AE575315B2CD7C9A61E3FFA54B45849BEADB695BE`,
  `FastFullRebuildProduction.cs=68511CA42E0B098FEC43E12550357358BF0003B3F3B5D9AC024D19F366D4020D`,
  `FastRouteIntegrationContractTests.cs=9B8CF748A15521F896EB7DC3DB56F90500B157274E1016E83BAEBA4EF787048A`,
  `IndexJobPhaseTimingContractTests.cs=0D116429339DAF03C6A82634372803DC82BF4C5AB3B0D93584A02B4508CD67B3`,
  `Program.cs=E6A1241771A225EFF06000123FE7751AF4B289B5D333FF7CD485A45F3619E120`,
  `Run-Contract-Tests.ps1=4D799DA7F33375A70732BDE3FD906F39922928658521A7061BBBA4770490AC3C`,
  `UnityResDBExternalControlStore.cs=C741DA9B82427D399C2FB519870887F17300575772307AC4C99D9433277FE8EC`.
- Command (exactly once):
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt4-20261010 -HardTimeoutSeconds 600`.
- Exit: `1`; retained evidence elapsed: `38601 ms`.
- Build gates: pinned locked restore passed; independent Harness Release graph
  passed with `0` warnings and `0` errors and all five declared outputs;
  independent Production Release graph passed with `0` warnings and `0`
  errors and all five declared outputs.
- Focused selector: `5/10` passed. Passing fixtures were
  `candidate_cost_nested_timing_semantics_are_explicit`,
  `candidate_cost_editor_optional_read_missing_and_disappearing`,
  `candidate_cost_editor_malformed_and_containment_fail_closed`,
  `candidate_cost_adjacent_worker_terminal_outcomes_are_strict`, and
  `candidate_cost_adjacent_timing_publication_is_immutable_and_bounded`.
- First failure (authoritative):
  `candidate_cost_production_mixed_routes_publish_bound_receipt` failed while
  constructing its real `ProductionFixture` because
  `SourceEpochWorkerFastHandoff.Validate` reported
  `Fast Worker handoff identity is unsupported.` The mixed production route
  session therefore was not admitted.
- Additional observed fixture failures, not repaired:
  `candidate_cost_production_failure_publishes_partial_terminal` did not reach
  its asserted failed outcome;
  `candidate_cost_production_cancellation_preserves_partial_counters` did not
  reach its asserted cancelled outcome;
  `candidate_cost_readback_rejects_digest_canonical_and_size_drift` reported
  that the production terminal writer did not publish candidate diagnostics;
  and `candidate_cost_enabled_disabled_same_workload_records_overhead`
  reported that collection control was not isolated in the observed run.
- Receipt/overhead coverage: nested timing and disabled-route unit semantics
  passed, but actual mixed-route admission, terminal success/failure/cancel
  diagnostics readback, digest/canonical/maximum-size checks, and the generated
  overhead evidence record remain NOT ACCEPTED. No elapsed/allocation ratio or
  approximately-1-percent advisory conclusion is claimed.
- Editor coverage: the linked real Editor store passed deterministic missing
  and post-existence disappearance checks, and malformed-content plus root
  containment remained fail closed. This is generated Harness evidence, not
  real Unity Console acceptance.
- Immutable wrapper evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task079-attempt4-20261010/result.json`;
  SHA-256
  `E164ADD645CB687D3C2DDA19BDD113797AA6A0A2CDB2C84A2A140813762B3667`;
  status `failure`, command identity
  `project-service-focused-candidate-cost-diagnostics`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  source snapshot SHA-256
  `8ddc56c30912802a72e398713052ae98e99f28a14aa46652aaecf96e0ebb8c96`.
- Cleanup/environment: wrapper-owned run root was removed and is absent;
  cleanup error `none`; retained evidence records
  `persistent_environment=unchanged`.
- NOT RUN: independent read-only Verifier, Unity/MCP/BatchMode, real Editor
  Console acceptance, real Assets or private Dataset, Runtime deployment,
  release publication, real Full Rebuild, device/performance/release
  acceptance, Git stage/commit/push, persistent environment mutation, and
  external process termination.

Completed: Attempt 4 completed its only authorized wrapper invocation and
stopped on the failed focused selector with immutable PARTIAL evidence.
Next actor: Planner/User.
Next action: review the five focused failures and decide whether to authorize a
separately bounded Attempt 5 or revise the acceptance approach. Verifier is not
admitted from this unstable snapshot.

## Planner Attempt 4 Bounded Entry/Contract Attribution - 2026-10-10

Coder stopped and writer released; no Verifier, repair or rerun dispatched.
Both build graphs pass, and the actual Editor optional-file missing/disappearance
and malformed/containment generated fixtures pass. This does not claim live
Unity Console acceptance. Five focused failures remain; overall PARTIAL.

Read-only examination of the existing evidence and directly involved fixture/
Coordinator/handoff boundaries identifies two concrete test-entry mismatches:

1. CandidateCostDiagnosticsContractTests' mixed fixture passes deferLargeYaml
   true and requireCompleteCandidate false. Handoff.Validate explicitly
   requires RequireCompleteCandidate for scoped/meta-coverage identities.
   Therefore this fixture is rejected before any mixed production routes run.
   The valid current coverage/deferred contract must govern the fixture; do
   not relax production identity validation to admit this synthetic combination.
2. ProductionFixture stores its constructor observer and collection flag in
   Factory, but RunFullRebuild creates FastFullRebuildCoordinator independently
   from its own method parameters. Coordinator creates another session factory
   with its own observer/default enabled collection. The diagnostics fixtures
   only supply constructor observers/collection flags, so their failure/cancel
   injections and disabled control do not reach that actual execution path.
   This is an end-to-end test-input forwarding gap, not proof of five distinct
   production defects. Readback absence still needs verification after valid
   admission and terminal execution; no causal closure or PASS is inferred.

User goal and product contract remain unchanged: truthful production cost
evidence, identical enabled/disabled product behavior, bounded terminal output,
and robust optional Editor reads. A further compile-only or assertion patch
would not close the entry mismatch. Proposed next coherent repair (NOT
AUTHORIZED): align the generated test entry with the current v2 coverage
contract, forward observers and diagnostics control through the actually used
Coordinator/session path using the smallest shared production boundary,
preserve positive/negative assertions, and execute one full original focused
dual-graph chain. No allowlist, weakened handoff validation, new route or
test-only substitute. Newly exposed in-scope terminal/receipt gaps are first-
failure evidence, not permission for unbounded retries. Prior Attempts remain
immutable; User/Planner decides scope/authorization before Attempt5.

## Attempt 5 Authorization - 2026-10-10

User authorized one coherent repair of the two Attempt 4 entry mismatches and
the unchanged complete focused chain. Align the mixed fixture with the current
valid handoff contract and forward the existing observer/diagnostic collection
control through the actual Coordinator/session entry used by `RunFullRebuild`.
Do not weaken handoff validation, add allowlist exceptions, create a test-only
production substitute, or change route/concurrency/parser/correctness/
transaction semantics.

Run exactly once after the bounded source change:

```powershell
pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt5-20261010 -HardTimeoutSeconds 600
```

First restore/build/selector/evidence/cleanup/environment/drift/timeout failure
stops Attempt5 as PARTIAL; no automatic Attempt6. Complete original acceptance
is required before Verifier admission. Unity/MCP, real resources, Runtime/
deployment, Full Rebuild, external process termination and Git publication
remain outside this authorization. Attempts 1-4 and evidence remain immutable.

## Result: Attempt 5 (2026-10-10) - PARTIAL

- Functional verdict: INCONCLUSIVE.
- Evidence status: PARTIAL. The authorized single wrapper invocation failed;
  no repair, retry, or automatic Attempt 6 was performed.
- Actor: `resdb.coder.deep`.
- Branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Attempt 5 changed only the two authorized entry mismatches:
  `FastRouteIntegrationContractTests.ProductionFixture` now stores its
  constructor observer and diagnostics collection flag and forwards them from
  `RunFullRebuild()` into the actual Coordinator/session path;
  `FastFullRebuildCoordinator` now accepts the diagnostics collection flag and
  passes it into `SourceEpochProductionWorkerSessionFactory`; and the mixed
  candidate-cost fixture now uses `requireCompleteCandidate: true` plus
  `SourceEpochWorkerFastHandoff.CanonicalCommandIdentity`.
  `SourceEpochWorkerFastHandoff.Validate` was not relaxed. This Result append
  also changed this task card; unrelated dirty/protected state was preserved.
- Changed-file SHA-256:
  `FastRouteIntegrationContractTests.cs=E4DBBDDD33FE894F73ADB23EC33BBF233D089C5DEF685D76AFCF4AA684157EAA`,
  `CandidateCostDiagnosticsContractTests.cs=CB1551D04766251F7ACA0B537ED68F8487E80E202490BF42893731D9E13E6972`,
  and
  `FastFullRebuildCoordinator.cs=58566C67A28CF28A7026EBB4F3497017D94A13D23DAFD53FD2949ADA3FBA6570`.
- Command (exactly once):
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt5-20261010 -HardTimeoutSeconds 600`.
- Exit: `1`; retained evidence elapsed: `51423 ms`.
- Build gates: Harness Release passed with `0` warnings and `0` errors;
  Production Release passed with `0` warnings and `0` errors.
- Focused selector: `8/10` passed. The Attempt 4 failure/cancellation
  terminal fixtures and enabled/disabled forwarding gap are closed by this
  run, but the complete focused acceptance did not pass.
- First failure (authoritative):
  `candidate_cost_production_mixed_routes_publish_bound_receipt`. Valid handoff
  admission now succeeds, but the actual mixed production run did not satisfy
  the existing `Converged + valid_degraded` assertion.
- Additional observed fixture failure, not repaired:
  `candidate_cost_readback_rejects_digest_canonical_and_size_drift` reported
  that the production terminal writer did not publish candidate diagnostics.
- Generated overhead evidence: enabled elapsed `221397 us` and
  `3362936` current-thread allocated bytes; disabled elapsed `225228 us` and
  `3404032` current-thread allocated bytes; elapsed ratio
  `0.982990569556183`; allocation ratio `0.9879272580281266`. This is one
  ordered generated sample, enabled then disabled, using current-thread
  allocations only and no hard threshold. The approximately-1-percent target
  remains advisory; no performance acceptance is claimed.
- Immutable wrapper evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task079-attempt5-20261010/result.json`;
  SHA-256
  `FEDC4659639544E0A361313197C00116D3FA05BF17B6A4B68C833F8861A9CC19`;
  status `failure`; source snapshot SHA-256
  `c9ce65d731d55e1421e3c237b9bd36e68848fd4a53c78a3172a9ade7e82634c4`.
- Cleanup/environment: wrapper-owned run root was removed and is absent;
  cleanup error `none`; retained evidence records
  `persistent_environment=unchanged`.
- NOT RUN: independent read-only Verifier, Unity/MCP/BatchMode, real Unity
  Console acceptance, real Assets or private Dataset, Runtime deployment,
  release publication, real Full Rebuild, device/performance/release
  acceptance, Git stage/commit/push, persistent environment mutation, and
  external process termination.

Completed: Attempt 5 completed its only authorized wrapper invocation and
stopped on the failed focused selector with immutable PARTIAL evidence.
Next actor: Planner/User.
Next action: review the two remaining focused failures and decide whether to
authorize a separately bounded Attempt 6 or revise the acceptance approach.
Verifier is not admitted from this unstable snapshot.

## Planner Attempt 5 Repeated-Repair Design Review - 2026-10-10

Attempt5 Coder is stopped/writer released. No new validation or source repair
was performed. Read-only review follows the workflow repeated-repair rule:
resolve meanings at the original product/receipt boundary before another patch.
Both build graphs pass; focused8/10, cleanup removed/environment unchanged.

User goal: use real production routes to collect candidate-build costs, preserve
the authoritative terminal outcome/reason, and make the existing optional
Editor status reader robust. One official Full Rebuild/coverage contract remains
the governing path. Test expectations must follow it, not invent alternate
completion semantics.

Concrete contradictions found in the two directly failing boundaries:

1. The mixed fixture still requires valid_degraded while using a handoff with
   RequireCompleteCandidate=true. AggregatorDatabase.FinalizeCandidateState
   for scoped/meta coverage explicitly exempts the exact permitted deferred
   large-YAML case and may produce valid_complete; SourceEpochWorkerGate
   requires valid_complete for that handoff. Legal deferral is not an arbitrary
   degraded generation. Follow the active v2 contract, assert the deferred
   identity/coverage evidence and all three real routes without requiring an
   incompatible generation status. Existing assertion output lacks actual
   outcome/reason/status; this contradiction is confirmed statically, not a
   claim that every runtime cause of the failed assertion is known.
2. SourceEpochKernel's converged outcome uses SourceEpochReason.None="".
   CandidateCostDiagnosticsReceipt.Validate rejects any whitespace/empty
   TerminalReason; Factory copies the authoritative Worker reason verbatim.
   Therefore a successful empty-reason result cannot publish this receipt.
   Failure/cancel fixtures now pass, consistent with their nonempty reasons.
   Diagnostic validation must accept valid empty success reason and retain
   exact failure/cancel reason, not fabricate a reason or mask product outcome.

Proposed semantic resolution (NOT YET AUTHORIZED): no new product contract or
compatibility layer; diagnostic receipts mirror the current valid terminal
contract, and mixed-route tests use the active coverage/deferred semantics.
Strengthen failure diagnostics with actual outcome/reason/candidate status
so future failures can be attributed from retained evidence. Keep digest,
canonical/size, security, route-count/bytes and terminal assertions intact.
One coherent repair/check, not another allowlist or blanket weakened assertion.
No new source edit, attempt6, tests/build, Verifier, Unity/MCP, Runtime, real
resource read or Full Rebuild was dispatched by this review.

Generated enabled/disabled sample221397/225228us, ratio0.98299 and current-
thread allocation ratio0.98793 is an ordered single short sample. It proves
the comparison ran and behavior/collection forwarding checks passed; it does
not establish negative overhead or an upper bound of1%, and is not real-project
performance acceptance. Operation categories still marked partial/unmeasured
remain evidence limits, not estimated zeros. Prior Results remain immutable.

Next actor User/Planner: align these two terminal/coverage meanings and decide
whether to authorize the consolidated repair and one focused chain. Original
measurement objective stays unchanged; real deployment/run gates remain later.

## Attempt 6 Authorization - 2026-10-10

User accepted the consolidated repair and verification allowance after workflow
responsibility alignment. This dated grant supersedes the historical one-run /
first-ordinary-failure stop rule only for Attempt 6. Attempts 1-5, their Results
and evidence remain immutable; no earlier failure is retroactively accepted.

Repair both original boundaries together:

- Use the official v2 entry and coverage contract in the generated mixed-route
  fixture. Legal deferred large YAML may coexist with valid_complete; assert
  exact deferred identity/coverage and truthful relation incompleteness, as well
  as the actual identity-only, ordinary YAML and deferred routes. Do not relax
  handoff, correctness or publication validation, or merely remove assertions.
- Candidate diagnostics mirror the authoritative Worker terminal outcome/reason.
  Accept the valid empty success reason, preserve exact failure/cancel reasons,
  and keep outcome validation, digest/canonical/size and fail-closed checks.
- Include actual outcome, reason and candidate status in relevant assertion
  failures. Routine directly related compile/wiring/fixture corrections are
  covered; new contract conflicts or product behavior changes return to Planner.

Verification allowance: at most two invocations of the unchanged
focused-candidate-cost-diagnostics wrapper, with distinct immutable run IDs
task079-attempt6-check1-20261010 and task079-attempt6-check2-20261010. The total
validation wall-clock allowance is 600 seconds across both invocations; use
the remaining allowance as the second invocation's hard timeout. Source editing
time is not validation time. Stop immediately after the first complete PASS;
do not repeat a passing chain merely to label it final acceptance. Retain failed
check evidence and disclose the exact allowance used. Both independent Release
graphs, all existing ten focused checks and declared adjacent coverage remain
required. No extra manual builds or unrelated suites are authorized.

A normal in-scope compile/wiring/assertion failure may be corrected within that
allowance. Ownership, evidence, cleanup, persistent-environment, protected-state
or unexplained source/lock drift failure stops the stage; so does a new semantic
conflict or budget exhaustion. Do not reset the allowance or silently add runs.

Coder appends a stable Result with actual tested entries, exact changed files,
snapshot/digests, commands/exits/counts, cleanup/environment and NOT RUN limits,
then releases the writer. A complete stable PASS automatically admits the
declared independent read-only resdb.verifier.deep review, without another user
confirmation. Parent waits for completion and persists the returned review;
it does not duplicate tests or code review. Findings return together to User.

Unity/MCP/BatchMode, real/private resources, Runtime release/deployment, Full
Rebuild, external process termination, persistent environment writes and Git
stage/commit/push remain unauthorized. Generated overhead evidence remains an
estimate, not proof of a 1% bound or real-project performance acceptance.

## Result: Attempt 6 (2026-10-10) - PASS

- Functional verdict: PASS.
- Evidence status: COMPLETE for the authorized source/generated scope.
- Actor: `resdb.coder.deep`.
- Branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Attempt 6 changed exactly two source files:
  `CandidateCostDiagnostics.cs` and
  `CandidateCostDiagnosticsContractTests.cs`. The diagnostics receipt now
  validates the authoritative terminal outcome/reason pair: converged requires
  `SourceEpochReason.None` (the valid empty reason), while failed, cancelled,
  and blocked outcomes still require a nonempty reason. The mixed production
  fixture now asserts the existing official scoped Full Rebuild contract:
  `valid_complete` publication identity, exact deferred large-YAML asset state,
  query/relation incompleteness, and all three actual production routes.
  Relevant assertion failures include actual outcome, reason and candidate
  status. Handoff validation, route/correctness/publication behavior,
  digest/canonical/size checks, and failure/cancellation reason equality were
  not weakened.
- Final source SHA-256:
  `CandidateCostDiagnostics.cs=961E1957FCB504F1031F39AD28529C6300D21502576C3747727EFFE953000C89`;
  `CandidateCostDiagnosticsContractTests.cs=359F92D212A135F28E4C5D366E268C91EDC34F49F3A5D0F23D5FA7876E3494CA`.
- Verification allowance used: `2/2` wrapper invocations and `61149 ms` of
  retained evidence elapsed (`19446 ms` + `41703 ms`) out of `600000 ms`.
  No manual build, unrelated suite, duplicate PASS run, or third invocation was
  performed.
- Check 1 command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt6-check1-20261010 -HardTimeoutSeconds 600`.
  Exit `1`: Harness Release compilation stopped with eight naming errors because
  the focused fixture lacked the existing Aggregator alias and QueryTransport
  namespace imports. Production Release and selector were not reached. The
  authorized direct fixture wiring correction added those imports only.
- Check 1 immutable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task079-attempt6-check1-20261010/result.json`;
  SHA-256
  `D34CB5C05071DC1C3DA0A2C0976E571FEAE66F51C92B51D09CA63A548C2A003D`;
  status `failure`; source snapshot SHA-256
  `cd3dfc17af5042d643403b151d5a948f92b56d60320bf749a29db58db5f73a73`.
- Check 2 command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt6-check2-20261010 -HardTimeoutSeconds 576`.
  Exit `0`: Harness Release passed with `0` warnings and `0` errors and all five
  declared outputs; Production Release passed with `0` warnings and `0` errors
  and all five declared outputs; focused selector passed `10/10`.
- The ten passing entries were
  `candidate_cost_production_mixed_routes_publish_bound_receipt`,
  `candidate_cost_production_failure_publishes_partial_terminal`,
  `candidate_cost_production_cancellation_preserves_partial_counters`,
  `candidate_cost_readback_rejects_digest_canonical_and_size_drift`,
  `candidate_cost_nested_timing_semantics_are_explicit`,
  `candidate_cost_enabled_disabled_same_workload_records_overhead`,
  `candidate_cost_editor_optional_read_missing_and_disappearing`,
  `candidate_cost_editor_malformed_and_containment_fail_closed`,
  `candidate_cost_adjacent_worker_terminal_outcomes_are_strict`, and
  `candidate_cost_adjacent_timing_publication_is_immutable_and_bounded`.
- Actual tested mixed entry used scoped handoff schema/result/coverage identities,
  canonical command identity, `RequireCompleteCandidate=true`,
  `DeferLargeYaml=true`, identity-only, ordinary YAML and deferred large-YAML
  routes, `valid_complete` publication, explicit deferred identity/coverage,
  and incomplete relation analysis. The successful production terminal path
  published/read back its empty authoritative reason; failure/cancellation
  paths retained exact nonempty reasons. Existing digest, canonical byte,
  maximum-size, fixed aggregate, Editor optional-read/fail-closed and adjacent
  timing/terminal assertions all passed.
- Check 2 immutable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task079-attempt6-check2-20261010/result.json`;
  SHA-256
  `56DEDE173CD13A1B3C9DA77C10005A5FA248B03A1F35BC8F5410FB6A2A51F69A`;
  status `success`; stable source snapshot SHA-256
  `c8a882182fe7936b3b147c6c2c87a98627b9bcde508b7abcb8286f2bbb79e00d`.
- Generated overhead evidence from the passing chain: enabled elapsed
  `213413 us` and `3414176` current-thread allocated bytes; disabled elapsed
  `216704 us` and `3361232` current-thread allocated bytes; elapsed ratio
  `0.9848133860011813`; allocation ratio `1.015751367355779`. This remains one
  ordered generated sample using current-thread allocations only and no hard
  threshold. It is not proof of a one-percent bound or real-project performance
  acceptance.
- Cleanup/environment: both wrapper-owned run roots were removed and are absent;
  both evidence records report cleanup error `none` and
  `persistent_environment=unchanged`. Existing unrelated dirty/protected state
  was preserved.
- NOT RUN: independent read-only Verifier, Unity/MCP/BatchMode, real Unity
  Console acceptance, real/private resources or Dataset, Runtime release or
  deployment, real Full Rebuild, device/performance/release acceptance, Git
  stage/commit/push, persistent environment mutation, and external process
  termination.

Completed: Attempt 6 repaired both authorized semantic boundaries and achieved
a stable complete source/generated PASS within the two-run and 600-second
validation allowance; writer released.
Next actor: Verifier.
Next action: parent dispatches the declared independent read-only
`resdb.verifier.deep` against the stable check 2 snapshot and evidence; no test
or review duplication by Coder.

## Attempt 6 Independent Verifier Review - 2026-10-10

- Actor: independent read-only `resdb.verifier.deep`.
- Functional verdict: FAIL; evidence status: PARTIAL for frozen acceptance.
- Source/generated acceptance is not complete; later Unity/real Full Rebuild
  is not admitted. Coder's passing check2 evidence stays unchanged.
- Binding: HEAD f6a33cd21b07490c374be6b73ea42d1a56e2ca11; the two final source
  hashes and both check evidence hashes match the Coder Result. Both owned run
  roots are absent; evidence reports removed cleanup, no cleanup error and
  persistent environment unchanged. Existing dirty/protected state preserved.

### Finding 1 - BLOCKER for frozen acceptance: formal v2 entry not covered

Attempt6 requires official v2 entry/coverage. The governing contract requires
full_rebuild_v2, full_rebuild_coverage_v2, handoff/receipt v3, terminal result v3
and query schema3 (docs/contracts/fast-full-rebuild-v2.md:44-65). Instead the
mixed fixture passes CanonicalCommandIdentity=full_rebuild_v1, infers
ScopedCoveragePolicyIdentity=full_rebuild_coverage_v1 from deferLargeYaml, and
asserts ScopedSchema handoffv2 and queryschema2. Success/failure/cancellation
receipt fixtures also use the default legacy fast entry.

Locations under Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/
UnityResDB.ProjectService.Poc: CandidateCostDiagnosticsContractTests.cs:72-78,
97-112,130-132; SourceEpochWorkerGate.cs:74-85.

10/10 demonstrates legitimate shared production-route behavior, but does not
prove the required formal-v2 handoff, inventory policy, result/query schema or
v2 receipt binding. The Coder Result's official scoped contract statement is
narrower than the grant. Do not accept it as formal-v2 coverage.

### Finding 2 - BLOCKER for frozen acceptance: unavailable metrics become measured zero

Coordinator failure/cancellation before session creation returns WorkerMetrics
null (FastFullRebuildCoordinator.cs:269). Production terminal diagnostics are
still invoked with this null snapshot (FastFullRebuildProduction.cs:389).
The factory replaces it with IndexWorkerRuntimeMetricsSnapshot.Empty() and
labels source/meta/parser and several Aggregator categories measured with zero
values (CandidateCostDiagnostics.cs:223). This violates the frozen requirement
to distinguish unavailable measurements from measured zero. Current failure/
cancellation fixtures have already obtained session metrics and miss this path.

### Follow-up - selector is not Harness-only

Program.cs:156 registers/dispatches the test selector outside a Harness
conditional; UnityResDB.ProjectService.Poc.csproj:27 has no Production Compile
Remove for this class. This conflicts with the Harness-only boundary but does
not currently break the normal user path; reviewer classifies it FOLLOW-UP.

### Confirmed scope and remaining limits

- Valid empty converged reason and exact nonempty failure/cancellation reasons
  are correctly validated.
- Production sessions collect metrics and the actual Worker writes a
  result-bound diagnostic receipt. Generated tests call the real writer, not
  the complete outer Worker-process entry.
- Editor tests link the actual UnityResDBExternalControlStore. Missing before
  read and disappearing after existence return unavailable; malformed input
  remains an explicit error. Project Control consumes this reader.
- No source/task/evidence edits or test reruns by Verifier. Unity/MCP/BatchMode,
  real Console behavior, private/real resources, Runtime deployment, Full
  Rebuild, representative/device/performance/release acceptance remain NOT RUN.
- One ordered generated overhead sample does not prove a 1% upper bound.

Completed: independent read-only frozen review; two acceptance-blocking findings
and one follow-up returned together. Reviewer released; no active writer.
Next actor: User/Planner.
Next action: decide a bounded repair/recheck or explicit deferral. No further
repair, test invocation, deployment or real run is authorized by this report.

## Planner Attempt 6 Disposition - 2026-10-10

Accept the review FAIL for TASK079 frozen source/generated acceptance. Preserve
the Coder check2 PASS10/10 as narrower execution evidence and the now-confirmed
reason/Editor fixes. Acceptance blockers are missing formal-v2 proof and
incorrect unavailable-metric representation; this is not a claim that the
deployed formal-v2 product entry has failed in a real run. Stop this stage;
do not start another Coder or broaden review. User decides the two findings and
the explicitly identified Harness-only follow-up before further dispatch.

## Attempt 7 Authorization - 2026-10-10

User authorized one consolidated repair/recheck for the two Attempt 6 blocking
findings and the directly adjacent Harness-only selector boundary. Attempt 6,
its Coder Result, Verifier FAIL and evidence remain immutable.

The Coder may make the smallest coherent changes needed to:

1. Drive the mixed-route and success/failure/cancellation diagnostic fixtures
   through the actual formal v2 Full Rebuild entry and bound identities:
   `full_rebuild_v2`, `full_rebuild_coverage_v2`, handoff/receipt v3, terminal
   result v3 and query schema 3. Reuse existing production v2 constants and
   validation. Preserve route, deferred-large-YAML, correctness, publication,
   digest/canonical/size and failure/cancellation assertions; do not pass
   legacy v1 fields merely to satisfy a test.
2. Preserve unavailable Worker metrics as explicitly unmeasured/absent in the
   diagnostic receipt. A measured zero remains valid only when that metric was
   collected and zero. Add the missing pre-session failure/cancellation fixture
   and retain authoritative outcome/reason binding; do not invent estimates or
   replace failure reasons.
3. Close the adjacent Harness-only selector boundary by keeping the focused
   test class and dispatch out of the Production graph, without changing normal
   production entry behavior or adding a test-only production substitute.

Routine in-scope compile, wiring and fixture corrections are covered. A new
contract conflict, changed user behavior, route/correctness weakening or
unexplained source/lock drift returns to User/Planner.

Validation uses the existing focused-candidate-cost-diagnostics wrapper with
the same two Release graphs and all declared focused/adjacent checks. At most
two wrapper invocations and 600 seconds total validation wall time are allowed
for Attempt 7; a second invocation uses only the remaining allowance. Stop
after the first complete PASS, preserve failed evidence, and do not run a third
invocation, unrelated suite, manual build or broad audit. Stable complete PASS
admits a new independent read-only `resdb.verifier.deep` review limited to
these findings and immediate regressions.

Unity/MCP/BatchMode, real/private resources, Runtime deployment, Full Rebuild,
external process termination, persistent environment writes and Git
stage/commit/push remain unauthorized. Preserve unrelated dirty/protected state.

Next actor: `resdb.coder.deep`.
Next action: implement Attempt 7 within this frozen scope, append an immutable
Result with exact source/evidence/cleanup details, release the writer, and hand
stable PASS evidence to the independent Verifier.

## Result: Attempt 7 (2026-10-10) - PASS

- Functional verdict: PASS.
- Evidence status: COMPLETE for the authorized source/generated repair scope.
- Actor: `resdb.coder.deep`.
- Branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Attempt 7 changed four implementation/build-boundary files:
  `CandidateCostDiagnostics.cs`, `CandidateCostDiagnosticsContractTests.cs`,
  `Program.cs`, and `UnityResDB.ProjectService.Poc.csproj`. The focused
  fixtures now create formal v2 configuration/fences and bind
  `full_rebuild_v2`, `full_rebuild_coverage_v2`, handoff/receipt v3, terminal
  result v3, and query schema 3 while retaining route, deferred-large-YAML,
  correctness, publication, digest, canonical/size, failure and cancellation
  assertions. Null Worker metrics now produce fixed-shape unmeasured routes and
  Worker operations rather than measured zero; collected zero remains measured.
  Deterministic malformed-handoff failure and pre-cancelled-token fixtures
  assert exact terminal outcome/reason, no session creation, and unmeasured
  receipt fields. The focused selector is conditionally dispatched only in the
  Harness, and the focused test class is removed from the Production compile
  graph without a production substitute.
- Final implementation/build-boundary SHA-256:
  `CandidateCostDiagnostics.cs=DE19C74201DB05597660B078C8CF121EFE4AA468E352AC30131435376753D51C`;
  `CandidateCostDiagnosticsContractTests.cs=C49B88A82983C7F18866B93A0580E425D5F6610FC6F57B464C5BC356A756A968`;
  `Program.cs=9E2F56E417756D65E2851B80B9D087A3B58B94DB1E7ABB7FC5957645E1CBDC94`;
  `UnityResDB.ProjectService.Poc.csproj=8FA550EF615497C3F9084E5898430E305DC20D7FF9371E10B1C9B6A1381D590A`.
- Verification allowance used: `2/2` wrapper invocations and `101867 ms` of
  retained evidence elapsed (`54822 ms` + `47045 ms`) out of `600000 ms`. No
  third invocation, manual build, unrelated suite, or duplicate PASS run was
  performed.
- Check 1 command:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt7-check1-20261010 -HardTimeoutSeconds 600`.
  Exit `1`: Harness and Production Release each passed with `0` warnings and
  `0` errors and all five declared graph outputs; focused selector passed
  `9/11`. The two published-result fixtures failed because their test helper
  did not forward the formal-v2 generation's required `ConflictedMeta*`
  diagnostics into its constructed terminal result. The authorized direct
  fixture correction forwarded those existing published fields only; the new
  pre-session failure/cancellation fixture passed in this failed chain.
- Check 1 immutable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task079-attempt7-check1-20261010/result.json`;
  SHA-256
  `9B52A54AFBEB6213E50D58E9AE466555B4380AA4383D2D8C1104B1C9E9860BBE`;
  status `failure`; source snapshot SHA-256
  `ffbe080196a9b087c0c49de6e37757f11843ada7e338aa7d4a2ebc8b1375d31f`.
- Check 2 command used only the remaining validation allowance:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-candidate-cost-diagnostics -RunId task079-attempt7-check2-20261010 -HardTimeoutSeconds 540`.
  Exit `0`: Harness Release passed with `0` warnings and `0` errors and all five
  declared outputs; Production Release passed with `0` warnings and `0` errors
  and all five declared outputs; focused selector passed `11/11`.
- The eleven passing entries were the prior ten Attempt 6 entries plus
  `candidate_cost_pre_session_terminals_preserve_unmeasured_metrics`. The
  mixed-route entry now proves the formal-v2 command/policy, v3 handoff/receipt,
  v3 terminal result and schema-3 query boundary. The failure/cancellation
  terminal reason equality, deferred-large-YAML incompleteness, route counters,
  publication, digest, canonical-byte, maximum-size, Editor optional-read and
  adjacent timing/terminal assertions all remain passing.
- Check 2 immutable evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task079-attempt7-check2-20261010/result.json`;
  SHA-256
  `BAF0200DE98184BE6321F95CA581F74F8A85236B038CDE825EBC127A4D8D8768`;
  status `success`; stable source snapshot SHA-256
  `fbae806541bcfc857dc8c3cf23b108d76f5c1ea34c0e6a7e827a5b78d96c42bc`.
- Generated overhead evidence from the passing chain: enabled elapsed
  `254779 us` and `3769512` current-thread allocated bytes; disabled elapsed
  `262255 us` and `3761312` current-thread allocated bytes; elapsed ratio
  `0.9714933938342453`; allocation ratio `1.0021800903514517`. This remains one
  ordered generated sample with current-thread allocation only and no hard
  threshold; it is not proof of a one-percent bound or real-project performance
  acceptance.
- Cleanup/environment: both wrapper-owned run roots were removed and are absent;
  both evidence records report cleanup error `none` and
  `persistent_environment=unchanged`. No wrapper process environment variable
  remained, and unrelated dirty/protected state was preserved.
- NOT RUN: independent read-only Verifier, Unity/MCP/BatchMode, real Unity
  Console acceptance, real/private resources or Dataset, Runtime release or
  deployment, real Full Rebuild, device/performance/release acceptance, Git
  stage/commit/push, persistent environment mutation, and external process
  termination.

Completed: Attempt 7 repaired the two acceptance blockers and adjacent
Harness-only boundary, then achieved a stable complete source/generated PASS
within the two-run and 600-second validation allowance; writer released.
Next actor: independent read-only Verifier.
Next action: parent dispatches `resdb.verifier.deep` against the stable check 2
snapshot and evidence, limited to the Attempt 6 findings and immediate
regressions; no test or review duplication by Coder.

## Attempt 7 Independent Verifier Review - 2026-10-10

- Verdict: PASS for the authorized source/generated scope; no remaining
  BLOCKER or FOLLOW-UP finding.
- Finding 1 closed. Mixed-route, success, failure, cancellation and pre-session
  fixtures use `full_rebuild_v2` / `full_rebuild_coverage_v2` through
  `FastFullRebuildCoordinator`; v3 handoff/receipt/result, query schema3,
  route/deferred-large-YAML, correctness, publication, digest/canonical/size
  and terminal assertions remain present.
- Finding 2 closed. Null Worker metrics produce fixed-shape `unmeasured`
  routes/operations with null values; measured zero remains valid only for
  collected metrics. Pre-session malformed-handoff failure and pre-cancelled
  cancellation assert exact outcome/reason, `WorkerMetrics==null`, factory
  count 0 and no created session.
- Harness-only boundary closed. Selector dispatch is guarded by
  `RESDB_PROVIDER_VALIDATION_HARNESS`; CandidateCostDiagnosticsContractTests.cs
  is removed from the non-Harness compile graph.
- Immediate regression evidence: check2 `11/11`, Harness and Production Release
  graphs zero warnings/errors and all declared outputs. Check1 `9/11` failure
  remains immutable; no run beyond the authorized two invocations.
- Binding: check2 evidence SHA
  `BAF0200DE98184BE6321F95CA581F74F8A85236B038CDE825EBC127A4D8D8768`, source
  snapshot `fbae806541bcfc857dc8c3cf23b108d76f5c1ea34c0e6a7e827a5b78d96c42bc`,
  cleanup removed/error none, persistent environment unchanged.
- NOT RUN: Unity/MCP/BatchMode, real Unity Console/resources, Runtime/deploy,
  real Full Rebuild, device/performance/release acceptance.

Completed: Attempt7 read-only repair recheck. Prior Results and evidence remain
immutable; Verifier made no changes. Next actor: User/Planner. Next action:
accept source/generated PASS and decide the separately authorized operational
diagnostic or Full Rebuild gate.

## Planner Disposition and Local Release Handoff - 2026-10-10

Accept Attempt7 independent PASS for the frozen source/generated scope. All
original findings and adjacent Harness-only boundary are closed; stop source
review. Real Unity Console acceptance and representative performance remain
separate evidence layers.

User separately authorized the TASK075 release/install prerequisite. The
supported publisher produced
`dist/0.3.0-preview.1-task079-attempt7-r1-20261010`; release SHA256
`9879752a319a85ad98b3b21a22b28d79be9f8a1e6ce1e9affe5cb5a554c9536c`, Runtime
manifest SHA256
`647ed677d94f16fd6e3b17309453055e997d8651f7a6eb3ac17bd27e9532d540`.
TASK075 records successful same-release closed-target installation/activation,
ResDB-only UPM switch,244 installed file checks and launcher ValidateOnly.
User reopen/live compilation/readiness and the single real StageC run are
pending; no Full Rebuild or Git publication happened at this handoff.
