# TASK-070: Binding state retirement and recovery

## Status

DONE

- Parent task: `TASK-067-fixture-v2-activation`
- Source predecessor: `TASK-069-project-adoption-closure` (historical acceptance preserved)
- Active actor: `User/Planner` (source closure complete)
- Active writer: none
- Dispatch status: `source_generated_pass_done`
- User approved the complete retirement/recovery design and continuation on
  2026-10-07. This source/generated chain covers Coder and the subsequent
  independent read-only Verifier. Real-project recovery is a later gate.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: one binding transition crosses persistent configuration,
  effective profile state, queue ownership, Service readiness and query state.
- Resolve exact model/reasoning from `session-profile-routing-v1.md`; no fallback.

## Objective

Complete the development-stage binding transition so adopting a new identity
retires obsolete auxiliary state instead of leaving Initialize apparently
successful with unusable parallel/profile configuration. Support explicit
completion when the target binding is already committed, preserving valid
target observations and settings. Keep healthy matching Initialize idempotent.

Authority: the 2026-10-07 auxiliary-state retirement/recovery revision in
`docs/contracts/project-binding-and-admission-v2.md`. Accepted prior queue and
query mechanisms are reused, not replaced with a general migration framework.

## Scope

- Production Editor binding transition, control store, parallel-settings and
  execution-profile stores, Project Control presentation and Service supervisor.
- Directly necessary formal capture/cache, Editor query-result, Service/Sidecar
  binding consumers when required for this same transition closure. Do not
  refactor unrelated query or multi-client architecture.
- Existing ProjectBindingAdmissionContractTests and directly adjacent generated
  fixtures; minimal Harness-only dispatch/source-inclusion changes in existing
  projects/scripts if necessary. Production Program must not acquire unguarded
  dependencies on test classes.
- This task's compact append-only results and new owned ignored evidence.
  Planner owns roadmap/parent-task status; no edits to closed TASK-069 history.

## Frozen implementation choices

1. The existing binding transition coordinates each state's owner. Retire
   incompatible confirmed-owned parallel configuration and establish current
   defaults for the target. Do not relabel old accepted evidence.
2. Retire both obsolete effective Build Profile selection and old activation
   acknowledgement. The new default is the existing registry Bootstrap:
   `acceptance_pending/v1`, with its existing unactivated/default semantics.
   Do not inherit `development_validation`, fabricate acknowledgement, or change
   registered profile limits/hashes. Show required indexing confirmation as
   pending; it does not by itself prohibit lightweight query Service readiness.
3. Reuse the existing explicit queue/application reset for incompatible old
   bindings. Recovery after target commit preserves target-owned queue records,
   application progress and valid preferences; no blanket second reset.
4. Provide a visible explicit completion action for the committed-target/old-
   auxiliary case, using the same transition owner. Healthy Initialize remains
   idempotent. An existing Initialize action may expose this explicit completion
   mode, but ordinary startup, UI refresh, query, Retry or callbacks do not repair
   state implicitly. Report binding commit, auxiliary completion, readiness and
   baseline availability independently.
5. Prior-binding completed acknowledgements/status/owner records cease being
   current authority. Preserve original historical evidence; use existing
   history mechanisms or narrowly owned retirement as needed, not broad cleanup.
   Actual live leases and pending requests/claims prohibit switching; do not
   terminate processes or delete locks to manufacture quiescence.
6. Reuse current record/settings-key cache invalidation. In-flight query/UI
   results from a superseded binding must not become current results. Keep
   shared Query Manager, fixed-project clients and old-binding rejection.
   No forced MCP reload, background reconnect system or identity aliases.
7. Preserve published generations, resources/meta, authoritative settings,
   installed Runtime and immutable evidence. Report baseline incompatibility or
   lost continuity truthfully; never start a rebuild from Initialize/recovery.
8. Distinguish identity changes from scope/configuration changes, capture-only
   changes, normal reopen/Retry and Runtime update. Invalidate only applicable
   dependent state; no universal clear-all policy.
9. Before retirement, failure preserves old state. After it starts, expose the
   initiating error and explicit recovery; no false overall success or promise
   of multi-file atomic rollback. Service failure after completed adoption keeps
   the existing bounded Retry semantics without repeating adoption/reset.

## Constraints

