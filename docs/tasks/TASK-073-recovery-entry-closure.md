# TASK-073: Supported recovery entry and failure disposition

## Status

DONE (source/generated scope; live release/recovery deferred)

- Parent task: `TASK-067-fixture-v2-activation`
- Related source evidence: TASK-071 D3; distribution tooling: TASK-072.
- Active actor: `User/Planner`
- Active writer: none (Coder released after stable PASS).
- Dispatch status: `source_generated_verified_done`
- The authorized bounded shared-read fixture continuation passed its sole focused
  invocation. Stable source/generated Coder evidence now admits the independent
  read-only Verifier. FixtureProject remains closed by User; real installation,
  reopen and recovery remain later operational gates.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: command dispatch and process supervision span Editor, shipped
  Sidecar and Service, with observed normal-user failure and a prior test gap.
- Use exact model/reasoning from session-profile-routing-v1; no fallback.

## Objective

Make Complete Published Command work through the actual supported chain:
Editor button -> Supervisor -> production Sidecar service CLI -> Service terminal
owner. A failed attempt must retain the real cause and stop automatic ordinary
Service restart loops, while preserving already-published data and allowing an
explicit subsequent recovery attempt. Keep one implementation of command meaning.

## Observed problem

- Supervisor supplies a bare --recover-published-command flag. The Sidecar generic
  option parser accepts only name/value pairs; its service dispatcher allows only
  --project-root and omits recovery in RunHostAsync. The separate ProjectService
  CLI supports recovery but is not the shipped executable launched by Editor.
- D3 generated tests invoked ProductionProjectServiceHost directly and did not
  cover the supported Sidecar parser/dispatch. Compiles and distribution checks
  did not prove this user flow. Prior PASS remains scoped, R4 operational FAIL
  remains immutable.
- Supervisor automatically restarts for retained claim/baseline after exit1,
  roughly every6-7s. It logs exit code without retained child stderr, obscuring
  the first failure. An accepted UI request message is not completion evidence.

## Frozen responsibilities

1. Use one authoritative service command option definition/parser or a direct
   shared dispatch path for ordinary start and explicit recovery. Both supported
   executables must agree. Editor serializes this contract; Sidecar passes the
   flag through to the existing Service owner. Unknown/duplicate/malformed options
   remain rejected; no generic relaxation of other Sidecar command parsing.
2. Service retains publication/terminal ownership and action-time validation.
   No manual ack deletion, aliasing, legacy migration framework, implicit index,
   extra Worker, or alternate internal-host operational workaround.
3. Attributable published/pending state waits for explicit recovery. Mere claim
   or active-generation presence cannot keep launching ordinary Service into the
   same deterministic failure. One explicit recovery permits one launch attempt;
   failure latches a stopped/action-required disposition rather than falling back
   into automatic restart. A later explicit recovery request rearms one attempt.
   Ordinary Retry must not secretly enable old-ack retirement. Preserve normal
   healthy readiness, matching owner reuse and non-recovery work behavior.
4. Keep recovery intent distinct until consumed by its launched attempt; do not
   lose it merely because an ordinary owner is briefly present. Do not kill an
   unrelated/live owner to force admission. Explain deterministic behavior when
   an explicit request arrives during ordinary startup; no second concurrent owner.
5. Capture startup child exit code and bounded actual stderr, associated with
   the launch/action, in the existing diagnostic/UI path. Drain asynchronously,
   bound retained output (e.g.8KiB), and avoid waiting synchronously on Unity's
   main thread. Preserve initiating error through cleanup and subsequent status
   refresh. Empty stderr falls back to exit information. Do not log secrets or
   create a general process-monitoring/logging framework.
6. UI distinguishes request accepted from completion, waiting-for-recovery and
   failed recovery. Published/pending keeps the explicit recovery action; true
   completed state still requires ack/lifecycle/claim closure. Prefer existing
   state/status and a small launch-disposition helper over a new persistent schema.

