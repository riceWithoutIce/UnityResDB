# TASK-077: Full Rebuild run control and diagnostics closure

## Status

DOING

- Parent: `TASK-075-representative-rebuild-v2`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `attempt10_partial_fast_status_reader_mismatch`
- User accepted design direction on2026-10-09. This card creation does not
  dispatch source work, deploy Runtime or authorize another real run.

2026-10-09 interruption: User prioritized persistent toolchain PATH pollution.
TASK-078 owns exact local cleanup, SDK environment policy and bounded validation.
No further TASK-077 build/selector, Runtime deployment or real run is performed
during this interruption. Existing attempts remain immutable. After TASK-078
and the user-owned Codex restart, return to the directly participating generated
binding-constructor design review; do not silently retry Attempt 4.

Post-restart check on 2026-10-09: TASK-078 cleanup and user-owned Codex restart
are complete. Process/User/Machine PATH contain no ResDB residue. Return to
binding-constructor design alignment; this does not authorize Attempt 5 edits,
build/selector execution, Runtime operations or a new real run.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Exact model/reasoning: session-profile-routing-v1.md registry.
- One named source authorization covers a coherent Coder/generated-validation
  stage followed by one stable-snapshot read-only Verifier. Parent waits;
  exclusive writer. Findings return together to User, no parallel repair.

## Problem and objective

TASK-075's one real run failed at305073ms with resource_elapsed_time. Its
acceptance_pending profile had both performance target and hard elapsed limit
300000ms, and handoff round deadline was derived from the same limit. Service
also exited1 with UnauthorizedAccessException; the denied operation/path/stack
were not retained. Worker continued; Service status was stale. User reported
Cancel unavailable, but exact UI conditions at that instant were not captured.
Product restart recovered a failed terminal ack/lifecycle; no index published.

Unify task budget, original-job control/recovery, truthful Editor status and
bounded diagnostics. Provide enough actual production measurements to attribute
candidate cost without a separate scanner or repeated narrow patches. This task
does not claim that removing the300s limit itself accelerates indexing.

Frozen evidence: TASK-075 Stage C Attempt1 and independent Stage D review,
`.codex-artifacts/task075-stagec-attempt1-20261009/`. Preserve original failure.
Installed S5 is historical evidence, not permission to edit immutable dist.

## Accepted design rules

1. Performance target and stop budget are distinct.300s is a later optimization
   goal,600s is the current complete/correct product acceptance target. Neither
   alone causes failure/candidate destruction. A completed correct slower result
   can be functional PASS with performance FAIL.750s is the TASK-075 operational
   cancel boundary, not a universal shipped default.
2. One explicit task budget governs the actual operation. Service/Worker/phase
   checks may not silently impose another300s/600s cap or restart a timer to
   extend remaining budget during phase transitions or recovery. On budget
   expiry initiate cooperative cancellation and bounded cleanup; expiry is not
   terminal completion. Process-local monotonic clocks need a defined handoff
   and recovery accounting, not unqualified comparison across processes.
3. Command lifecycle is authoritative for unfinished work. Process liveness,
   publication and command completion remain distinct. Service loss exposes
   control-service failure/task confirmation or recovery state. Existing recovery
   observes the same job/launch, handles cancel/terminal convergence and does not
   launch another Worker or assume old status proves current progress.
4. Cancel targets the current matching unfinished command. Include claimed work
   in eligibility; do not gate solely on Service running/request presence. Keep
   identity/ownership and existing slots. Requested/waiting-for-Service,
   cancelling and cancelled-with-cleanup are distinct. A completed command cannot
   be cancelled again; repeated clicks do not create duplicate requests.
5. Publication already effective stays effective. Cancel must not roll back or
   remove a published generation. Published-but-unclosed commands use existing
   completion/recovery behavior; preserve the original initiating error and
   report cleanup failure separately rather than masking it.
6. Keep memory/disk/source/configuration/ownership/integrity/publication guards.
   No disable-validation, administrator-run or ACL workaround based merely on
   the generic Access denied message. Diagnose its operation/path/stack first;
   fix the attributable in-scope cause if established. If diagnosis cannot prove
   it in generated/source scope, return that exact gap rather than invent a fix.
7. Reuse existing runtime observations for bounded inventory,meta/manifest,
   source-read/parse,Aggregator-write,validation,publication/cleanup measurements.
   Record actual boundaries,counts/units,overlap and unavailable fields. Preserve
   accumulated progress on failed/cancelled paths.133634/0 failure counters are
   not file throughput; manifest_baseline/candidate_build are broad boundaries.
   No new resource enumeration or rereads purely to measure performance.

## Coherent execution scope and design gate

- Start with bounded source attribution of actual profile/budget consumers,
  Service failure diagnostics, claimed-job recovery/cancel path and production
  progress producers. Produce one concise responsibility/budget mapping.
- Before implementation freeze the replacement default stop policy, its
  configuration source/unit,expiry reason,shared budget origin and recovery
  accounting. User has not selected a universal numeric stop default or granted
  unlimited runs.750s may be an explicit generated/test case, not an invented
  product default. Material choice returns once to User/Planner within this card;
  no new patch task merely to make that decision. Implementation waits for that
  design gate and named source execution authorization.
- After the gate, implementation may touch directly affected production profile,
  handoff/runtime checks,Service supervisor/host/control/Editor view,existing
  diagnostics/timing/progress and their exact producer/consumer codecs/tests.
  Update current contracts/readers for approved semantics end to end; no required
  migration/compatibility with obsolete development generated state. Do not
  reset any real target or rewrite historical receipts/configurations.
- Reuse existing claims,lifecycle,identity,locks and cancellation delivery.
  No new task registry,recovery daemon,polling monitor,OS watcher,stall inference
  framework,automatic retry or alternate Full Rebuild route. No parser/reader/
  database performance rewrite without measured evidence and new decision.

## Verification and acceptance

- One focused generated selector via existing Run-Contract-Tests.ps1; exact
  selector name and bounded adjacent fixtures recorded before execution. Use
  real production components; Program test dispatch remains Harness guarded.
