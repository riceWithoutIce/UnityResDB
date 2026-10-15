# TASK-094: Worker memory policy

## Status

DONE

- Parent task: `TASK-090-zt-full-rebuild-acceptance`
- Design aligned and complete source/generated chain authorized by User on2026-10-14: "同意授权".
- Attempt1 Coder dispatch authorized, followed automatically by the declared
  independent read-only Verifier after stable acceptance. No real-project
  activation, release/install or run authorized.
- Current handoff: Attempt2 independent finding-only review PASS/COMPLETE;
  original two P2 findings closed, source/generated gate complete. Writer and
  reviewer stopped; historical Results remain immutable. No real operation
  or repository publication is authorized by this closure.

### Attempt2 repair authorization — 2026-10-14

User accepted the proposed repair: only ordinary Worker actual result schema
through lifecycle/timing in normal completion and recovery, and numeric memory
summary through Service/UI failure projection in those paths. Add deterministic
fixtures using the existing production consumers and preserve original assertions,
Fast semantics, initiating/secondary reasons, binding and cleanup boundaries.
No memory-policy redesign or other new query/runtime behavior is included.

Use at most600 cumulative seconds for in-scope development self-checks, then one
new frozen600-second chain with focused-worker-memory-policy and the original
focused-full-rebuild-failure-attribution adjacent suite. Preserve prior failures;
no assertion weakening. First frozen failure, semantic conflict, budget exhaustion
or protected-state impact stops; no automatic Attempt3. Stable PASS and released
writer admit only original-finding/immediate-regression read-only Verifier.
No Unity, real resources, release/install/activation, ZT run or Git publication.

### Attempt1 execution authorization — 2026-10-14

One coherent implementation includes the stated cumulative600-second development
self-check allowance, then exactly one frozen600-second acceptance chain.
Routine in-scope compiler/wiring/fixture corrections need no per-error approval.
Frozen first failure, semantic conflict, scope/protected-state impact or budget
exhaustion stops and returns to User/Planner; no automatic Attempt2. Parent waits
through Coder and admitted independent Verifier, without reviewing changing
sources or duplicating tests. Prior TASK-090/093 Results stay immutable.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: attempt-local budget ownership, immutable profile/handoff
  binding, concurrent monitoring and failure evidence span multiple modules.

## Objective

Replace immediate single-sample low-system-memory termination with the aligned
bounded pressure policy, and determine one immutable Worker Working Set ceiling
from launch-time available memory. Retain attributable trigger values so a failed
Full Rebuild can distinguish its own ceiling from sustained system pressure.
Complete this as one coherent source/generated slice, without a real ZT retry.

## Scope

- Governing contract: `docs/contracts/production-execution-profile-v1.md`,
  section9; directly affected Worker/handoff/schema contracts only where needed
  to describe the new versioned memory policy and attempt evidence.
- Project Service execution-profile registry and immutable request/handoff
  production/validation in the project-service-poc production graph.
- `IndexWorkerResourceGuard`, the system-memory probe abstraction and direct
  Full Rebuild production session/cancellation integration.
- Bounded terminal memory summary and its direct serialization/read/display
  consumers needed to retain and expose the declared numeric evidence.
- Harness-only deterministic fixtures, selector dispatch and existing bounded
  contract runner support. Both production and Harness graphs must compile.

## Constraints

- Follow section9 exactly: one Service launch sample before Worker spawn;
  effective whole-process ceiling `min(floor(available_bytes/4), 2 GiB)`;
  fixed during the run; system warning below512MiB once/run; system stop below
  256MiB continuously for3000 monotonic milliseconds; >=256MiB resets interval.
- New policy parameters use a new immutable profile revision, not mutation of
  existing v1 tuples/hashes. Effective attempt budget is separately pinned and
  validated against that policy and one launch observation. No independent
  Editor/Worker budget recomputation from live memory and no in-run expansion.
- An initial Working Set above computed ceiling fails before source access with
  a distinct insufficient-budget outcome. No upward clamp or fallback. Probe
  unavailability and invalid arithmetic/bindings fail explicitly. Exact new
  field/reason names are routine implementation choices consistent with these
  meanings; report them in Result and direct affected contracts.
- Memory summary is <=4096 canonical UTF-8 bytes with fixed numeric fields;
  absent != zero. Record launch/budget/threshold identity, first warning,
  first/lowest low-pressure interval observations, recovery or stop value,
  Worker Working Set at stop and interval duration. No sample history, raw
  resources, path sets, process inventory or per-resource logs.
- Preserve initiating error, cancellation distinction, bounded cooperative
  cancellation, candidate abort, prior-active protection, publication ownership
  and cleanup. Warning alone must not make the result fail or incomplete.