## Scope

- Sidecar Program/service dispatch, existing ProjectService service argument
  definition and Runtime facade; shared production helper only where necessary.
- Editor Supervisor/readiness policy and directly necessary Project Control
  presentation. Add .meta for any new Editor source file.
- Existing binding-admission contract tests and focused wrapper/common helpers,
  minimal Harness/production project wiring. Tests depend on production, never
  production on test implementations or fake service behavior.
- Task append-only results/owned ignored evidence. Parent owns contract/roadmap.

## Constraints and non-goals

- Source/generated only. Do not read or modify real FixtureProject/Library,
  current claim/ack/DB, consumer config or active Runtime to construct tests.
  Preserve pre-existing dirty work, all historical reports and immutable dist.
- Generated filesystem consumers remain inside the existing owned validation
  root; use production paths within them. No Unity projects launched/created by
  Unity, Unity/MCP, real resources, operational recovery, deployment or Full Rebuild.
- A real production Sidecar child is allowed ONLY for generated acceptance; track
  exact owned child identity, bound execution and clean owned outputs after exit.
  No external process termination, shared cache deletion or system Temp artifacts.
- No Git add/commit/push, AIServer/Wiki queries, full regression, performance work,
  identity/query/index redesign or additional compatibility obligation.

## Acceptance Criteria

- [ ] Shared exact service options reach the Service through production Sidecar
  CLI; ordinary arguments remain ordinary and malformed/unknown options refuse.
- [ ] Real generated publication/current claim/known-prior ack recovers through
  the production Sidecar executable with the same arguments built by the Editor
  entry. Prove current ack, terminal lifecycle, retired claim, unchanged DB and
  generation, successful Worker launches1/max concurrency1. Direct Host calls
  alone cannot satisfy this test.
- [ ] Missing/contradictory evidence does not authorize publication/recovery or
  delete foreign/current state. Preserve D3's exact ownership/result assertions.
- [ ] Production supervision decision path proves published/pending suppresses
  ordinary auto-launch; failed explicit attempt remains stopped over repeated
  ticks, retains its cause, and a new explicit action admits one attempt. Include
  request-during-ordinary-startup and healthy owner reuse as immediate cases.
- [ ] A bounded failing child proves actual stderr/exit survives and is associated
  with that launch. Verify the helper used by Supervisor, not a parallel test model.
- [ ] Both real production and Harness compile graphs pass. Actual executable
  dispatch, counts, failure diagnostics, source/lock identities and cleanup are
  retained. No claim of Unity UI rendering or real Fixture recovery from this gate.

## Verification