- Deterministic tests: target crossed without cancellation;explicit stop expiry;
  shared remaining budget across phases/recovery;claimed-job Cancel with stale/
  missing Service status;single Worker identity after Service loss;cancel delivery
  on existing recovery path;requested-versus-terminal cleanup;published-result
  preservation;failure diagnostics and accumulated counters/timing retention.
  Fake clocks/injected failures,not real5/10/12.5-minute sleeps or external kills.
- Meaningful generated integration must prove control effect,not only enabled
  button or test substitute. Unknown denied-path cause remains disclosed.
- Independently validate production and Harness graphs,0warning/error; run only
  named focused/adjacent checks,protect locks and owned output cleanup. Inclusive
  automated validation hard600s;first actual failure stops,original error kept,
  no hidden retry/new attempt. Exact wrapper commands/counts/provenance/source
  snapshot/lock hashes/elapsed/cleanup and remaining limits required in Result.
- Stable Result admits one read-only deep Verifier,target300/hard600s. Scope is
  frozen rules,production integration and nearest regression;no full-source
  audit/build rerun/extra suites. Parent persists consolidated findings.
- Source/generated PASS is not Editor execution,Runtime activation,cancellation
  acceptance,ZT correctness or<=600s performance evidence. Matching immutable
  release/Fixture operational gates and one new ZT run require later explicit
  grants. Keep these stages within the coherent roadmap,not silent automation.

## Protected boundaries and non-goals

- ZT and Fixture resources,settings,UPM/config,queues,Runtime,DBs and evidence
  untouched. No Unity/MCP launch/control,test,Service restart,process kill or real
  Full Rebuild/Dataset capture. No private source/meta reads or Assets enumeration.
- No dist edits,new release/install,full regression,AIServer Memory/Wiki,
  git stage/commit/push or unrelated dirty-state cleanup.
- User/Planner owns material product choices and later operational grants.
  Development reset allowance is not authorization to delete real Library state.

Completed: accepted direction captured as one coherent planned task.
Next actor: User/Planner.
Next action: authorize bounded Coder design-attribution stage; freeze outstanding
default budget/recovery policy before implementation. No agent dispatched.

## Design Attribution Authorization - 2026-10-09

User agreed to continue the declared next action. Grant covers one bounded
read-only Coder design-attribution stage with exact resdb.coder.deep profile,
not implementation,tests/builds or operational actions. Parent waits for completion
and appends returned proposal; Coder does not edit source,contracts,task cards or
evidence. Head baseline f6a33cd21b07490c374be6b73ea42d1a56e2ca11; existing dirty
state is preserved and not a product gate. Stable TASK-075 frozen evidence and
actual release behavior remain authoritative historical facts.

Output: one concise budget/control responsibility map; attributable current
paths for timeout,claimed-job recovery/cancel and Service exception diagnostics;
recommended minimal default-stop/recovery-accounting policy with alternatives
and unresolved facts; production measurement boundaries and exact focused test
proposal. Separate deterministic source contradictions from unknown runtime
Access denied cause/UI state. No broad audit or new framework. Target300s,
hard600s inclusive report; partial evidence reported at budget, no hidden retries.
Implementation gate stays CLOSED until material default policy is frozen and
source/generated execution authorized. Verifier follows admitted implementation
snapshot, not an extra audit of this preliminary design attribution.

## Read-only Coder Design Attribution Result - 2026-10-09

COMPLETE. resdb.coder.deep subagent,gpt-5.6-sol/max. Parent waited for completion.
Coder changed no files,ran no tests/build/restore/Unity/MCP/resources or child
agents. Planner persists this report; source implementation gate remains CLOSED.

Confirmed source mapping:

- ProductionExecutionProfile.cs:339-387 supplies300000ms target AND maximum;
  FastFullRebuildProduction.cs:790-814 derives min(600000,maximum) round deadline.
  Its launcher:655-680 and Worker IndexWorkerRuntime.cs:2620-2637,2754-2774 use
  distinct local stopwatches. Recovery:965-989 starts another full waiting budget.
  There is no single end-to-end budget. TASK-075305073ms failure is attributable
  to the resource time limit,not a performance-only marker.
- ProductionProjectService.cs:319-352 and ExternalControlAdapter.cs:1837-1848,
  1889-1994 recover the same claimed live Worker via lifecycle/PID/start/launch/
  heartbeat. Terminal recovery:1023-1073 validates original identity. This is an
  existing foundation,not a reason to add another task registry/daemon.
- ExternalControlAdapter.ProcessCancel:1706-1765 only inspects request when local
  ActiveWorkers !=1,missing claimed live work. Editor ProjectWindow:685-695
  eligibility uses Service running/draining or request,not claim even though
  claim is read at1541-1572. Deterministic omission matches a possible failure
  state; exact historical Cancel UI state remains unproven.
- UnityResDBServiceLaunch:114-218,226-277 drains bounded8KiB stderr; Supervisor:
  639-675 reports exit/code. Sidecar Program:8-65 reduces exception to type and
  message,losing stack/context. No denied path/operation/ACL cause is proven.
  Minimal diagnostic proposal: bounded exception chain/stack plus stable operation
  code and owned-relative path at relevant boundaries; diagnostic failure stays
  secondary,does not mask initiating error. Do not infer an Access denied fix.
- FastFullRebuildProduction:175-209,214-287,332-485 already observes inventory,
  manifest/routes/Aggregator/publication/progress and Worker memory/timing;
  FastFullRebuildCoordinator:703-744 has overlapping real operation scopes;
  IndexWorkerProtocol:473-537 and IndexWorkerRuntime:909-1022,1914-1970 contain
  source/meta bytes/time,provider/bridge,writer/transaction/heartbeat counters.
  Reuse applicable real producers and preserve accumulated failure snapshots;
  do not invent values,read resources again or treat133634/0 as file throughput.

Coder candidate policy, NOT APPROVED:

- Suggested default600000ms stop,300000ms performance target and explicit750000ms
  fixture; durable claim/admission start; shared handoff remaining budget,
  no phase/recovery resets,process-local monotonic accounting and bounded UTC
  recovery deadline counting downtime. Invalid/backward wall clock would report
  recovery blocked. Expiry cooperatively cancels then uses existing bounded
  cancellation grace; publication preserved.