- Keep Assets/AIWork, v2 coverage, large-YAML deferral, parser/queue/batch,
  source stability and query coverage semantics unchanged. No performance
  acceptance follows from generated memory fixtures.
- Preserve historical dirty/protected state and immutable TASK-090/093 evidence.
  Do not rewrite old receipts or silently change existing project activation.
- Coder is sole writer; independent Verifier starts only after a stable admitted
  Result. Read-only findings return once to User/Planner; repair recheck is limited
  to original findings and immediate regression. No extra agents or sessions.
- Do not query AIServer Memory/Wiki, write persistent User/Machine/PATH settings,
  stage/commit/push, kill processes, reset or clean protected state.
- Do not launch Unity/MCP/BatchMode, inspect real/private resources, capture
  Dataset, release/install Runtime, activate a real project profile or perform
  Full Rebuild/performance/full regression. No operational retry is authorized.

## Non-goals

- Dynamic concurrency, automatic pause/resume, memory reservation, forced GC,
  system-cache manipulation, process attribution or a general health monitor.
- Broad query-wire migration or a new raw-limit settings UI.
- Changes to unrelated CPU/disk/input/elapsed limits or existing stop budget.
- Retroactive diagnosis of the missing exact trigger sample from Attempt4.
- Compatibility migration for old generated requests or historical evidence.

## Acceptance Criteria

- [x] Production Service forms one launch budget; child validates the same
  immutable sample/policy/budget. Large available memory cannot exceed2GiB;
  budget arithmetic is bounded and canonical. No recalculation after launch.
- [x] Insufficient initialization budget refuses source access; warning-only
  pressure continues; one transient low sample does not fail; exactly3000ms
  sustained low pressure stops; equality/recovery clears the interval and
  disjoint periods are never accumulated.
- [x] Worker-ceiling and sustained-system-pressure failures remain distinct;
  unavailable probes, forged bindings and invalid evidence fail explicitly.
- [x] A generated production-entry run exercises actual guard wiring, not only
  a substitute test implementation; failure preserves initiating reason,
  candidate abort, active-generation protection and cleanup. Inject clocks/
  probes for deterministic behavior without consuming real low-memory reserves.
- [x] Fixed-size evidence carries exact trigger/budget values and identities
  through terminal producer and necessary direct readers; one warning/run,
  no unbounded history, no per-resource writes and absent values remain absent.
- [x] Harness/production graph builds and focused/one named adjacent suites pass;
  stable independent Verifier returns one consolidated scoped verdict.

## Gate Classification

- Functional hard gates: ownership/binding arithmetic, declared threshold/time
  semantics, source-read refusal, attributable bounded evidence, initiating
  reason, prior generation/publication/cleanup and focused/adjacent correctness.
- External prerequisites and scope: implementation authorization and sole writer;
  deterministic generated inputs only, no real-project prerequisite.