- Extend the existing command:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-project-binding-admission -RunId <unique-task073-run> -HardTimeoutSeconds 600`.
- Keep existing20 primary and sole adjacent FullRebuildImportQueueV2 six cases;
  add only required entry/supervision/diagnostic fixtures and declare exact count.
- Existing wrapper builds isolated Harness and actual Production/Sidecar graphs.
  Wire its real production executable path into tests. If a self-contained
  publish is needed for actual shipped entry, allow one production publish per
  wrapper run under its owned validation root (not dist/consumer installation),
  reusing pinned locked dependencies. Do not run Test-LocalRelease's unrelated
  install matrix or add a separate broad pipeline.
- Preflight direct call signatures, source inclusion, generated evidence roots,
  selector count and child arguments before running. Keep actual exception
  code/message/state in failures before assertions abort; no guessed substitutions.
- Up to3 unique wrapper invocations for coherent implementation closure, each
  hard600s including evidence/cleanup. An in-scope failure stops that invocation
  and preserves its evidence; a demonstrated same-scope repair may use remaining
  budget. Stop after complete PASS. Repeated same-invariant failure after two
  repairs, unclear diagnosis, design contradiction, unsafe cleanup or exhausted
  budget returns to Planner without further automatic runs.
- Stable complete PASS and writer release automatically admit independent deep
  Verifier. Frozen requirements/user flow/release entry and immediate regression
  only; target300s/hard600s, no rerun by default. One consolidated report to User/
  Planner; Verifier does not edit or contact active Coder. No second parent audit.

## Gate Classification

- Functional hard gates: supported entry unavailable, false completion/ownership,
  duplicate launch, lost recovery intent, automatic failure loop, missing required
  diagnostics, state loss or failed declared tests.
- Evidence status: COMPLETE/WARNING/PARTIAL/DEFERRED, separate from functional
  PASS/FAIL/BLOCKED/INCONCLUSIVE. Real Unity/release installation acceptance deferred.

## Result

Pending Coder. Preserve all previous task results; report exact changed files,
source/lock binding, runs/counts/errors, cleanup, deferred gates and next handoff.

## Coder Result - 2026-10-08

- Functional verdict: `FAIL`; evidence status: `PARTIAL`. The coherent source
  candidate is stable and both required compile graphs build with zero warnings
  and zero errors, but the focused acceptance did not reach a complete PASS
  within its three authorized wrapper invocations. Independent Verifier is not
  admitted.
- The candidate adds one exact `service` option contract compiled by Editor,
  Project Service and shipped Sidecar. Sidecar dispatch now accepts the bare
  `--recover-published-command` only on the `service` route and forwards it to
  `ProjectServiceRuntime`; malformed, duplicate and unknown service arguments
  remain rejected by the shared parser. The standalone Service executable uses
  the same parser.
- Supervisor now uses the shared command serializer and production child helper.
  Published/pending suppresses ordinary launch and Retry; an explicit request is
  retained behind an existing owner, consumes one launch, latches a failed
  recovery with its initiating cause, and rearms only on a later explicit action.
  The child helper drains stderr asynchronously, retains at most 8 KiB, and
  associates actual stderr and exit code with the launch without blocking the
  Editor main thread.
- The focused wrapper builds the actual Production Sidecar executable under the
  owned validation root and supplies that exact path to Harness tests. Existing
  primary 20 cases remain, two required entry/supervision/diagnostic cases were
  added (`22` declared total), and the adjacent import-queue set remains `6`.
  The restart fixture now invokes the actual production Sidecar rather than only
  `ProductionProjectServiceHost` for explicit recovery.
- Attempt R1, RunId `task073-recovery-entry-closure-20261008-r1`, built both
  graphs cleanly and reached primary `20/22`; original error:
  `ProjectServiceContractException: External command acknowledgement does not
  match the active configuration.` The receipt source was
  `1bebb63d03bfdae72f2beb2c4dfed9b402ac73ec652158fde3446b51043b3e15`;
  elapsed `41,291 ms`; receipt SHA-256
  `f878e38f3cc4e4a39dba50cbc3c609c37c609cfd8d89dfd715d211f0d5bf9ebf`.
  Attribution found fixture polling validated the deliberately retained old ack
  before claim retirement, while the diagnostic case used a Windows-overlong
  working directory. Both were corrected without product-semantic changes.
- Attempt R2, RunId `task073-recovery-entry-closure-20261008-r2`, built both
  graphs cleanly and reached primary `21/22`; the new supervision/actual-stderr
  case passed. Original error:
  `InvalidOperationException: Explicit recovery changed publication, duplicated
  Worker launch, or stayed incomplete.` The receipt source was
  `0b154893f58a4f3db72660d21223f0d0ca63e3c4a47b3f2e38c44c4bbcaf27d1`;
  elapsed `43,143 ms`; receipt SHA-256
  `932f2c9c26a9541f6facae26f5acf9b6df15d6c3a7561cf1ce5801af45e9fb10`.
  Attribution found the fixture terminated the owned Sidecar after ack/claim
  closure but before the subsequent completed-status publication.
- Attempt R3, RunId `task073-recovery-entry-closure-20261008-r3`, built both
  graphs cleanly and again reached primary `21/22`; original error was the
  retained Windows sharing violation while reading generated
  `status/project-service.json` concurrently with the actual Sidecar writer.
  The receipt source was
  `d1857ae87be7db49058f8bbebf3f9aa3114b7275756c8486541129fefb7033c1`;
  elapsed `42,682 ms`; receipt SHA-256
  `2477639c971f0756b6b4767d6868251b2c24bc21b69cbd1a6d810f709f99c850`.
  Current source digest remains exactly that R3 digest. The remaining fixture
  must use the existing bounded shared-read/status path instead of direct
  `File.ReadAllBytes`, then receive a newly authorized focused invocation.
- Every receipt reports cleanup `removed` / error `none`; all three run roots are
  absent and no TASK-073 owned Sidecar child remains. No external/Fixture process
  was terminated. FixtureProject, real Runtime state, dist releases, Unity/MCP,
  deployment, Full Rebuild, broad tests, performance, Git staging/commit/push and
  live recovery were `NOT RUN` or untouched.
- Stable candidate handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task073-recovery-entry-closure-20261008/coder-handoff.md`.
  Writer released. Because the three-run budget is exhausted with one required
  fixture failing, return to Planner/User for a new bounded correction/recheck
  authorization; do not start Verifier from this result.