- Planner rejects the suggested300s performance pass/fail line: current product
  target remains600s,300s later optimization.600s default stop is only a proposal
  and recreates a target/stop boundary overlap; not silently adopted.
- Origin/remaining/accounting are proposals awaiting policy freeze,not new
  accepted requirements. Avoid adding generalized wall-clock anomaly handling
  or a persisted budget field matrix without proving the minimal need. Existing
  identity/canonical contract changes need end-to-end consumers if selected.
- Planner direction for next decision: explicit finite operation stop budget
  independent of600s target; TASK-075 explicitly uses750s. No universal shipped
  numeric default or unlimited policy inferred at this stage. Distinguish request
  waiting/click time from admission budget,and cancellation request from cleanup.

Proposed focused selector focused-rebuild-run-control-closure with deterministic
production-backed profile/handoff/launcher/recovery/Editor eligibility fixtures:
cross-target no auto-cancel;explicit expiry/cooperative cancel;remaining budget
not reset by phase/recovery;claimed-live task cancel with stale Service;single
Worker launch;idempotent cancel/status/cleanup;publication preservation and
separate cleanup error;bounded diagnostics;failed metric retention;explicit750s
case. No minute-long sleeps or external kills. Candidate nearest suites: Worker
terminal convergence6,Fast terminal repair4,v2 activation6,timing9; exact scope
to be frozen before authorized execution,not run by this attribution.

Completed: single read-only design attribution with concrete gaps and proposals.
Next actor: User/Planner.
Next action: freeze minimal explicit stop-budget policy,admission origin and
recovery accounting,then issue coherent implementation/generated/Verifier grant.
No source repair,release/deploy,real run,stage/commit/push authorized or performed.

## Budget Policy Freeze and Implementation Attempt 1 Authorization - 2026-10-09

User accepted the proposed policy and agreed to continue implementation/generated
verification/independent review within TASK-077. This dated entry supersedes the
earlier CLOSED source gate; historical attribution and declined proposal remain.

- Current performance acceptance target600000ms;300000ms later optimization only.
  Neither is an automatic failure/cancel line. Do not retain300s performance
  failure classification or choose600s/750s as a universal hard-stop default.
- Each Full Rebuild must have an explicit finite stop budget separate from
  performance target. The normal supported configuration/command path must carry
  it and display its units/meaning. No implicit unlimited mode or hidden numeric
  fallback. If no explicit valid budget is selected, expose actionable budget
  configuration admission state; do not start or invent a value. Reuse current
  settings/profile/command primitives with minimum added surface.750000ms is an
  explicit generated fixture and later TASK-075 run choice only,not applied now.
- Budget starts at durable admission/claim; human click/request waiting reported
  separately. Phase changes,handoff and Service recovery do not reset it. Service
  downtime counts. Use process-local monotonic time and minimally persisted origin/
  deadline/remaining representation needed for coherent recovery; raw ticks cannot
  be compared across processes. No generalized clock-anomaly framework; inability
  to establish remaining budget must be explicit,never silently extend it.
- Expiry requests cooperative cancellation through existing same-job machinery,
  then bounded existing grace/cleanup. Terminal completion is separate. Preserve
  effective publication and original failure; no new process-kill policy. Any
  existing owned-child termination remains subject to proven exact PID/start/
  launch ownership,never external process termination for this source task.

Implementation grant: existing scope above,minimum direct contract/codec/current
consumer revisions,one focused selector `focused-rebuild-run-control-closure`.
Primary fixtures cover all frozen control/budget/diagnostic/metric rules using
real production boundaries and fake clocks/injected failures. Fixed adjacent
checks: WorkerTerminalConvergence6,FastTerminalRepair4,v2 activation6,timing9;
report exact existing method names and actual counts,do not broaden suites.
One bounded existing validation-wrapper invocation (including its pinned locked
restore and separate serial production/Harness build paths),HardTimeoutSeconds600,
first failure stops/no automatic retries. No external Unity/MCP/real resources,
install/release/real run,stage/commit/push. Preserve other dirty work and locks.

Coder may update directly relevant frozen contracts and append one immutable
Attempt1 Result to this card,including source snapshot,exact changed files,
command/exits,primary/adjacent counts,original errors,evidence/cleanup and NOT RUN.
Do not edit TASK-075 reports or prior attribution. If generated diagnosis cannot
establish the historical denied path,diagnostic closure with explicit unknown
cause is acceptable; do not fabricate source repair/root cause or claim runtime
acceptance. Production coverage and claims-based cancel integration required;
test-only implementation or button-only proof is insufficient.

Stable successful validation admits one resdb.verifier.deep read-only subagent
automatically under this grant,target300/hard600;parent waits and persists report.
Failure returns User/Planner without new attempt or repair. Review existing frozen
requirements/core flows/declared evidence and immediate regression,not full audit.
Completed: product budget policy frozen;one coherent source chain authorized.
Next actor: resdb.coder.deep.

## Implementation Attempt 1 Result - 2026-10-09

FAILED. The one authorized wrapper invocation ran exactly once and stopped on
the first focused fixture failure. No repair, retry, second attempt or Verifier
was started.

- Command: `Run-Contract-Tests.ps1 -Selector
  focused-rebuild-run-control-closure -HardTimeoutSeconds 600`.
- Run ID: `20261009T091346869Z`.
- Source snapshot SHA-256:
  `63c74ca0743a4ef1996910bf6d6521f0155375f083831b07b3933b003b01020f`.
- Wrapper elapsed: `39397ms`; evidence status: `failure`; owned run cleanup:
  `removed`; cleanup error: `none`.