- Source edits only; no actual FixtureProject/other-project configuration,
  queue, asset, Runtime or process operations. An open Editor is not authority
  to click initialization/recovery or to use Unity/MCP in this task.
- Preserve existing dirty/untracked work and protected local state. No Git
  add/commit/push, lock changes, real index, private Dataset or ZT resource reads.
- No Unity launch, BatchMode, EditMode suite, live MCP, runtime deployment,
  Full Rebuild, broad regression, benchmark or AIServer Memory/Wiki query.
- Generated disposable validation data uses the existing owned validation-root
  and cleanup/evidence protocol, never system Temp or real Unity Assets.
- Source/generated success does not admit TASK-067 C1r or imply live readiness.

## Non-goals

Lossless legacy migration, new identities/schemas solely to bypass mismatch,
global Library cleanup, automatic cross-day recovery, a second queue namespace,
multi-session redesign and released-user compatibility guarantees.

## Acceptance Criteria

- [ ] Old-to-new identity transition produces coherent target defaults for
  parallel configuration and effective Bootstrap profile, with old confirmations
  retired and all unaffected resources/history preserved.
- [ ] Explicit recovery closes the actual target-committed/old-auxiliary state;
  generated target queue observations and valid settings survive unchanged.
- [ ] Healthy matching Initialize is idempotent; config-only, capture-only,
  Runtime/reopen/Retry boundaries do not cause unrelated reset.
- [ ] Unknown/foreign ownership and live/in-flight operations refuse safely;
  known obsolete records do not masquerade as current ownership or success.
- [ ] Deterministic failures across preparation/retirement/commit/completion
  preserve initiating reason and truthful partial outcome; explicit completion
  works without repeated loss of target work.
- [ ] Existing capture/cache/Service/query consumers use current binding; stale
  async UI results and profile acknowledgements cannot represent target success.
- [ ] Production entry/store path is exercised by generated fixtures, not a
  fixture-only implementation. No implicit index or Service-per-client change.
- [ ] Required isolated Harness and production builds plus the named focused
  chain pass, with stable source-bound handoff and owned cleanup.

## Gate Classification

- Functional hard gates: incorrect default/ownership, target-work loss, false
  transition/readiness/freshness, unsafe process handling and focused failures.
- External prerequisites: declared profile/tool availability and safe owned
  generated validation output; no live Unity requirement for source work.
- Evidence warnings: bounded-run timeout or missing receipt completeness are
  recorded separately, not labelled product performance failure.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Use the existing Project Service wrapper from its scripts directory:
  `./Run-Contract-Tests.ps1 -Selector focused-project-binding-admission -RunId <unique-owned-task070-run> -HardTimeoutSeconds 600`.
- Extend this selector's existing binding tests with the required deterministic
  retirement/recovery cases; preserve all original expectations except those
  explicitly superseded by the frozen design. Report exact old/new counts.
- Retain its existing sole adjacent six-fixture suite; do not add another suite.
- Reuse its locked SDK, isolated real-reference Harness/production graph build
  path, sealed locks and evidence cleanup. No preliminary redundant builds.
- One coherent implementation attempt; source editing/preparation is separate
  from the validation window and is not a 10-minute implementation deadline.
  Authorize at most two bounded wrapper runs: a second run is allowed only for
  a routine in-scope compile/fixture wiring correction from the first, with its
  original error/evidence retained. Behavioral/ownership/cleanup/timeout failure
  or design contradiction stops for Planner; no automatic further attempt.
- Each validation window includes preparation and reporting within 600s,
  reserving final 60s. Do not extend tests at the cutoff. Report actual coding,
  validation and evidence times distinctly; no claim of Unity/runtime acceptance.
- After stable complete PASS and writer release, independent Verifier reviews
  frozen requirements and declared evidence read-only. No rerun by default;
  one bounded review target300s/hard600s, with one consolidated report. Findings
  return to User/Planner; Verifier does not dispatch fixes.

## Result

Coder source/generated result: `PASS`; evidence: `COMPLETE`. Branch
`codex/resdb-development`, HEAD
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. Changed production paths:
`UnityResDBProjectBindingTransition.cs`, `UnityResDBExternalControlStore.cs`,
`UnityResDBProjectServiceSupervisor.cs`, `UnityResDBProjectWindow.cs` and
`UnityResDBImportQueueV2.cs`; generated coverage/build wiring:
`ProjectBindingAdmissionContractTests.cs` and
`UnityResDB.ProjectService.Poc.csproj`. No unrelated dirty path was changed.