Completed: TASK-073 source candidate and bounded evidence recorded; acceptance
blocked by the final generated status-read race after all three runs.
Next actor: Planner
Next action: present the preserved R3 failure and request one bounded fixture
shared-read correction plus focused recheck; Verifier remains pending.

## Planner bounded shared-read fixture continuation - 2026-10-08

- R1/R2/R3 remain immutable and their three-run allowance is exhausted. Bounded
  source/evidence attribution confirms final failure is direct File.ReadAllBytes
  in the new concurrent generated status consumer; the existing production
  canonical reader uses FileShare.ReadWrite|Delete. No changed product invariant
  or new product failure is established by this sharing exception.
- Under User's standing delegation for routine in-scope fixture repairs, Planner
  authorizes one new continuation: use the existing bounded canonical/shared
  status reader in this fixture and directly adjoining concurrent status reads.
  Preserve identity/terminal/DB/launch assertions and failure diagnostics. Do not
  repair unrelated readers or change product semantics, suppress parse/identity
  errors, add unbounded retries, or relax the completed-status condition.
- One new unique invocation of the same focused wrapper, hard600s, both actual
  graphs and22+6 chain; no second invocation in this continuation. Stop on any
  failure. Stable complete PASS with released writer admits independent Verifier.
  All Fixture/dist/live/Git exclusions remain unchanged.

## Coder bounded shared-read continuation Result - 2026-10-08

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the authorized
  source/generated gate. The sole continuation invocation passed, the stable
  writer is released, and independent read-only Verifier is admitted. This does
  not replace or rewrite the immutable R1/R2/R3 failures above.
- Only
  `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProjectBindingAdmissionContractTests.cs`
  changed in this continuation. Five status reads in the actual production
  Sidecar recovery fixture now use `ReadEditorStatusShared`. That helper calls
  production `ExternalControlStore.ReadStatusV3(configuration)`, which reaches
  bounded canonical `ExternalControlProtocol.ReadCanonical<T>` with
  `FileShare.ReadWrite | FileShare.Delete`, then feeds the validated serialized
  status through the existing Editor canonical parser. Current fixture SHA-256:
  `2944103e7185226e53c29694fd7f42a21691d5d73c6a4fb33284c5c80d2273fa`.
- Identity, completion, database, launch-count, error and terminal assertions
  remain unchanged. The continuation added no retry, error swallowing, product
  semantic change or relaxation of completed-status acceptance.
- The one authorized run was
  `task073-recovery-entry-closure-20261008-shared-read-r1`. Harness build passed
  with zero warnings and zero errors; the actual Production/Sidecar build passed
  with zero warnings and zero errors; primary fixtures passed `22/22`; adjacent
  Full Rebuild import-queue fixtures passed `6/6`; elapsed time was `43,382 ms`.