- Evidence or operational warnings: no calibrated hardware recommendation,
  successful ZT complete index, real memory/performance or release acceptance.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact frozen command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-worker-memory-policy -HardTimeoutSeconds 600`.
- Coder adds this Harness-only focused selector. It exercises calculation/caps,
  initialization refusal, transient/sustained/recovered pressure with exact
  threshold/time boundaries, immutable budget, probe/binding failure, bounded
  evidence and generated production terminal failure/cleanup wiring.
- Adjacent suite: `focused-full-rebuild-failure-attribution`, original assertions
  retained. No other suite or full regression by default.
- Both actual Harness and production dependency graphs require serial pinned
  locked restore and Release/win-x64 build using existing owned/environment-safe
  toolchain. Keep full command outputs as bounded owned build logs where possible;
  disclose any missing transcript rather than infer stronger evidence.
- Development self-check allowance: cumulative600 seconds for in-scope compile,
  wiring and fixture corrections; preserve failures, no assertion weakening or
  scope growth. Then exactly one frozen600-second chain, first failure stops and
  returns PARTIAL; no automatic Attempt2. The two allowances are distinct and
  neither requires consuming the entire budget.
- Each check expected <=10 minutes; notify/stop on budget exhaustion. Complete
  stable PASS and released writer admit declared read-only Verifier automatically
  under the subsequent implementation grant; parent waits through completion.

## Result

Coder appends an immutable Result with attempt/run IDs, changed files, exact
policy/profile/schema/reason names, source/lock identities, command exits and
fixture counts, budget/pressure evidence coverage, original/secondary errors,
owned cleanup and persistent-environment check, NOT RUN and remaining risks.
Verifier is read-only; parent appends its scoped report without rerunning checks.
Any implementation or evidence gap returns to User/Planner, without a real run.

## Next

- Actor: User/Planner
- Action: align the next separately authorized real release/install/profile
  activation and ZT Attempt5. TASK-094 source/generated gate is complete;
  no automatic operational run or repository publication follows.

## Attempt1 Coder Result — 2026-10-14 (immutable)

- Actor: `resdb.coder.deep`, task-scoped sole writer.
- Functional verdict: **PASS**, source/generated Coder gate only.
- Evidence status: **COMPLETE** for the authorized focused/adjacent generated
  gate; independent Verifier verdict pending. No operational acceptance implied.
- Writer released after this append. Sources and contracts are stable for the
  declared independent read-only Verifier; Coder did not launch Verifier.

### Implementation and wire identities

Registered `development_validation/v2` adds `worker_memory_pressure/v1` without
altering either historical v1 tuple or hash. Its configuration SHA-256 is
`7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`.
Bootstrap remains `acceptance_pending/v1`. Fixtures confirmed historical hashes
`7aa849f1f125fed55f10cd03f96c08c4c3908bc66933eb16f565db9774319043`
and `f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9`.

Service captures one launch observation and pins the whole-process budget
`min(floor(available/4),2147483648)`. Worker independently validates the
job/launch/generation/request binding, profile/hash/epoch/policy and arithmetic;
live probes cannot expand it. The actual resource guard uses injected monotonic
clock/probe/timer seams for deterministic fixtures, warning below536870912 once,
stopping below268435456 continuously for3000ms, and resetting at equality.
Initialization above ceiling refuses source access. Existing other resource
limits, cooperative stop, candidate/publication ownership and cleanup remain.

Direct wire additions:

- Budget: `resdb-worker-memory-budget-v1`.
- Summary: `resdb-worker-memory-summary-v1`, fixed nullable numeric fields,
  canonical UTF-8 <=4096 bytes; null is distinct from zero, no sample history.
- Full Rebuild handoff/result: `resdb-index-worker-fast-handoff-v4` /
  `full_rebuild_result_v4`.
- Ordinary launched Worker request/result: `resdb-index-worker-request-v4` /
  `resdb-index-worker-result-v4`. Non-policy historical envelopes retain names.
- Reasons: `resource_memory_budget_insufficient`, `resource_working_set`,
  `resource_available_memory`, `resource_memory_probe`; all have
  `resource_failure` attribution. Invalid budget/evidence binding is
  `worker_memory_binding_invalid`.
- Actual coordinator/Worker producer, canonical codecs, Service ack/recovery,
  lifecycle/timing schema validation and existing display-facing LastError
  consume the evidence. Existing Editor UI displays that LastError. No broad
  query wire migration or raw settings UI was added.

### Changed files

All paths below are relative to the repository. Historical dirty changes were
preserved; this list identifies task-touched files, not exclusive file ownership.

- `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProductionExecutionProfileControl.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/ProjectService.Common.ps1`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
- Under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:
  `WorkerMemoryPolicy.cs` (new), `WorkerMemoryPolicyContractTests.cs` (new),
  `ProductionExecutionProfile.cs`, `ProductionExecutionProfileActivationCommand.cs`,
  `SourceEpochWorkerGate.cs`, `SourceEpochProductionWorkerSession.cs`,
  `FastFullRebuildCoordinator.cs`, `FastFullRebuildProduction.cs`,
  `IndexWorkerProtocol.cs`, `IndexWorkerRuntime.cs`, `ProductionProjectService.cs`,
  `FullRebuildIncrementalProduction.cs`, `ExternalControlAdapter.cs`,
  `IndexLifecycleReceipt.cs`, `IndexJobPhaseTiming.cs`,
  `FullRebuildV2ActivationContractTests.cs`, `FullRebuildFailureAttribution.cs`,
  `FullRebuildFailureAttributionContractTests.cs`, `Program.cs`,
  `UnityResDB.ProjectService.Poc.csproj`.
- `docs/contracts/production-execution-profile-v1.md`
- `docs/contracts/index-worker-control-v1.md`
- `docs/contracts/fast-full-rebuild-v2.md`
- This task file, append-only Result.

### Development self-checks (distinct from frozen acceptance)

Retained under `.codex-artifacts/unityresdb-validation/evidence/project-service/`
with run IDs `task094-a1-dev1` through `task094-a1-dev10`. Cumulative execution
time **395594ms /600000ms**; no budget exhaustion. Every owned run cleanup is
`removed`, with persistent User/Machine environment unchanged. The original
failures remain in their immutable result/transcript files:

| Run | Exit/status | Elapsed ms | Original failure and bounded correction |
| --- | --- | ---: | --- |
| dev1 | 1/failure | 26663 | Compiler/nullability/fixture exception and local name wiring corrected |
| dev2 | 1/failure | 40291 | Actual Worker failure exit1 had been expected as0 in fixture; corrected outcome expectation |
| dev3 | 1/failure | 34869 | Guard reason was hidden by route cancellation; actual session source-boundary checkpoint and reason translation connected |
| dev4 | 1/failure | 35278 | Initial insufficient-budget reason lacked resource-failure classification; mapping added |
| dev5 | 1/failure | 35472 | Generated Service profile activation lacked idle admission; fixture corrected |
| dev6 | 1/failure | 35394 | Generated idle state lacked initialization/completed-active prerequisites; fixture corrected |
| dev7 | 1/failure | 40130 | Adjacent postcommit attribution precedence regressed; original gate-detail precedence restored outside memory translation |
| dev8 | 1/failure | 59005 | Adjacent success fixture threw during canonical result validation; retained evidence, diagnostic-only exception output added |
| dev9 | 1/failure | 41388 | TASK-093 overflow diagnostics missing from adjacent success result constructor; three existing active fields connected |
| dev10 | 0/success | 47104 | Main18/18 and original adjacent15/15; both graphs clean |

All original adjacent assertions were retained. The dev9 diagnostic established
`Meta coverage diagnostics are not bounded canonical project-relative paths`;
validation was not relaxed. Initial-refusal terminal validation also permits a
nonzero startup elapsed value while retaining initial Working Set, stop and
no-low-interval semantics. Dev1/dev2 have retained transcripts but not complete
separate native build outputs; do not infer full build-log coverage for them.
Dev3 onward retain the four separate bounded dotnet logs in addition to transcript.

### Sole frozen acceptance

Exact command executed once, without a RunId override:

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-worker-memory-policy -HardTimeoutSeconds 600
```