- Evidence receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/
  20261009T091346869Z/result.json`.
- Harness graph build: PASS. Validated outputs were Project Service, Stable
  Reader, Fact Aggregator, Unity YAML Provider and Provider Harness.
- Production graph build: PASS. Validated outputs were Sidecar, Project Service,
  Stable Reader, Fact Aggregator and Unity YAML Provider.
- Primary execution stopped at `explicit_budget_command_contract`: `0/1`
  passed before the stop. Expected primary total remained `10`.
- Original error: `ProjectServiceContractException: External project
  configuration has an invalid v2 binding contract.` The stack attributes the
  rejection to `ExternalProjectConfiguration.Validate`, through
  `ExternalControlStore.ReadConfiguration`, the activation harness constructor,
  and `ExplicitBudgetCommandContract`. This result does not establish a new
  root cause or authorize repair.
- Not run after first failure: remaining nine primary fixtures, Worker terminal
  convergence `6`, Fast terminal repair `4`, Full Rebuild v2 activation `6`,
  phase timing `9`, and the read-only Verifier.
- Also not run: Unity, Runtime activation, real resources, real Full Rebuild,
  consumer/device/performance/release acceptance, install, publish, stage,
  commit or push. The historical Access-denied operation/path/root cause remains
  unknown.

Completed: Attempt 1 failure and wrapper evidence preserved without retry.
Next actor: User/Planner.
Next action: decide whether to authorize a separately scoped diagnosis/repair
and a new validation attempt. Attempt 1 itself is closed.

## Planner Receipt Disposition - 2026-10-09

Received stopped Coder final result and wrapper failure receipt. Attempt-level
status **PARTIAL**: implementation written and both build graphs passed,but
focused behavior validation failed before meaningful primary coverage. Retain
Coder's FAILED validation result above immutable. Task remains DOING,not accepted.
No Verifier admitted because the required focused chain did not pass.

Established current failure location is fixture configuration admission through
ActivationHarness,not proof the new budget/cancel behavior fails or passes.
Do not label it fixture-only root cause until attributable comparison shows why
the actual strict v2 binding is invalid. No validation weakening allowed.
Remaining9 primary and fixed25 adjacent checks NOT RUN; no runtime/performance
claim,source acceptance or deployment. Full changed-file inventory/graph command
and protected-lock hashes are not included in the abbreviated Coder Result;
this is a handoff evidence gap to complete with the next admitted source attempt,
not inferred from cumulative dirty work. Original source snapshot and receipt
retained;owned run removed,staging remains empty,no commit/push.

Next action proposed: one bounded diagnosis of the activation fixture binding
producer versus strict current consumer;only if attributable,repair the original
TASK-077 validation/configuration setup without weakening canonical checks,and
run a newly authorized focused chain. Material production-contract contradiction
returns to design. No Attempt2 dispatched or run under Attempt1's grant.

## Attempt 2 Narrow Binding Attribution/Repair Authorization - 2026-10-09

User agreed to the declared next step. Grant covers one continuous Coder
attribution/repair/generated validation and,only on full success,independent
read-only Verifier chain. Preserve Attempt1 unchanged. Same budget policy and
production scope;no new features or second implementation redesign.

- Diagnose exact fixture producer/strict consumer discrepancy causing
  ExplicitBudgetCommandContract -> ActivationHarness -> configuration Validate
  failure. Compare current canonical formal binding fields/identity to approved
  contract,not only exception text. Existing strict checks must remain enabled.
- If the fixture uses an obsolete/invalid formal binding,fix only its construction
  and directly reused generated setup through actual production helpers. Do not
  hardcode a digest,relax validation,relabel legacy configuration or skip assertions.
  If a production contradiction is demonstrated,return one design finding rather
  than invent a new semantic repair under this fixture grant.
- Preserve Attempt1 budget/cancel/diagnostic implementation. No unrelated fixes,
  new broad audit,validation transcript rewrite or real-project mutation. Static
  attribution edits stop at proven gap;avoid repeated patching of unknown causes.
- One fresh focused-rebuild-run-control-closure wrapper invocation with unique
  run id,HardTimeoutSeconds600,existing pinned restore/serial separate production
  and Harness graphs.10 primary plus fixed6/4/6/9 adjacent;first failure stops,
  original error andcleanup retained,no retry or automatic Attempt3.
- Complete handoff evidence: exact attempt changed files (separate from earlier
  dirty baseline),all TASK-077 implementation files from attributable history,
  source snapshot,commands/exits,protected lock identities,graph provenance,
  actual primary/adjacent counts,original error andowned evidence/cleanup.
  Unknown historical Access denied cause remains explicit.
- On full successful validation,parent dispatches resdb.verifier.deep against
  stable snapshot,review frozen TASK-077 requirements/core control flows/declared
  evidence and nearest regressions only,target300/hard600,parent waits.
  No real Unity/MCP/Runtime install/release orZT run,resource reads,process control,
  stage/commit/push,AIServer Memory/Wiki,extra suites or broadened implementation.

Coder appends immutable Attempt2 Result;failure returns User/Planner. Result
must not claim production/runtime/performance PASS from generated tests alone.
Next actor: resdb.coder.deep. No new operational run authorized.

## Attempt 2 Interrupted Dispatch Resume - 2026-10-09

User requested continuation after interruption. Original subagent unavailable in
current agent registry;no Attempt2 Result/new validation receipt found and default
ActivationHarness binding construction remains unrepaired. No dotnet/focused
test process observed. CIM process inspection failed at local provider loading,
not a product failure;do not use it as validation evidence. Resume same Attempt2
grant with a new exact-profile Coder after these ownership checks. Before any
wrapper,Coder must confirm no existing owned run/active validation and preserve
all prior evidence;unknown occupancy stops,never duplicate a run. This does not
grant Attempt3,second Attempt2 invocation,scope expansion or process termination.

## Implementation Attempt 2 Result - 2026-10-09

FAILED. The resumed Coder completed the authorized narrow binding attribution
and fixture repair,then ran the one authorized fresh wrapper exactly once. The
wrapper failed during toolchain initialization before restore,build or fixture
execution. Per first-failure-stop,no retry,second invocation or Verifier started.

- Preflight found no `dotnet` process,no focused validation process and no
  Attempt2 owned run. The only run directory was the retained historical
  `task039-coder-20260918`;the latest receipt was still Attempt1. The earlier CIM
  provider failure was not retried or treated as product evidence.
- Attributed discrepancy: the default
  `FullRebuildV2ActivationContractTests.ActivationHarness` selected
  `resdb-project-config-v2` but created no authoritative
  `ProjectSettings/UnityResDBSettings.json` and omitted `CaptureEnabled`,
  `InstanceRuleVersion` and `SettingsHash`. The unchanged strict consumer must
  reject that shape as `external_configuration_binding_invalid`.
- Attempt2 repair changed only
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/`
  `UnityResDB.ProjectService.Poc/FullRebuildV2ActivationContractTests.cs`.
  Its default fixture now uses production
  `UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes` and `Load`,then
  constructs the formal configuration from the loaded project id,instance id,
  settings hash,roots and excludes. Strict validation was not relaxed,no digest
  was hardcoded,and Attempt1 budget/cancel/diagnostic semantics were unchanged.
  Post-edit file SHA-256:
  `d29aed4d7bea8fb5a4468936bf36e5cf067a21bdb45846661f9d118ce78bef70`.