- Stable source snapshot SHA-256:
  `9847eecb5ac174557c2cf7365ac39d94e2a8e0cc44e351594128d4f765704cc9`.
  Receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task073-recovery-entry-closure-20261008-shared-read-r1/result.json`;
  receipt SHA-256:
  `87ab9a23a26b6ad2e4e7f50e4cc312da0b2c5c2d28230e064095fd329c5a41e4`.
- Receipt cleanup is `removed`, cleanup error is `none`, the owned run root is
  absent, and no TASK-073 owned Sidecar child remains. No external or Fixture
  process was terminated.
- Stable PASS handoff and complete changed-file hash manifest:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task073-recovery-entry-closure-20261008-shared-read/coder-handoff.md`.
- FixtureProject, real Runtime state, dist releases, Unity/MCP, deployment, Full
  Rebuild, broad tests, performance, Git staging/commit/push and live recovery
  remain `NOT RUN` or untouched. Source/generated PASS is not Unity, live,
  operational-installation or release acceptance.

Completed: TASK-073 stable source/generated Coder PASS recorded; writer released
and independent read-only Verifier admitted.
Next actor: `resdb.verifier.deep`
Next action: verify the frozen TASK-073 requirements, supported recovery flow,
release-entry safety and immediate regression against the stable snapshot only.

## Next

- Actor: `User/Planner`
- Action: align a new immutable local release/install and supported live recovery.
- Gate: separate named operational authorization; no further source review required.
- Operational release/install/recovery requires a later named User authorization.

## Independent Verifier and Planner Closure - 2026-10-08

- Functional verdict PASS; evidence COMPLETE for TASK-073 source/generated gate.
  Findings none. Independent recomputation matches source digest
  `9847eecb5ac174557c2cf7365ac39d94e2a8e0cc44e351594128d4f765704cc9`,
  all12 handoff file hashes and receipt SHA-256
  `87ab9a23a26b6ad2e4e7f50e4cc312da0b2c5c2d28230e064095fd329c5a41e4`.
  Receipt22/22+6/6,43,382ms, cleanup removed/none and absent run root agree.
- Editor, production Sidecar and independent Service use the same strict command
  contract; service-only recovery flag reaches the existing Service owner.
  Verified at UnityResDBServiceCommandOptions.cs:39, Sidecar Program.cs:109 and
  Service Program.cs:41.
- Published/pending blocks ordinary startup; explicit intent waits behind a live
  owner, failure retains stopped disposition/cause, later explicit request rearms
  one attempt. Verified production launch policy and Supervisor wiring at
  UnityResDBServiceLaunch.cs:28 and UnityResDBProjectServiceSupervisor.cs:276.
- Supervisor actually uses asynchronous8KiB stderr helper and associates PID,
  exit and error with its launch; verified at UnityResDBServiceLaunch.cs:198
  and UnityResDBProjectServiceSupervisor.cs:639.
- Generated acceptance starts the actual production Sidecar executable and proves
  current ack, terminal lifecycle, retired claim, unchanged DB/generation and
  Worker launch/concurrency1/1. Shared-read correction preserves exact assertions;
  see ProjectBindingAdmissionContractTests.cs:311. UI keeps recovery operation and
  distinguishes accepted request from completion at UnityResDBProjectWindow.cs:645.
- Verifier made no edits, reruns, live Fixture/Library/Unity/MCP access, deployment,
  real recovery or Full Rebuild. Prior failures remain immutable; scoped source
  PASS does not alter the R4 installed-entry failure or prove live UI acceptance.
- Planner accepts the complete scoped PASS and closes TASK-073. Both roles stopped,
  writer none; no remaining finding or further review in this source gate.
- Next gate requires a NEW release containing TASK-073; existing R4/TASK-072 dist
  payloads remain immutable. Real install, human reopen and one supported recovery
  await operational authorization. No additional Full Rebuild is needed or granted.