- Attempt: **Attempt1**, run ID `20261014T064000563Z`.
- Exit **0**, status **success**, elapsed **45353ms /600000ms**.
- Source snapshot SHA-256:
  `d71416d6f9f95caccb87c66f0fa8170f6c974ceabc8784d3531f36e9c80ed0ce`.
  Runner checks at restore/build/test boundaries and final read-only recomputation
  agreed. Sources were not edited during the frozen run.
- Serial pinned SDK10.0.300 locked restores and Release/win-x64 Harness and
  production Sidecar dependency builds passed; both builds0 warnings/0 errors.
  Restore/build commands and complete bounded outputs remain in transcript and
  `dotnet-1.log` through `dotnet-4.log`.
- Focused **18/18**. One named adjacent failure-attribution suite **15/15**,
  original assertions retained; no additional run-control/full suite selected.
- Original error `none`, cleanup `removed`, cleanup error `none`, persistent
  environment `unchanged`. No leaked owned run is claimed; evidence directory
  remains intentionally retained.
- Evidence root:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261014T064000563Z/`.
  `result.json`9073 bytes; transcript15137 bytes; four dotnet logs1033/1707/983/1678
  bytes, each below4MiB. Transcript SHA-256
  `fc0796e881396b7c5377524a47abc484fda5c122a9f3e8f2f2e2bd551289cfbc`.
  Dotnet1..4 SHA-256 respectively:
  `d84bb96d61c4145a483702cf045b2de92f85a10969c127072abba0904d3c84b4`,
  `5afefc415a0054c9935cf0e4828b9c25a0272d56970ba4c7d85dd98e619686ff`,
  `cae35ac7f735cab448ae2826a37256fec324fb85b1887750d2f1f6f7552ca8ab`,
  `956ca85737af279f55998d89c82394ca260dd25c3e15ccff388271dbd1787a9a`.

The runner source digest intentionally has a declared bounded surface; it does
not include these directly changed Editor/contracts files. Their final SHA-256
identities separately pin the stable review surface:

| File | SHA-256 |
| --- | --- |
| Editor/Control/UnityResDBProductionExecutionProfileControl.cs | `a9801c99943eede848356ad5a4e2b3a0965dbb6936e7579fc446663d0b05bc05` |
| docs/contracts/production-execution-profile-v1.md | `9331ab7cc7985664378936c03829bdf287d0098482dca6eb5dc7fdae11eca339` |
| docs/contracts/index-worker-control-v1.md | `d3c67a9eb8dfd8222d54ec66039c7c0745f74e9f82ee6d7e448992509de7e20f` |
| docs/contracts/fast-full-rebuild-v2.md | `cb46101ee420253290c56630591de2dfb2e0f30f3260f6b9cbe1b22d104df7af` |

All ten lock digests were checked unchanged at runner boundaries and read-only
recomputed after acceptance. Relative to `Packages/com.rice.unity-resdb/Tools~/`:

| Lock | SHA-256 |
| --- | --- |
| project-service-poc/src/UnityResDB.ProjectService.Poc/packages.lock.json | `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b` |
| project-service-poc/src/UnityResDB.ProjectService.Poc/packages.validation.lock.json | `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11` |
| fact-aggregator-poc/locks/UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json | `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338` |
| fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/packages.lock.json | `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad` |
| fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/packages.validation.lock.json | `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317` |
| unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/packages.lock.json | `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792` |
| unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/packages.lock.json | `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b` |
| stable-reader-poc/src/UnityResDB.StableReader.Harness/packages.lock.json | `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801` |
| stable-reader-poc/src/UnityResDB.StableReader.Poc/packages.lock.json | `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27` |
| resdb-mcp/src/UnityResDB.Sidecar/packages.lock.json | `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad` |

### Evidence coverage and limits

Deterministic fixtures use the actual guard and actual
`FastFullRebuildWorkerProcess.RunAsync`/production session/coordinator terminal
producer with injected clock/probe/timer, rather than an alternate guard.
They exercise exact3000ms sustained pressure, transient recovery, initial
source-boundary count0, probe failure plus secondary diagnostic failure, prior
active preservation, candidate abort, terminal canonical read, Service ack and
numeric LastError consumption. A separate owned generated fixture activates v2
only in its generated store and exercises the actual Service launcher and child.

Frozen numeric examples: launch4294967296 -> ceiling1073741824; sustained
first/min/stop available134217728 at250/3250ms -> duration3000 and stop WS100;
initial WS1073741825 -> insufficient before source access; transient recovery at
268435456 ->250ms interval with no failure; unreadable stop probe stays null,
not zero. Standalone guard fixtures separately cover warning equality, WS
equality/crossing, safe arithmetic/cap/zero, disjoint periods, forged bindings
and bounded/invalid evidence. Secondary diagnostic errors retain the initiating
memory reason; adjacent suite retains postcommit recovery/cancellation behavior.

NOT RUN: Unity/Editor compile or UI interaction, MCP, BatchMode, real/private
resource reads, Dataset capture, real ZT Full Rebuild, profile activation in any
real project, Runtime release/install, performance/calibration/full regression,
commit/push. No AIServer Memory/Wiki query, persistent User/Machine/PATH write,
process kill/reset/clean or historical Result rewrite occurred.

The policy is sampled cooperative enforcement, not an OS allocation limit.
Generated acceptance proves the stated source semantics and owned wiring only;
it does not establish suitable hardware, real workload performance, complete ZT
index or installed Runtime behavior. Independent scoped read-only Verifier is
the next authorized actor; real release/install/profile activation and ZT
Attempt5 remain separate and NOT AUTHORIZED.

## Verifier Result — Attempt1 (FAIL / PARTIAL, 2026-10-14)

Independent read-only frozen-scope review completed. The frozen generated
acceptance is valid, but two direct ordinary Worker consumers do not close the
declared evidence/display chain. No BLOCKER; both are P2 frozen requirements,
not theoretical hardening. Writer and reviewer released.

1. P2: `ExternalControlAdapter.cs:1332` uses
   `IndexWorkerResult.ExpectedSchema` for a persisted result instead of its
   actual `result.Schema`. The ordinary Worker emits memory-policy v4 at
   `IndexWorkerRuntime.cs:891`. Normal completion
   (`ProductionProjectService.cs:757`) and recovery
   (`ExternalControlAdapter.cs:1000`) do not supply a schema override. Lifecycle
   schema therefore disagrees with the hashed result file, and
   `IndexJobPhaseTiming.cs:898` rejects timing with
   `worker_timing_identity_mismatch`. This violates truthful lifecycle/timing
   binding for the new result envelope.
2. P2: normal ordinary failure (`ProductionProjectService.cs:768`) and recovery
   (`ExternalControlAdapter.cs:1017`) project only `FailureMessage` to Service.
   The numeric `MemorySummary` is separate; `CompleteActiveIndex` does not add
   it to `LastError`. Only Fast completion at `ExternalControlAdapter.cs:1461`
   calls `MemorySummary.Describe()`. Ordinary memory failures therefore lose
   launch/ceiling/trigger/duration evidence in the existing UI, violating the
   direct reader/display acceptance and contract lines323-327.

Confirmed: one Service launch sample and fixed quarter-available/capped2GiB
budget, full attempt bindings, startup source-read refusal, warning once,
exact3000ms sustained pressure, equality recovery/disjoint reset, actual Fast
Worker/session/coordinator and Service child, canonical terminal/ack, prior-active
protection, candidate abort, secondary-error and timer cleanup. Old v1 hashes
and bootstrap remain unchanged; no real project is activated by v2 registration.
The18 focused fixtures cover Fast terminal/Service child but not these ordinary
completion/recovery consumers. Existing test PASS does not refute the findings.

Evidence: run `20261014T064000563Z`, exit0,45353ms, primary18/18 and original
adjacent15/15. Two graph build logs support0 warnings/0 errors. Independently
recomputed322-input source snapshot
`d71416d6f9f95caccb87c66f0fa8170f6c974ceabc8784d3531f36e9c80ed0ce`
matches frozen Result. Five log sizes/hashes, ten locks, Editor and three
contract hashes all match. `result.json`9073 bytes/SHA256
`74e461680d1e9aa0e7809a74fd242f1049adad118e73754e4cf468b642452b27`.
dev1..10 receipts are retained, cumulative395594ms; dev1..9 failures and dev10
success preserved. Frozen owned run root absent, cleanup receipt removed.
Environment unchanged remains the runner receipt statement, not a new check.
dev1/2 native-log limitation remains disclosed.

NOT RUN: new tests/build/restore, Unity/Editor/UI/MCP/BatchMode, real/private
resources, Dataset, ZT Full Rebuild, real activation, Runtime release/install,
performance/hardware calibration,600s continuous real run or full regression.
Verifier modified no source, contract, task card or evidence; no Coder contact,
new agent or repair occurred.

Completed: frozen source/generated review; two P2 findings returned once.
Next actor: User/Planner.
Next action: decide current repair, deferral or risk acceptance. If repaired,
recheck only ordinary v4 schema/lifecycle/timing and numeric failure projection
plus immediate regression. No automatic Attempt2 or operational attempt.

## Attempt2 Coder Result — 2026-10-14 (immutable)

- Authorization: User accepted the two-P2 repair; this Result is scoped to the
  Attempt2 authorization above. Attempt1 Coder/Verifier reports and receipts
  remain immutable.
- Actor: existing `resdb.coder.deep`, sole writer, no extra agent/session.
- Functional verdict: **PASS**, source/generated repair Coder gate.
- Evidence status: **COMPLETE** for focused repair and named adjacent acceptance;
  original-finding-only independent read-only recheck is pending.
- Writer released after this append; no additional edits/tests or Verifier launch
  by Coder. Parent may admit the declared finding-only Verifier.

### Two-P2 repair and touched surface

`ExternalControlAdapter.CompleteActiveIndex` records the actual `result.Schema`
for a persisted ordinary terminal result rather than assuming v3. Its existing
result SHA-256, launch identity, ack/lifecycle binding and explicit Fast schema/
hash precedence remain. Normal `ProductionProjectServiceHost.CompleteIndex` and
`TryRecoverTerminalIndex` both reach this consumer; v4 Worker timing and Service
timing now agree with the actual hashed result.

The same ordinary failed/blocked completion consumer adds
`MemorySummary.Describe()` to the existing failure message before ack/status
projection. Numeric evidence is retained within the existing4096-character
message bound by shortening the general text if necessary, with surrogate-safe
truncation. FailureCode is not replaced. Normal/recovery therefore expose the
same launch/budget/threshold/trigger/interval numbers in existing LastError/UI.
Published/cancelled outcomes do not gain an error projection. Fast continues
using its existing reason/classification/summary and explicit result binding;
it passes no ordinary result to this addition. Publication and initiating/
secondary-error precedence were not redesigned.

Only these files were touched during Attempt2, under
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:

- `ExternalControlAdapter.cs`: actual persisted schema and common ordinary
  numeric failure projection.
- `ProductionProjectService.cs`: existing host completion method exposed as
  `internal` so Harness calls the actual normal production consumer.
- `IndexWorkerRuntime.cs`: optional memory probe/clock/timer dependencies for
  existing ordinary Worker entry, directly forwarded to the actual guard;
  production callers retain system defaults.
- `WorkerMemoryPolicyContractTests.cs`: four deterministic fixtures added to
  existing focused selector; count18 ->22. No original assertion was weakened.
- This task file: append-only Result. No profile/policy/contract/UI/query redesign.

### Actual fixture chain and immediate regression

New fixtures are success/failure crossed with normal/recovery consumers:
`ordinary_v4_success_normal_lifecycle_timing`,
`ordinary_v4_success_recovery_lifecycle_timing`,
`ordinary_memory_failure_normal_numeric_status`, and
`ordinary_memory_failure_recovery_numeric_status`.

Each creates an owned generated project/store, ordinary full_index claim and
actual production scanner/manifest/request. One injected launch observation
forms the pinned v2 budget. Actual `IndexWorkerProcess.RunAsync` produces the
canonical v4 terminal result and real Worker timing. Successful cases publish;
failed cases inject initial Working Set1073741825 against ceiling1073741824,
with launch available4294967296, yielding the exact insufficient-budget reason
and numeric summary without consuming real low memory.

Normal cases call the existing host completion consumer. Recovery cases call
`ProductionIndexJob.ReadRecoveredResult` and the actual adapter recovery consumer
on a durable terminal request/result with the already admitted timing session.
This exercises persisted recovery bindings and convergence; it does not claim
a new whole-host process-restart experiment. Assertions cover lifecycle actual
v4 schema/result hash/launch/ack hash, Worker request/result timing hashes,
Service timing `valid` with empty invalid reason and exact lifecycle hash,
failure ack and persisted canonical v3 status/LastError containing full numeric
Describe, initiating reason, unchanged result hash, prior-active equality,
owned staging cleanup and disposed memory timer. Successful LastError remains
empty. No mocked substitute result or string-only test is used.

All original18 focused assertions and original15 adjacent failure-attribution
fixtures remain and passed, retaining the Fast initiating/secondary failure,
publication/postcommit recovery/cancellation and cleanup immediate regression.

### Development self-check allowance

All attempts retained under
`.codex-artifacts/unityresdb-validation/evidence/project-service/`.
Cumulative execution **281617ms /600000ms**. No development budget exhaustion.
Each command used the exact prefix
`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-worker-memory-policy`
plus the two arguments shown below. Every receipt cleanup is `removed`, cleanup
error `none`, persistent environment `unchanged`.

| RunId | HardTimeoutSeconds | Exit/status | Elapsed ms | Original failure / bounded correction |
| --- | ---: | --- | ---: | --- |
| task094-a2-dev1 | 600 | 1/failure | 23871 | Fixture used activation result as snapshot and wrong WriteRequest arity |
| task094-a2-dev2 | 560 | 1/failure | 22834 | Wrong WriteRequest arity remained; corrected to existing two-argument API |
| task094-a2-dev3 | 550 | 1/failure | 47081 | Newly generated ordinary fixture did not produce Service timing |
| task094-a2-dev4 | 500 | 1/failure | 46283 | Diagnostic established lifecycle schema/hash correct; fixture lacked manifest/launch timing transitions; actual session transitions connected |
| task094-a2-dev5 | 459 | 1/failure | 38102 | Fixture read current status using obsolete v1 reader; corrected fixture reader |
| task094-a2-dev6 | 421 | 1/failure | 38475 | Historical v2 projection required active generation; fixture switched to direct strict canonical current v3 status consumer |
| task094-a2-dev7 | 383 | 0/success | 64971 | Focused22/22 + original adjacent15/15; both graphs clean |

All original failure receipts/transcripts and available complete native logs are
retained. Dev1/2 reached only Harness restore/build and therefore have dotnet1/2;
dev3..7 reached both graphs and retain dotnet1..4. Temporary diagnostic stdout
added to isolate dev3/4 was removed before freeze; assertions stayed unchanged.

### Sole Attempt2 frozen acceptance

Executed exactly once with no RunId override:

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-worker-memory-policy -HardTimeoutSeconds 600
```