Focused wrapper attempts: `2/2`. R1 failed after 17,592 ms at Harness compile
with preserved `CS0103 UnityResDBSettings`; fixtures and Production build did not
run. The permitted same-scope Harness settings-reader wiring repair followed.
R2 passed in 42,021 ms: Harness and Production graphs each built with 0 warnings/
0 errors, primary fixtures increased `12 -> 16` and passed `16/16`, existing
adjacent fixtures remained `6/6`. Both owned run roots cleaned as `removed`.
R2 wrapper source SHA-256 is
`ccf6bf5885c5aa22ec8cbd3c7832c68411ebae2c54f656c9e69207031ac8ff51`;
the task-specific nine-file manifest SHA-256 is
`ed9e8aa9b038d52c60d6f6395ebc99073bc255062a0944c36085ba9e8b85e8fb`.
Full handoff and manifest are in ignored evidence
`task070-binding-state-retirement-20261007/` (handoff <64 KiB).

Unity/BatchMode/EditMode/MCP/live completion/Retry/Runtime deployment/Full
Rebuild/benchmark/device/consumer/performance/release/Git publication are
`NOT RUN`. This PASS admits only the declared independent read-only Verifier;
TASK-067 C1r and live recovery remain unadmitted.

## Next

- Actor: `User/Planner`.
- Action: align the separate TASK-067 Runtime publication/live-recovery gate
  using this accepted source result. Source work and review are complete.
- Gate: no live recovery, runtime publication, rebuild or repository publication.

## Independent Verifier Result - 2026-10-07

Functional `FAIL`; evidence `PARTIAL`; one P1, zero BLOCKER. Nine-file manifest
and each source digest match the frozen handoff, as do R1/R2 receipts. Coder's
16/16 plus 6/6 result and original compile failure remain immutable.

P1: in `UnityResDBProjectBindingTransition.InspectExecutionProfile`, a known-prior
profile pair partially retired by `AuxiliaryRetirementPlan.Apply` cannot be
completed. If active deletion succeeds but ack deletion fails/interruption
occurs, recovery rejects absent active plus the old nonzero-epoch ack as
inconsistent before planning retirement. The reverse incomplete state is also
rejected. Existing failure fixture injects before all auxiliary mutations, not
between the active/ack operations. This violates the frozen explicit recovery
requirement; it is not classified as a normal-path product BLOCKER.

No other frozen-scope finding was returned. Normal defaulting, target-data
preservation, matching retention, ownership refusal and consumer validity have
source/generated coverage, subject to this remaining recovery gap. No test or
live operation was repeated by Verifier. Review returned within its target
window; source/generated findings do not constitute live acceptance.

Full returned report, persisted by Planner:
`.codex-artifacts/unityresdb-validation/evidence/project-service/
task070-binding-state-retirement-20261007/verifier-handoff.md`.

Both roles are stopped; writer `none`. Proposed next scope: only attributable
partial-profile retirement recovery, preserving foreign-state refusal and
target work, plus deterministic failure/recovery tests between actual mutations.
Any repair recheck covers this finding and its immediate regression only.
No repair has been dispatched from this report.

## P1 Finding-Only Repair Authorization - 2026-10-07

- User aligned the finding's impact and approved the proposed narrow repair.
  This authorization covers the same sole Coder and subsequent independent
  finding-only Verifier. Preserve the initial FAIL and all executed evidence.
- Scope: `UnityResDBProjectBindingTransition.cs` and its directly corresponding
  `ProjectBindingAdmissionContractTests.cs`; only indispensable adjacent wiring
  if required to expose a deterministic mutation-boundary fault. No unrelated
  re-audit, schema redesign or generalized migration controller.
- Allow recovery of confirmed-owned, attributable prior-profile residual state
  after only part of retirement completed. Preserve target-owned state, actual
  ownership checks and refusal of unknown/foreign state; do not reinterpret any
  incomplete record as prior-owned merely because its companion is absent.
- Add deterministic failure/interruption coverage between actual active-profile
  and acknowledgement mutations, then explicit completion through the existing
  production entry. Verify original failure reason, eventual completion without
  a second queue reset, unchanged target work and the immediate ownership case.