- Exact command: `Run-Contract-Tests.ps1 -Selector
  focused-rebuild-run-control-closure -HardTimeoutSeconds 600`;wrapper exit `1`.
  Run ID `20261009T101024682Z`;source snapshot SHA-256
  `2a5dee9ad040745b9d9d210ef74d5a08c6cc019173e1986f4f54ef16216b41cd`;
  elapsed `43ms`;status `failure`;owned cleanup `removed`;cleanup error `none`.
  Receipt: `.codex-artifacts/unityresdb-validation/evidence/project-service/`
  `20261009T101024682Z/result.json`.
- Original error: `ProjectService.Common.ps1:558` invoking `dotnet --version`
  failed because `StandardOutputEncoding is only supported when standard output
  is redirected`. The wrapper was launched from the current PTY. No `dotnet`
  child remained. This is wrapper/environment evidence,not a product-contract
  or repaired-fixture failure,and the authorized no-retry rule leaves the repair
  behavior unverified.
- Graph provenance: pinned locked restore NOT RUN;Harness graph NOT RUN;
  production graph NOT RUN. Primary `0/10`;Worker terminal convergence `0/6`;
  Fast terminal repair `0/4`;Full Rebuild v2 activation `0/6`;phase timing `0/9`.
  All fixtures are NOT RUN,not failed behavior assertions.
- Protected lock identities observed for the attempt were:
  project-service `packages.lock.json`
  `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
  project-service `packages.validation.lock.json`
  `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
  provider RID lock
  `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Aggregator production/validation
  `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad` /
  `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
  provider Harness/production
  `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792` /
  `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`,
  Stable Reader Harness/production
  `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801` /
  `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`,
  and Sidecar `packages.lock.json`
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Attempt1 did not persist its full changed-file inventory,and the interrupted
  agent left no attributable change manifest. The cumulative dirty source cannot
  be separated reliably from other same-day work,so this Result does not guess
  that missing inventory from timestamps. Attempt2's single file above is exact.
- NOT RUN: Unity,MCP,Runtime activation,real resources,real Full Rebuild,
  consumer/device/performance/release acceptance,install,publish,stage,commit or
  push. The historical Access-denied operation,path and root cause remain unknown.

Functional verdict: INCONCLUSIVE. Evidence status: PARTIAL.

Completed: narrow fixture attribution and repair were completed;the single
authorized validation attempt stopped at wrapper initialization and was preserved.
Next actor: User/Planner.
Next action: decide whether to authorize a new validation attempt for the repaired
fixture under a non-PTY wrapper invocation;Attempt2 itself is closed.

## Attempt 3 Validation-only Authorization / Environment Admission - 2026-10-09

User requested continuation of the proposed validation-startup step. Non-PTY
direct and captured `dotnet --version` both succeeded with pinned10.0.300 in the
actual tool root. No product/wrapper edits needed or granted. Existing dotnet
PID30680 resolves to unrelated Unity2022.3.62f3 Roslyn VBCSCompiler,not this suite;
do not stop it. Check exact owned run root before execution;no duplicate run.

Grant: one new non-PTY focused-rebuild-run-control-closure wrapper invocation,
HardTimeoutSeconds600,unchanged Attempt2 repaired source,10 primary and fixed
6/4/6/9 adjacent plus required pinned restore/serial two graphs. First failure
stops without source fix/retry. On full success stable evidence admits declared
read-only Verifier automatically. No runtime/Unity/MCP/resources/deploy/release,
process kill orGit publication. Parent may perform validation directly; no Coder
implementation needed. Preserve previous attempts and classify any failure.
Environment probes above are read-only SDK probes,not focused wrapper invocations.

## Attempt 3 Non-PTY Validation Result - 2026-10-09

PARTIAL. One wrapper invocation,exit1,no source edit/fix/retry/Verifier.
Command: Run-Contract-Tests.ps1 -Selector focused-rebuild-run-control-closure
-RunId task077-attempt3-20261009-nonpty -HardTimeoutSeconds600,non-PTY.
SDK10.0.300 and pinned locked restore succeeded;Harness compilation failed with
0warnings/2errors. FullRebuildV2ActivationContractTests.cs:1103,1104 reference
UnityResDBProjectBindingSettings unqualified;CS0103 name not in current context.
Existing ProjectBindingAdmissionContractTests.cs:18 uses the shared Editor
namespace alias. This identifies a fixture reference/compilation gap,not a new
budget/cancel behavioral finding. No production check weakening is indicated.

Source snapshot unchanged2a5dee9ad040745b9d9d210ef74d5a08c6cc019173e1986f4f54ef16216b41cd.
Receipt .codex-artifacts/unityresdb-validation/evidence/project-service/
task077-attempt3-20261009-nonpty/result.json;status failure,elapsed22792ms,
cleanup removed/error none. Receipt preserves generic dotnet exit1 but omits
compiler output;exact CS0103 diagnostics retained in this Result from command
output. Attempt2 PTY error did not recur. No test assertion executed.
Production graph NOT RUN;10primary and25adjacent NOT RUN. Unknown historical
Access denied cause remains. No real-project/Runtime/source edit orGit publication.

Completed: authorized non-PTY attempt stopped on first build failure.
Next actor: User/Planner.
Next action proposed: fixture-only shared-type namespace qualification for the
two CS0103 references and one new validation chain;no new product semantics,
no broad audit,no repeated environment investigation. Not executed under this grant.

## Attempt 4 Fixture Type Reference Repair Authorization - 2026-10-09