- Run ID **20261014T074455664Z**, exit **0**, status **success**, elapsed
  **46969ms /600000ms**, original error `none`.
- Focused **22/22**; only named adjacent
  `focused-full-rebuild-failure-attribution` original **15/15**. No extra suite.
- Serial SDK10.0.300 pinned locked restore and Release/win-x64 Harness +
  production Sidecar dependency graph builds passed; both0 warnings/0 errors.
- Frozen source SHA-256
  `0536d7a171dccbeca5868008a8e4e5c333156d249009e4918cb6d7afac1c1314`.
  Runner boundary checks and final read-only recomputation agreed. No sources
  changed during frozen execution. Attempt1 digest/evidence is unchanged history.
- Owned cleanup `removed`, error `none`, persistent User/Machine environment
  `unchanged`, evidence intentionally retained.
- Evidence root
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261014T074455664Z/`.
  Complete bounded transcript and native restore/build outputs retained:

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| build-and-suite-transcript.log | 15435 | `8197b92a1225e9d480d3e81b1617aa6fd9d87115620b0ed8b4fd153389d3146c` |
| dotnet-1.log | 1032 | `9d91ce332a26035341c728c26c1b07a4d850889503bd353a78464e6ad62e7732` |
| dotnet-2.log | 1707 | `c60b6200ff5f58421baf5cb32133328a25804740fedaa36d05de3eb056dec70b` |
| dotnet-3.log | 982 | `61660a6d3b6259b09192ec0e298b8835406cdddf49a6c22429411d68eb050ef5` |
| dotnet-4.log | 1678 | `883c3e86074ab4f8d7b41e6f042a71bb023eb4c70c46a4ccfe5d485fa9653bd0` |
| result.json | 9056 | `75a3735f109f52f3b63fca9f14b13903c3f55ecfc91c3a6be9f7c95768af9f0b` |

All logs are below4MiB. Four native logs correspond to Harness locked restore,
Harness Release build, production locked restore and production Release build.
Environment checks and owned cleanup are runner evidence, not a live acceptance.

All ten lock files were checked unchanged at runner boundaries and read-only
recomputed; their exact paths/hashes remain the immutable Attempt1 lock table
above. No lock was edited. Bounded runner digest exclusions were separately
recomputed for the unchanged Editor/contract review inputs:

| Input | SHA-256 |
| --- | --- |
| Editor/Control/UnityResDBProductionExecutionProfileControl.cs | `a9801c99943eede848356ad5a4e2b3a0965dbb6936e7579fc446663d0b05bc05` |
| docs/contracts/production-execution-profile-v1.md | `9331ab7cc7985664378936c03829bdf287d0098482dca6eb5dc7fdae11eca339` |
| docs/contracts/index-worker-control-v1.md | `d3c67a9eb8dfd8222d54ec66039c7c0745f74e9f82ee6d7e448992509de7e20f` |
| docs/contracts/fast-full-rebuild-v2.md | `cb46101ee420253290c56630591de2dfb2e0f30f3260f6b9cbe1b22d104df7af` |

No memory-policy/profile/schema/reason identity changed in Attempt2:
`development_validation/v2` hash remains
`7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`;
historical v1/bootstrap identities remain confirmed by existing fixtures.

NOT RUN: Unity/Editor compile or UI automation, MCP/BatchMode, real/private
resources/Dataset, real project activation, Runtime publish/install, ZT Full
Rebuild, hardware/performance/calibration/full regression, Git stage/commit/push,
persistent env/PATH/registration writes, process kill/reset/protected cleanup,
AIServer Memory/Wiki, extra agents. Heavy dirty/protected state was preserved.

Remaining boundary: source/generated Coder repair PASS is ready for only the
original-finding/immediate-regression independent Verifier. Real operations and
installed Runtime/Unity UI acceptance remain separately unauthorized and unrun.

## Verifier Result — Attempt2 (PASS / COMPLETE, 2026-10-14)

Independent read-only recheck is limited to the two Attempt1 P2 findings and
their immediate source/generated regressions. Both findings closed; none remain
open. Review stopped. This completes TASK-094 source/generated acceptance only.

- P2-1 closed: `ExternalControlAdapter.cs:1345` uses actual `result.Schema`
  for persisted ordinary results while preserving explicit Fast schema/hash
  precedence. Normal completion and persistent recovery share this consumer.
- P2-2 closed: `ExternalControlAdapter.cs:1172` appends complete bounded
  `MemorySummary.Describe()` for ordinary failed/blocked projection, shortening
  ordinary prose if necessary within4096 characters and preserving surrogate
  boundaries. Original reason remains; published/cancelled outcomes do not gain
  an error. Existing ack, LastError and canonical v3 status carry the summary.
- Four new fixtures use actual ordinary `IndexWorkerProcess.RunAsync` v4
  result/Worker timing, followed by real normal host completion or
  `ReadRecoveredResult` and `TryRecoverTerminalIndex`. Assertions cover actual
  schema/hash/launch/ack/lifecycle binding, Service timing valid, numeric failure
  projection, success without error, result immutability and timer/staging cleanup.
  Recovery uses an already admitted timing session; whole-host restart is not
  claimed or required by this grant.

Frozen run `20261014T074455664Z`: exact declared command, HardTimeout600,
exit0,46969ms, primary22/22 and original adjacent15/15. Logs confirm both actual
Harness and production Sidecar dependency graphs with0 warnings/0 errors.
Independently recomputed322-input source snapshot
`0536d7a171dccbeca5868008a8e4e5c333156d249009e4918cb6d7afac1c1314`
matches frozen Result. Six evidence file sizes/hashes, ten locks, Editor and
three contract identities match. No policy/profile/contract identity changed
in Attempt2. dev1..7 receipts retained, cumulative281617ms, six failures and
dev7 success preserved. Frozen run root absent and cleanup receipt removed.
Environment unchanged is supported by runner receipt, not a fresh rerun.

NOT RUN: new tests/build/restore, Unity/Editor/UI/MCP/BatchMode, real/private
resources, Dataset, real activation, Runtime release/install, ZT Full Rebuild,
hardware/performance calibration, full regression or whole-host restart.
Verifier modified no source, task card or evidence, did not contact Coder,
and did not expand the audit. Generated PASS does not prove real operations.

Completed: original two P2 findings and direct regressions closed; TASK-094 DONE.
Next actor: User/Planner.
Next action: align an independently authorized operational gate. No automatic
activation, deployment, ZT run, commit or push.