- Retain current successful normal-path behavior and the agreed Bootstrap
  semantics. No real Fixture state, Initialize/Retry, Runtime or Full Rebuild.
- Verification: the same `focused-project-binding-admission` wrapper and sole
  six-fixture adjacent suite, unique new owned run/evidence. At most two runs:
  second only for routine compile/fixture wiring correction, preserving the
  first error. Behavioral/ownership/cleanup/timeout failure stops. Each run has
  the original 600s inclusive validation/report bound; source editing is separate.
- Stable PASS and writer release admit a read-only recheck limited to this P1
  and immediate regressions, with original deep Profile and target300/hard600.
  No expanded full audit or validation rerun by Verifier.
- Next actor: `resdb.coder.deep`; writer claimed on resume.
- Dispatch status: `p1_repair_authorized_dispatch_pending`.

## P1 Finding-Only Repair Result - 2026-10-07

Coder repair result: functional `PASS`; evidence `COMPLETE`. The source change
is limited to `UnityResDBProjectBindingTransition.cs` and its corresponding
`ProjectBindingAdmissionContractTests.cs` fixture. A transition-owned durable
profile-retirement intent now attributes the target, known prior binding and
exact active/acknowledgement bytes before mutation. Explicit completion accepts
only matching residuals after interruption; active-only or acknowledgement-only
state without attributable intent still refuses closed.

The existing post-commit fixture now fails after actual active-profile removal,
then recovers through production `InitializeDefaultWithOutcome` while preserving
the original error, target queue observation and target settings, without a
second queue reset. Primary fixture count remains `16`; the adjacent suite
remains `6`.

One repair wrapper run passed in 40,066 ms: Harness and Production builds each
reported 0 warnings / 0 errors, primary `16/16`, adjacent `6/6`, original error
`none`, cleanup `removed`. Receipt source SHA-256 is
`64487842d1e86ee2dbe3e5a0cf8b847084f0c36cf33b8082136117fc32e9ce9b`;
the repair nine-file manifest SHA-256 is
`10efd9ed8693e49e7e100a026d69506fb0e91ec834fdc674f80fe44566838c6b`.
New ignored evidence is in `task070-binding-state-retirement-20261007/`.

No Unity/MCP/live recovery/Runtime/Full Rebuild, real FixtureProject/Library
mutation, broad suite or Git publication ran. The initial Verifier FAIL and all
prior evidence remain preserved. Coder writer is released; TASK-070 remains
`DOING` pending the original independent Verifier's read-only, finding-only
recheck of this P1 and its immediate regressions.

## Next - P1 Repair Recheck

- Actor: `User/Planner`.
- Action: original P1 recheck is complete; proceed to separate operational
  alignment without another source audit or test rerun.
- Gate: no live recovery, runtime publication, rebuild or repository publication.

## Independent P1 Recheck and Planner Source Closure - 2026-10-07

- Finding-only Verifier returned `PASS / COMPLETE`; original P1 is `CLOSED`,
  no new finding or adjacent regression. Review stopped within its target window
  without repeating full TASK-070 review or any validation command.
- Durable retirement intent precedes active deletion and binds validated
  target/prior records plus exact residual bytes. The original interrupted
  active/ack window now converges through the production completion entry;
  foreign/no-intent residuals still refuse. The deterministic fixture injects
  after actual deletion and proves byte-identical target queue/settings plus
  idempotent repeated completion.
- Nine-file manifest matches `10efd9ed8693e49e7e100a026d69506fb0e91ec834fdc674f80fe44566838c6b`;
  retained repair receipt matches source
  `64487842d1e86ee2dbe3e5a0cf8b847084f0c36cf33b8082136117fc32e9ce9b`,
  primary `16/16`, adjacent `6/6`, cleanup `removed`, no cleanup error.
- Full returned recheck, persisted by Planner: the existing task evidence
  directory's `p1-repair-verifier-handoff.md`. Prior FAIL and R1 compile evidence
  remain immutable. No test, live action or Git publication was repeated.
- Planner accepts the original scoped review together with this finding-only
  closure: TASK-070 `DONE`, source/generated `PASS / COMPLETE`. Both roles are
  stopped, writer `none`. Runtime publication, real explicit recovery, live
  Service/query/baseline/callback acceptance remain separate and unperformed.
- Next actor: `User/Planner`; next action: align TASK-067's operational
  continuation, not another source repair.