User authorized the proposed fixture-only namespace qualification and one new
non-PTY validation chain. Added shared production-settings type alias in
FullRebuildV2ActivationContractTests.cs;two call sites now resolve to the existing
linked Editor type. No changed assertions/production semantics/validation checks.
One focused-rebuild-run-control-closure wrapper invocation,HardTimeoutSeconds600,
required graphs and10primary+6/4/6/9adjacent,first failure stops/no retry.
Full successful chain admits existing declared read-only Verifier automatically.
Planner performs this one-line repair and validation directly;no extra Coder
needed. Real projects/Unity/MCP/Runtime/resources/release/stage/commit/push excluded.

## Attempt 4 Result / Repeated Fixture Binding Gap - 2026-10-09

PARTIAL. Exact repair:one shared Editor type alias in
FullRebuildV2ActivationContractTests.cs,no assertions/production semantics changed.
One non-PTY wrapper run task077-attempt4-20261009-nonpty,exit1. Pinned restores
and separate serial Harness/production builds PASS,each0warnings/0errors.
Primary8/9 before first failure (expected10). First8 main fixtures passed;
claimed_live_cancel_reuses_worker_identity rejected during another fixture
ExternalControlHarness constructor,ExternalControlContractTests.cs:1723,strict
ExternalProjectConfiguration.Validate:511 invalid v2 binding contract.
Primary10th and fixed25adjacent NOT RUN;Verifier NOT RUN. No retry/extra repair.
Exact receipt:
.codex-artifacts/unityresdb-validation/evidence/project-service/
task077-attempt4-20261009-nonpty/result.json. Receipt/source snapshot/elapsed/
cleanup remain in the immutable file;previous Attempts unchanged.

Repeated same formal-binding producer gap in different shared harnesses triggers
the agreed design-return rule. Do not authorize another isolated missing-field
patch by inference. Next proposal:consolidate directly participating generated
formal-binding setup onto existing production settings/configuration helpers,
preserve required legacy/negative-fixture intent and strict current validation,
then one coherent focused validation. No whole-repository fixture migration.
8 passing primary fixtures are partial evidence,not wholeTASK077 acceptance or
claimed-live Cancel/real Unity/runtime/performance proof. Historical denied path
still unknown. No true project/runtime/deployment/process-control/Git writes.
Next actor User/Planner;agree bounded fixture-construction design before Attempt5.

## Attempt 5 Result / Formal Settings Path Boundary - 2026-10-09

PARTIAL. User authorized the coherent fixture-construction change. The direct
positive `ExternalControlHarness` constructor now derives settings through
`UnityResDBProjectBindingSettings.CreateAdoptionBytes` and `Parse`, then emits a
complete v2 `ExternalProjectConfiguration` with the formal instance rule,
capture flag and settings hash. No production validation or negative-fixture
semantics were changed.

One non-PTY wrapper invocation was executed:
`focused-rebuild-run-control-closure`, RunId
`task077-attempt5-20261009-nonpty`, HardTimeoutSeconds `600`. Locked restore,
Harness Release build and Production Release build passed with 0 warnings and
0 errors. The focused selector reached primary `8/9`; the ninth primary
`claimed_live_cancel_reuses_worker_identity` stopped during Harness setup.
The formal settings helper rejected the fixture's historical JSON-escaping root
`Assets/美术<&>` as `settings.coverage.roots[1] is not a canonical Unity asset
path`. No focused assertions for that fixture or later adjacent groups ran.

Receipt:
`.codex-artifacts/unityresdb-validation/evidence/project-service/`
`task077-attempt5-20261009-nonpty/result.json`; source snapshot
`3d1f23c0ce9524162a1213700728e65bb3e36045e75a4a72d07c299d29a83a0c`, elapsed
`35475ms`, `cleanup_outcome=removed`, persistent environment unchanged, and
owned run root absent. No Verifier was admitted. Existing Attempts 1-4 remain
immutable.

This is a fixture-contract boundary, not permission for another patch. The
historical special-character JSON case must be explicitly classified as a
codec/legacy fixture with a valid formal binding, or the test must use a valid
Unicode-only asset path. User/Planner must choose before a new Attempt 6.
No Unity/MCP, Runtime, real resources, Full Rebuild, commit or push was run.

## Attempt 6 Result / Formal Exclusion Grammar Boundary - 2026-10-09

PARTIAL. The approved fixture tightening changed the formal settings roots to
`Assets` and `Assets/美术`; no production source or assertion semantics changed.
One non-PTY wrapper invocation was run as
`task077-attempt6-20261009-nonpty`, HardTimeoutSeconds `600`. Locked restore,
Harness Release build and Production Release build passed with 0 warnings and
0 errors. The selector again reached primary `8/9`; the ninth primary stopped
while constructing the same positive Harness because `Assets/美术/**` is not a
valid v2 exclusion rule. The formal grammar requires recursive directory form
`**/<directory-name>/**`.

Receipt:
`.codex-artifacts/unityresdb-validation/evidence/project-service/`
`task077-attempt6-20261009-nonpty/result.json`; source snapshot
`db2fc0001dff277ab82c1241885efff86cfd2ce266baef20b6160e4f4a245197`, elapsed
`32256ms`, `cleanup_outcome=removed`, persistent environment unchanged, owned
run root absent. Primary 10 and all adjacent groups were NOT RUN; Verifier was
not admitted. Attempt 5 remains immutable.

The remaining correction is fixture-only: use the formal recursive exclusion
syntax (or omit that extra exclusion if the scenario does not need it). Do not
relax the production exclusion grammar and do not auto-retry. User/Planner must
authorize a new Attempt 7 if this bounded fixture correction is desired.

## Attempt 7 Result / Formal Root Overlap Boundary - 2026-10-09

PARTIAL. The approved fixture correction changed the exclusion to the formal
recursive form `**/美术/**`; no production contract or assertion was changed.
One non-PTY wrapper invocation ran as `task077-attempt7-20261009-nonpty`,
HardTimeoutSeconds `600`. Locked restore, Harness Release build and Production
Release build passed with 0 warnings and 0 errors. The selector again reached
primary `8/9`; the same positive Harness then stopped because formal settings
reject roots `Assets` and `Assets/美术` as overlapping/nested. Primary 10 and
all adjacent groups were NOT RUN; Verifier was not admitted.

Receipt:
`.codex-artifacts/unityresdb-validation/evidence/project-service/`
`task077-attempt7-20261009-nonpty/result.json`; source snapshot
`10669ac192a4e9250aa36c83f1ae137729bc66d328c924ed07d56b726539537b`, elapsed
`36615ms`, `cleanup_outcome=removed`, persistent environment unchanged, owned
run root absent. Attempts 1-6 remain immutable.

The fixture should use only the formal root `Assets`; the Unicode directory can
remain represented by the recursive exclusion `**/美术/**` inside that root.
This is the final input-shape correction for the currently visible issue, not a
reason to relax root-overlap validation. Do not auto-retry; a new Attempt 8
requires explicit User/Planner authorization.

## Attempt 8 Result / Authoritative Settings Boundary - 2026-10-09

PARTIAL. The approved minimal binding used `roots=["Assets"]` and
`excludes=["**/AIWork/**"]`; no production contract or assertion changed. One
non-PTY wrapper invocation ran as `task077-attempt8-20261009-nonpty`,
HardTimeoutSeconds `600`. Locked restore, Harness Release build and Production
Release build passed with 0 warnings and 0 errors. The selector reached primary
`8/9`; the ninth positive Harness then failed when the adapter performed formal
admission because the synthetic project had no authoritative
`ProjectSettings/UnityResDBSettings.json`. Generated configuration alone is not
the formal binding source.

Receipt:
`.codex-artifacts/unityresdb-validation/evidence/project-service/`
`task077-attempt8-20261009-nonpty/result.json`; source snapshot
`3cb56b439b994b3958fbff2c32bcc2cbe6932da7fd2d05804517d4c82cf5d224`, elapsed
`35933ms`, `cleanup_outcome=removed`, persistent environment unchanged, owned
run root absent. Primary 10 and all adjacent groups were NOT RUN; Verifier was
not admitted. Attempts 1-7 remain immutable.

The remaining fixture design is now clear: seed the synthetic project's own
`ProjectSettings/UnityResDBSettings.json` through the formal settings producer,
then load that file as the authoritative source before writing the generated
configuration. This stays inside the owned synthetic run root and does not
touch the real FixtureProject. It must be a new, explicitly authorized Attempt
9; do not weaken formal admission or bypass the settings read.

## Attempt 9 Result / Adjacent Status Reader Mismatch - 2026-10-09

PARTIAL. User authorized the synthetic authoritative-settings producer. The
only source file edited in this attempt was ExternalControlContractTests.cs:
the positive Harness writes formal adoption bytes to its synthetic project's
ProjectSettings/UnityResDBSettings.json when absent, refuses a different existing
binding, and then uses the production Load method before generating configuration.
No production contract, assertion, or real FixtureProject setting was changed.

One non-PTY wrapper invocation ran with selector
`focused-rebuild-run-control-closure`, RunId
`task077-attempt9-20261009-nonpty`, HardTimeoutSeconds `600`, exit `1`.
Pinned locked restores and separate serial Harness/Production Release builds
passed with 0 warnings and 0 errors in each graph. Primary fixtures are now
`10/10 PASS`, including claimed-live cancellation and terminal published cancel
rejection. These are generated/source evidence, not live Editor acceptance.

The first adjacent group, Worker terminal convergence, completed `4/6`:
- worker_live_wait_preserves_active_claim: FAIL
- worker_exit_missing_result_fails_closed: FAIL

Both failed while reading Service status: strict deserialization into the old
ExternalServiceStatus model rejected the `command` field. Read-only attribution
confirmed PublishStatus emits ExternalServiceStatusV3, while these fixtures call
Store.ReadStatus (old model). ReadStatusV3 already exists. The failure does not
yet prove a production-reader defect; do not relax strict JSON validation or
downgrade the producer to satisfy old fixture readers.

Remaining fixed adjacent groups (Fast terminal repair 4, v2 activation 6, phase
timing 9) were NOT RUN. No retry, additional source repair, or Verifier dispatch
occurred. Primary PASS does not close the full TASK-077 validation gate.

Frozen evidence:
- branch: codex/resdb-development
- HEAD: f6a33cd21b07490c374be6b73ea42d1a56e2ca11; staging empty
- source_snapshot_sha256:
  f483d3d5a06bfdcfb8d567496fda6683ed59f8f4465fad0c76a4e284e2ef3455
- receipt: .codex-artifacts/unityresdb-validation/evidence/project-service/task077-attempt9-20261009-nonpty/result.json
- elapsed_milliseconds: 39256
- cleanup_outcome: removed; cleanup_error: none; owned run root absent
- persistent_environment: unchanged; User/Machine PATH have no ResDB entries
- source snapshot recomputed after failure and unchanged

The bounded original_error field retains only the tail of the stack; the
retained_log_tail preserves both fixture names and the initiating JSON error.
Previous Attempts 1-8 remain immutable. No Unity/MCP, Runtime publish/install,
real resources, Dataset capture, Full Rebuild, full regression, commit or push.

Next actor: User/Planner. Proposed next step is a coherent fixture-reader
alignment across the directly participating adjacent group, preserving existing
state/claim/error assertions and current v3 status semantics. A new repair and
validation attempt requires authorization; no automatic Attempt 10.

## Attempt 10 Result / Fast Status Reader Mismatch - 2026-10-09

PARTIAL. The authorized reader alignment changed the two Worker terminal
convergence fixtures to `ReadStatusV3`; their state, claim, error and terminal
assertions were unchanged. No production source or status schema changed.

One non-PTY wrapper invocation ran with selector
`focused-rebuild-run-control-closure`, RunId
`task077-attempt10-20261009-nonpty`, HardTimeoutSeconds `600`, exit `1`.
Pinned locked restores and separate serial Harness/Production Release builds
passed with 0 warnings and 0 errors. Primary fixtures `10/10 PASS`. Worker
terminal convergence `6/6 PASS`. Fast terminal repair stopped at its first
fixture, `fast_persisted_handoff_without_result_blocks_once`, reported `0/1`.

That fixture still calls the old `ReadStatus` after the production status writer
has emitted v3; strict deserialization rejects the v3 `command` field. The
remaining Fast terminal repair fixtures and fixed adjacent groups (v2 activation
6, phase timing 9) were NOT RUN. No retry or Verifier dispatch occurred.

Frozen evidence:
- branch: codex/resdb-development
- HEAD: f6a33cd21b07490c374be6b73ea42d1a56e2ca11; staging empty
- source_snapshot_sha256:
  f4942650eda3b228792679c33e45dc46e187f5b905c352c53f6664ea55f52e32
- receipt: .codex-artifacts/unityresdb-validation/evidence/project-service/task077-attempt10-20261009-nonpty/result.json
- elapsed_milliseconds: 36400; cleanup_outcome=removed; cleanup_error=none
- owned run root absent; persistent environment unchanged; User/Machine PATH clean

Next actor: User/Planner. The next coherent repair should align the directly
participating Fast terminal repair status readers (and any same-selector positive
reader occurrences) to v3 while preserving strict malformed/legacy fixture intent.
A new Attempt 11 requires explicit authorization; no automatic continuation.

## Attempt 11 Result / Fast Reader Alignment Reached, Adjacent v2 Reader Still Legacy - 2026-10-09

PARTIAL. The authorized narrow change switched the three positive Fast terminal
repair status assertions to `ReadStatusV3`; state, claim, terminal, error and
legacy/malformed assertions were unchanged. No production status schema or
reader implementation was changed.

One non-PTY wrapper invocation ran as
`task077-attempt11-20261009-nonpty`, with
`-Selector focused-rebuild-run-control-closure` and
`-HardTimeoutSeconds 600`, exit `1`. Harness and Production Release builds
passed with 0 warnings and 0 errors. Focused primary fixtures were `10/10`,
Worker terminal convergence `6/6`, and Fast terminal repair `4/4`. The chain
then stopped in the adjacent Full Rebuild v2 activation group at `2/3`:
`v2_blocked_ack_binds_persisted_result_v3` still calls legacy `ReadStatus` and
strict deserialization rejects the current v3 `command` property. This is a
fixture-reader alignment issue; it does not justify weakening strict protocol
validation or changing the v3 producer.

Frozen evidence:
- branch: `codex/resdb-development`
- HEAD: `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty
- source_snapshot_sha256:
  `921425f95f5f542c76d05cf17d358942aade6556249bd3a0d10cfd363dd94278`
- receipt: `.codex-artifacts/unityresdb-validation/evidence/project-service/task077-attempt11-20261009-nonpty/result.json`
- elapsed_milliseconds: `37080`; cleanup_outcome: `removed`; cleanup_error: `none`
- persistent environment unchanged; owned run root absent

The Verifier was not admitted because the focused chain did not complete. The
remaining v2 activation and later phase-timing groups were not run. No Unity,
MCP, Runtime deployment, real resources, Dataset capture, Full Rebuild,
performance test, commit or push was performed. Attempts 1-10 remain
immutable.

Next actor: User/Planner. A new attempt would need one coherent alignment of
the directly participating positive v2 activation readers to the current v3
status contract, preserving intentional legacy/negative reader fixtures; no
automatic Attempt 12.

## Attempt 12 Coder Result / Focused Chain Complete - 2026-10-09

PASS for the authorized reader-alignment change. The only source change in this
attempt was the positive `v2_blocked_ack_binds_persisted_result_v3` fixture in
`FullRebuildV2ActivationContractTests.cs`, switched from `ReadStatus` to
`ReadStatusV3`; no production reader, protocol schema, or legacy/negative
fixture semantics changed.

One non-PTY wrapper invocation ran as
`task077-attempt12-20261009-nonpty`, with
`-Selector focused-rebuild-run-control-closure` and
`-HardTimeoutSeconds 600`, exit `0`. Harness and Production Release builds
both passed with 0 warnings and 0 errors. The complete focused chain passed:
primary `10/10`, Worker terminal convergence `6/6`, Fast terminal repair
`4/4`, Full Rebuild v2 activation `6/6`, and phase timing `9/9`.

Frozen Coder evidence:
- branch: `codex/resdb-development`
- HEAD: `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty
- source_snapshot_sha256:
  `7c43dc7ad1820d7f2fc07be023fde77a2651fcada7dd0b9f7743f15d03fe6ac1`
- receipt: `.codex-artifacts/unityresdb-validation/evidence/project-service/task077-attempt12-20261009-nonpty/result.json`
- elapsed_milliseconds: `44303`; original_error: `none`
- cleanup_outcome: `removed`; cleanup_error: `none`; owned run root absent
- persistent environment: unchanged

Not run: Unity/MCP, Runtime deployment, real resources, Dataset capture, Full
Rebuild, performance validation, full regression, commit or push. This is
synthetic/source evidence only. The stable snapshot is now ready for the
read-only Verifier review of the frozen scope and nearest regressions.

Next handoff: `resdb.verifier.deep`; action: read-only frozen-scope review;
gate: verify Attempt 12 change and complete focused evidence without modifying
source, task card or receipt.

## Attempt 12 Verifier Result / Frozen Scope Accepted - 2026-10-09

`PASS_WITH_FOLLOW_UP`. The read-only Verifier found no new blocking finding in
the Attempt 12 change or its nearest regressions. The positive v2 blocked-result
fixture now reads the current v3 status contract; blocked ack/reason, result
schema and SHA, single launch, Worker phase, and claim retirement assertions
remain intact. Negative and exceptional fixtures were not weakened.

Evidence binding is self-consistent: branch
`codex/resdb-development`, HEAD
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, empty staging, and recomputed
source snapshot
`7c43dc7ad1820d7f2fc07be023fde77a2651fcada7dd0b9f7743f15d03fe6ac1` match the
Attempt 12 receipt. The receipt reports success, original_error `none`,
10/10, 6/6, 4/4, 6/6, 9/9, cleanup `removed`, persistent environment
`unchanged`, and no owned run root.

The Verifier did not rerun restore/build/selector. Unity/MCP, Runtime
deployment, real resources, Dataset capture, Full Rebuild, performance, and
full regression remain NOT RUN. Remaining follow-up gates are production
Editor/Runtime and real-resource behavior, cancellation/recovery, `<=600s`
performance, and the prior `Access denied` root-cause attribution. They are
separate operational gates and are not blockers for this synthetic/source
closure.

Disposition: `PASS_WITH_FOLLOW_UP`; stop this review here. Next actor is
User/Planner for a separately authorized operational gate.
