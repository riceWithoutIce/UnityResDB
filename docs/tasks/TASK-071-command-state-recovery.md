# TASK-071: Command state retirement and published-result recovery

## Status

DONE (source/generated scope; operational recovery deferred)

- Parent task: `TASK-067-fixture-v2-activation`
- Source predecessor: `TASK-070-binding-state-retirement` (historical acceptance preserved)
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `source_generated_pass_done_operational_pending`
- User approved the aligned design and continuation on 2026-10-08. This grant
  covers the source/generated Coder stage and subsequent independent Verifier.
  Installed Runtime deployment and actual claim recovery remain later gates.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: persistent command ownership, binding transition and recovery
  of an already published generation cross Editor and Service boundaries.
- Resolve exact model/reasoning from `session-profile-routing-v1.md`; no fallback.

## Objective

Close the fixed-command-slot lifecycle gap exposed after the supported binding
transition: an attributable prior-binding terminal ack remains in the active
index slot, and current-command completion fails when reading that ack against
current configuration. Recover a current claim whose Worker already published
without launching another Worker or rebuilding its generation. Present this
publication/command-completion distinction accurately to the user.

Authority: the dated command-state revision in
`docs/contracts/project-binding-and-admission-v2.md`. TASK-067 contains bounded
operational attribution; source work uses generated reproductions only.

## Scope

- Existing Editor binding transition/control paths/store and Project Control
  presentation; existing Project Service external control store/adapter/protocol,
  command recovery and directly required host/result integration.
- Existing ProjectBindingAdmissionContractTests and directly necessary production
  test helpers. Extend its focused selector with the frozen scenarios; minimal
  Harness-only build/selector wiring is allowed.
- This task's append-only results and bounded ignored evidence. Planner owns
  contract/roadmap/parent status. Preserve all predecessor work and reports.

## Frozen responsibilities

The dated design consolidation below supersedes historical ack-byte archival
and the earlier UI publication inference. Earlier executed Results remain immutable.

1. Binding transition owns retirement of attributable prior-binding completed
   acknowledgements in fixed command slots. Classify request/claim/ack ownership
   across the existing slots, preserving target-owned valid state and rejecting
   unknown ownership. Normal transition still refuses in-flight request/claim
   work. Reuse existing locks, canonical codecs and binding history.
2. Preserve original historical ack bytes outside active slots through a narrow
   owned history mechanism. A historical record cannot authorize or block a new
   command as if it were its current ack. No identity alias or legacy relabeling.
3. The current incident is a distinct supported terminal-recovery case: target
   binding is already committed, an attributable prior terminal ack remains,
   and a target claim has matching durable published result/receipt/generation.
   Its claim must not be blanket-cleared or rejected solely because it exists.
   The Service terminal owner validates that existing publication, retires the
   attributable obsolete live ack through the shared retirement policy, writes
   the current terminal ack and retires the claim. Preserve publication and
   prevent any second Worker launch. Use an existing supported explicit recovery
   entry; expose its exact caller and operation in the Result. Do not introduce
   a background repair daemon or silently route ordinary queries to repair.
4. Keep current identity and publication checks. Missing or contradictory
   recovery evidence returns the initiating reason and preserves diagnostic
   state. Repeated explicit completion after an interrupted archive/ack/claim
   boundary must finish safely without target-work loss or duplicate launch.
5. Normal current-binding command completion remains valid and idempotent.
   Matching Initialize, configuration/capture-only changes, ordinary reopen,
   query and Runtime updates do not reset unrelated control or queue state.
6. UI distinguishes a proven published generation with failed command completion
   from an index-build failure. Show actionable terminal error and the supported
   recovery action; do not display overall success or recommend another rebuild
   while this command is uncompleted. Reuse existing state/evidence if possible;
   avoid a new schema merely to bypass identity validation.

## Constraints and non-goals

- Source/generated work only. FixtureProject is open by User choice; this is
  not authority for live commands, refresh, Unity/MCP, asset edits or deployment.
- Preserve all FixtureProject/local config, Runtime, generations, claims, acks,
  queue, history and diagnostic state. Do not read private resources or modify
  the real incident to construct validation evidence.
- No process termination, Unity launch/BatchMode/EditMode, live reset/recovery,
  Full Rebuild, broad regression, performance run, commit/push or AIServer query.
- Generated validation uses existing owned isolated output on the configured
  validation volume and cleanup protocol, never system Temp or real Assets.
- Tests depend on production. Harness-only classes and selector references must
  remain excluded from normal production compilation and execution.
- No general legacy migration framework or unrelated identity/query redesign.

## Acceptance Criteria

- [ ] Production transition entry retires known-prior terminal ack slots,
  preserves historical bytes and target state, then a target command completes.
- [ ] Generated reproduction of the actual already-published/current-claim/old-ack
  state recovers through the production terminal owner: same generation/database,
  correct current ack, claim retired, zero additional Worker launches, idle result.
- [ ] Deterministic interruption after an actual state mutation during retirement
  and terminal completion is recoverable; original error remains observable.
- [ ] Unknown/foreign ack, contradictory publication evidence and genuinely live
  conflicting work refuse without destructive cleanup or weakened identity checks.
- [ ] Healthy current ack/idempotent completion and target queue/application state
  remain correct. Existing primary expectations and the six adjacent fixtures hold.
- [ ] UI can identify published-but-uncompleted state from attributable evidence
  and does not misreport command success or require a rebuild to repair its ack.
- [ ] Isolated Harness and actual production graph build, focused cases, source
  binding, sealed locks and owned cleanup all pass before independent review.

## Gate Classification

- Functional hard gates: wrong ownership, false completion, duplicate Worker,
  generation drift, target-state loss, unsafe cleanup and focused behavior failure.
- External prerequisites: exact declared profile and owned validation capability.
- Evidence warnings: bounded timeout/omitted live acceptance are reported separately.
- Functional verdict: PASS | FAIL | BLOCKED | INCONCLUSIVE.
- Evidence status: COMPLETE | WARNING | PARTIAL | DEFERRED.

## Verification

- Run from `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts`:
  `./Run-Contract-Tests.ps1 -Selector focused-project-binding-admission -RunId <unique-owned-task071-run> -HardTimeoutSeconds 600`.
- Extend primary cases for this task. Retain existing primary cases and existing
  sole adjacent `FullRebuildImportQueueV2ContractTests` six-fixture suite. Declare
  exact counts and names; generated cases must invoke production implementations.
- Reuse wrapper locked restore, isolated Harness and real-reference production
  graph builds, source snapshot and cleanup receipts. No preliminary extra build.
- One coherent implementation attempt; coding/preparation is not a ten-minute
  implementation deadline. At most two wrapper runs: second only for routine
  in-scope compile/fixture-wiring correction with first failure preserved.
  Behavioral/ownership/cleanup failure, timeout or design contradiction returns
  to Planner; no automatic additional repair attempt.
- Each validation window includes preparation/evidence/report within 600 seconds,
  reserve final 60 seconds. Disclose limitations honestly.
- Stable complete PASS plus released writer admits independent read-only deep
  Verifier automatically. Review target 300s/hard600s; no rerun by default and
  one consolidated finding report covering frozen scope and immediate regression.

## Operational continuation (not yet authorized)

After source review, align normal Fixture close, one supported Runtime publication,
human reopen and supported recovery of the retained published command. Prove
generation/database unchanged, new current ack, retired claim, Service idle and
query/baseline coherence before returning to TASK-067 retained-resource C1r/D1.
No additional Full Rebuild is included in this proposed recovery stage.

## Result

Coder result: functional `FAIL`; evidence `PARTIAL`. The source candidate adds
shared fixed-slot ownership classification, Editor transition retirement of
known-prior terminal acks with exact-byte history, explicit Service terminal
recovery after durable publication validation, and Project Control presentation
for published-but-uncompleted commands. Primary fixture count was prepared as
`16 -> 18`; the existing adjacent suite remains `6`.

Both authorized wrapper runs stopped in Harness compilation and cleaned their
owned roots as `removed`; no fixture or Production graph ran. R1 stopped after
20,738 ms with two `CS0246 UnityResDBCommandSlotIdentity` errors in
`ExternalControlAdapter.cs`; the allowed namespace-wiring correction followed.
R2 stopped after 22,392 ms with `CS0815` at
`ProjectBindingAdmissionContractTests.cs:103`, where the new fixture assigns the
existing `void TransitionFixture.Commit()` call to `var`. The two-run cap is
consumed, so no third run or automatic repair followed.

R1/R2 immutable receipts are under ignored evidence
`task071-command-recovery-20261008-r1/` and `-r2/`. The current 14-file source
manifest SHA-256 is
`479e6adf69cf99d6d0849718ec3061dca544e0abf66cfd79333b79a32eedd277`;
the <64 KiB handoff is in ignored evidence
`task071-command-state-recovery-20261008/coder-handoff.md`.

Unity/MCP/live recovery/Runtime deployment/Full Rebuild/broad regression/
commit/push were `NOT RUN`. The current snapshot is not compile-clean, does not
admit Verifier and proves no recovery behavior. Writer is released; all prior
dirty/protected and live FixtureProject state remains preserved.

## Next

- Actor: `User/Planner`.
- Action: decide whether to authorize one narrow fixture-wiring correction and
  a fresh bounded validation attempt; preserve both failed receipts.
- Gate: no Verifier or live operation until a stable compile-clean focused PASS.

## Planner Bounded Fixture Wiring Continuation - 2026-10-08

- R1/R2 and their consumed two-run allowance remain immutable. User's standing
  authorization allows Planner to approve routine same-scope fixes without a
  new human exchange. The reported CS0815 is fixture wiring, with no behavioral
  failure observed and no design/acceptance expansion required.
- Authorize original Coder to correct only the new void Commit assignment and
  obtain the committed target through the existing production reader/helper;
  preserve assertions and product implementation. Inspect directly adjacent
  new fixture call signatures statically to avoid another avoidable wiring error.
- One fresh bounded wrapper invocation using the existing exact focused command,
  source identity, 600-second window and cleanup protocol is authorized. No
  further run, production redesign or automatic behavioral repair. Stable complete
  PASS admits the previously authorized independent read-only Verifier.
- Next actor: resdb.coder.deep; writer claimed only on resume. Source/generated
  scope and live-operation exclusions remain unchanged.

## Bounded Fixture Wiring Continuation Result - 2026-10-08

- Coder corrected only the authorized fixture wiring: it calls the existing
  `void TransitionFixture.Commit()`, then reads the committed target with the
  production `Binding.ServiceStore.ReadFormalConfiguration()` helper and retains
  target-identity plus original retirement/UI assertions. Adjacent new fixture
  call signatures were statically matched to their existing declarations.
- The sole fresh wrapper run `task071-command-recovery-20261008-c1` stopped at
  the first failure after 48,726 ms. Harness graph built with 0 warnings / 0
  errors. Production Sidecar graph failed with one `CS0122` at
  `UnityResDBExternalControlProtocol.cs:970`: the shared
  `UnityResDBCommandSlotIdentity` return type is inaccessible in that production
  compilation graph. Primary `18` and adjacent `6` fixtures did not run.
- Cleanup was `removed` with no cleanup error. Receipt source SHA-256 is
  `cfc4c02586b84ed044bd4494471880dd33128b940f3c46643fcf0a9da5d0620f`.
  The current 14-file manifest SHA-256 is
  `d942d2b6c4df645be407342740c2aeb416bd251da36a5df3a674109d861334fd`.
  New immutable handoff is under ignored evidence
  `task071-command-state-recovery-20261008-c1/coder-handoff.md`; R1/R2 and their
  handoff remain unchanged.
- Continuation verdict: functional `FAIL`; evidence `PARTIAL`. The single fresh
  run allowance is consumed. Per the addendum, no visibility repair, production
  redesign or extra wrapper run followed. Verifier is not admitted.
- Unity/MCP/live recovery/Runtime deployment/Full Rebuild/broad regression/
  commit/push remain `NOT RUN`. Writer is released; protected FixtureProject and
  prior dirty state were preserved.
- Next actor: `User/Planner`. Decide whether to authorize a separate narrow
  production-graph visibility correction and bounded validation. Gate remains
  stable compile-clean focused PASS before independent Verifier.

## Planner Production Visibility Continuation - 2026-10-08

- Under the same standing User authority for routine in-scope repairs, authorize
  original Coder to resolve the observed CS0122 shared command identity visibility
  in the actual production compilation graph. Inspect its directly affected
  declarations/project references together; choose the smallest consistent access
  boundary. Do not enable Harness in production, weaken identity validation or
  change the frozen behavior to make compilation pass.
- C1 remains immutable. One new invocation of the same bounded focused wrapper
  is authorized, including real Harness and production graphs and existing 18+6
  fixture chain. Stop on failure; no further invocation in this continuation.
  Stable complete PASS admits the original independent read-only Verifier stage.
- This is compilation closure, not a behavioral repair or design expansion.
  No live operation, deployment, source publication or extra suite is authorized.

## Planner Generated Binding Admission Correction - 2026-10-08

- C2 achieved clean Harness and production builds and 17/18 primary cases;
  terminal recovery fixture failed at initial formal configuration validation,
  before recovery. Bounded read-only attribution confirms reused ActivationHarness
  writes the v2 schema with omitted v2 binding fields. This is a stale generated
  fixture admission path; the product must continue rejecting that input.
- Under standing routine same-scope repair authority, authorize original Coder
  to establish the new recovery fixture's target via the existing production
  binding/settings entry or a directly reused valid production-backed fixture.
  A narrow optional harness setup hook is allowed if required, preserving existing
  consumers. Do not fabricate placeholder identity hashes or relax validation.
- Statically check the complete fixture setup against current production admission
  requirements before one new wrapper run. No product behavior repair is included.
  The wrapper and 18+6 scope remain unchanged; preserve all prior receipts.
  Any failure after valid admission reaches the recovery behavior returns for a
  consolidated design decision, rather than further automatic narrow repair.

## Planner Persisted Coder C2 and C3 Results - 2026-10-08

- Coder returned C2 FAIL/PARTIAL after the Sidecar production compile-list
  correction, keeping the shared identity type internal. Both graphs compiled
  with zero warnings/errors; primary 17/18, adjacent not run. The new recovery
  fixture failed before recovery at invalid v2 generated binding admission.
  C2 wrapper elapsed 39,912 ms, cleanup removed. Immutable handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-c2/coder-handoff.md`.
- Authorized C3 corrected generated setup through production settings/formal
  configuration/binding transition, added an optional ActivationHarness setup
  callback preserving its 26 existing default callers, and used the current
  binding-instance computation for prior history. No production behavior or
  validation was relaxed in this correction.
- C3 PASS/COMPLETE: isolated Harness and real production graphs zero warnings/
  errors, primary 18/18, adjacent 6/6, receipt success, cleanup removed without
  error. Source snapshot SHA-256:
  `4dda9b11a3690ef356f35dc3cbd59d9da9f33845c2a97bbcc942008692dcf623`.
  Sixteen-file manifest SHA-256:
  `7c6d28883096a1d2d562bde75713efdd1b8ed31f8a32fa04e89263d17b4c1143`.
  Stable handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-c3/coder-handoff.md`.
- R1/R2/C1/C2 remain immutable. Coder released writer; Planner dispatched the
  already authorized independent Verifier against C3. No live operation ran.

## Independent Verifier C3 Result - 2026-10-08

- Returned verdict: PASS for frozen source/generated gate; evidence COMPLETE;
  zero BLOCKER and one non-blocking FOLLOW-UP. All 16 handoff file digests match
  the worktree; receipt identity, success 18+6 and cleanup agree. Review took
  approximately eight minutes, over the 300-second target and within hard600s.
- Verified: all-slot transition ownership classification, target retention and
  original-byte prior ack history; exact shared identity matching; production
  explicit entry from Project Control through supervisor to terminal-only Service
  recovery; durable claim/result/receipt/generation validation; current ack then
  claim retirement; recovery idempotence and no additional Worker launch.
- Generated coverage follows real publication, ordinary ack mismatch, contradictory
  evidence refusal, post-history mutation interruption and explicit completion,
  preserving generation/database and one Worker launch.
- FOLLOW-UP: `UnityResDBPublishedCommandRecovery.IsRequired` currently checks
  claim presence, any active generation, failed Service and ack-error prefix.
  It does not prove the active generation is attributable to this claim.
  An older baseline plus a new claim interrupted before result publication can
  therefore produce a false published-state label and offer recovery that returns
  to the ack error. The host refuses unsupported recovery and does not launch a
  second Worker; current actual published incident remains covered.
  Locations: `UnityResDBCommandSlotOwnershipPolicy.cs:81`,
  `UnityResDBProjectWindow.cs:637`, `ProductionProjectService.cs:247`.
- No test/build, Unity/MCP, live state/resource access, file/evidence changes or
  Git mutation by Verifier. No contact with Coder. Scope is source/generated;
  installed Runtime, real recovery, Unity UI and callback acceptance are deferred.
- Planner accepts receipt of this independent report, not an implicit User risk
  disposition. Task remains DOING pending User decision on the UI attribution
  FOLLOW-UP. Recommended next step is a finding-only correction before deployment,
  using attributable current-command evidence without repeating publication.
- Next actor: User/Planner; writer=none. Decide repair versus explicit deferral;
  independent recheck, if repaired, covers only this finding and immediate regression.

## Authorized design consolidation D1 - 2026-10-08

User approved Service-owned completion semantics and development-stage discard
of attributable old generated state, then requested continuation after TASK-072.
This is one coherent TASK-071 revision, including Coder and independent Verifier.
The C3 snapshot/results above retain their original acceptance and limitations.

### Superseding requirements

- Service is the authoritative current-command state owner. Distinguish current
  command identity, publication evidence and command completion. An older active
  baseline cannot establish publication of a newer command. Missing or
  contradictory evidence is unknown/unproven, never a fabricated published or
  unpublished conclusion. Reuse existing durable validation in the Service;
  Editor must not duplicate generation/DB scans to decide recovery eligibility.
- Full Rebuild success means both attributable publication and required command
  closure (current ack, terminal lifecycle and retired claim). Do not publish
  success/idle-complete before required closure finishes. Preserve the initiating
  failure and current-command attribution if closure fails. A proven published
  but incomplete command displays "索引已生效，任务待恢复" with supported explicit
  recovery. UI consumes Service conclusions; the recovery action revalidates
  durable evidence and ownership at execution time.
- Use the smallest explicit versioned status projection needed for the Service
  and Editor consumer to agree. Freeze and disclose producer/codec/consumer
  mapping in the Result. Old development status without that projection cannot
  authorize recovery by heuristic. Do not remove unrelated historical readers
  or build a generic lifecycle/migration framework.
- Replace mandatory old-ack byte archival with explicit removal of confirmed
  known-prior terminal ack plus a concise attributable diagnostic. No history
  copy is a prerequisite. Scope remains the existing binding-transition and
  explicit recovery operations; no blanket generated-state sweep. Unknown ack,
  live conflicting work and current-owned state retain their existing safeguards.
  Existing historical records, task reports and published generations remain.
- Interruption of discard/ack/lifecycle/claim completion must remain recoverable
  without another Worker or generation/database change. Destructive discard does
  not promise byte recovery or multi-file rollback. Current-version interrupted
  work recovery remains required despite dropping old-version compatibility.

### Frozen acceptance delta

1. Old baseline A plus new command B interrupted before publication does not
   display B as published or offer unsupported published-command completion.
2. Real production-backed publication followed by completion failure retains
   truthful attributable pending-recovery state and original error; supported
   completion preserves generation/DB and launches no additional Worker.
3. Inject failure at required terminal lifecycle/claim-retirement boundary:
   no premature overall completed projection, and subsequent explicit recovery
   closes the command idempotently. Publication evidence missing/contradictory
   cannot be turned into completion permission.
4. Known-prior terminal ack is discarded with a concise diagnostic, without
   mandatory archival. Cover an interruption after actual retirement mutation;
   preserve unknown/target state, current queue and original initiating reason.
5. Service status canonical roundtrip and the actual Editor decision path agree
   on current-command identity/publication/completion; unchanged normal completion
   and existing six adjacent import-queue cases retain their assertions.

### Execution and evidence

- Original Coder handle is not available in the current agent registry. Its C3
  handoff is stable and writer released; no Coder is running. A fresh deep Coder
  may continue from that source snapshot, preserving all prior dirty changes.
- One coherent D1 attempt; use the existing focused-project-binding-admission
  wrapper and 600-second per-run limit. At most two runs; second only for routine
  compile/fixture wiring correction, preserving the first receipt. Behavioral,
  ownership, cleanup or design failure returns to Planner without auto-retry.
- Source/generated work only; inspect direct declarations before test execution.
  Declare updated primary counts and preserve the six adjacent checks. Both
  isolated Harness and actual production graphs remain required.
- Stable PASS and released writer admit the original independent read-only deep
  Verifier for this revised state/retirement boundary and immediate regressions.
  Do not restart a general audit. Parent persists the report, no Verifier edits.
- TASK-072's already generated dist release remains immutable. Revised sources
  require a later new release. No build/publish/install outside focused validation,
  Unity/MCP/Fixture refresh/live recovery/Full Rebuild/process action or Git mutation.
- next_handoff: owner=resdb.coder.deep; action=implement D1 and bounded validation;
  gate=stable complete source/generated PASS; dispatch_status=ready.

## D1 Coder Start - 2026-10-08

- Writer claimed: `resdb.coder.deep`; no other writer was running at dispatch.
- Starting branch/HEAD: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Starting stable C3 source snapshot SHA-256:
  `4dda9b11a3690ef356f35dc3cbd59d9da9f33845c2a97bbcc942008692dcf623`;
  sixteen-file manifest SHA-256:
  `7c6d28883096a1d2d562bde75713efdd1b8ed31f8a32fa04e89263d17b4c1143`.
- Direct D1 declarations matched their C3 handoff hashes before editing. Prior
  dirty/protected state and all earlier evidence/dist outputs remain preserved.

## D1 Coder Result - 2026-10-08

- Functional verdict: `FAIL`; evidence status: `PARTIAL`. The D1 source
  candidate is not compile-clean and does not admit Verifier.
- Candidate mapping is explicit but unverified: producer is
  `ExternalProjectServiceAdapter.CompleteActiveIndex/PublishStatus` with
  `ExternalServiceStatusV3`; Service codec is the v3 record in
  `ExternalControlProtocol.cs`; Editor codec is
  `UnityResDBExternalServiceStatus` v3 canonical parse/serialize; consumer is
  `UnityResDBProjectWindow.HasPublishedCommandCompletionFailure`, whose action
  remains `ProjectWindow -> ProjectServiceSupervisor --recover-published-command
  -> ProductionProjectService -> ExternalProjectServiceAdapter`.
- The candidate moves successful command projection after durable ack, terminal
  lifecycle and claim retirement; retains attributable `published/pending`
  state plus the initiating error on closure failure; removes the Editor's
  any-active-generation heuristic; and replaces known-prior ack byte archival
  with a bounded `resdb-command-ack-retirement-v1` attribution diagnostic plus
  deletion. Existing historical records are not removed.
- Prepared production-backed primary fixtures are `19` (previous `18`): added
  `service_status_rejects_old_baseline_for_unpublished_current_command`; revised
  `command_slot_transition_retires_prior_acks_and_refuses_foreign` and
  `published_claim_terminal_recovery_retires_prior_ack_without_worker_launch`
  cover diagnostic discard, actual post-discard interruption, terminal
  lifecycle/claim-retirement interruption, status roundtrip and idempotent
  explicit completion. The adjacent suite remains `6`.
- R1 receipt
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d1-r1/result.json`:
  failure after 33,012 ms; Harness graph 0 warnings/errors; Production graph
  stopped on `CS0246` at `UnityResDBCommandSlotOwnershipPolicy.cs:204` because
  the shared diagnostic helper exposed `UnityResDBExternalCommandSlot`. Cleanup
  was `removed`; source snapshot SHA-256
  `518561e41c6e46f7b279e41ad6b031bf7b2877b6aea9dd30b4bfd76e9962b9e0`.
- The allowed routine compile-boundary correction removed that enum signature.
  R2 receipt
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d1-r2/result.json`:
  failure after 30,744 ms; Harness graph 0 warnings/errors; Production graph
  stopped on `CS0103` at `UnityResDBCommandSlotOwnershipPolicy.cs:91` because
  the shared recovery helper still references the Editor-only
  `UnityResDBExternalControlProtocol.StatusSchemaV3`. Cleanup was `removed`;
  source snapshot SHA-256
  `48a8ea71f868288db60fb504167ae415d7a58c995cb064acc84db318705aec25`.
- Both authorized runs were consumed by compile/wiring failures. No primary or
  adjacent fixture ran; no behavioral/ownership/cleanup failure was observed.
  Per the frozen cap, no further repair or wrapper invocation followed.
- Current seven-file source manifest SHA-256:
  `5d9b44a3c6545b2d62fa14a718bcc55c49a51563e4ddca2d88330ab613dbd60f`.
  File SHA-256 values:
  - `60174daf8bfd035a60199d9edf84e3784f8aad5d73770e08bc868e7bce7d8230`
    `Packages/com.rice.unity-resdb/Editor/Core/UnityResDBCommandSlotOwnershipPolicy.cs`
  - `2259d2c1a5ad8bb6987c7f56f10824bc35126377f4c849d33546cca611070aa4`
    `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectBindingTransition.cs`
  - `08f4b1eec2268aff4d6f8575fafd33ade57ca3a23a29b10cbbe684b85b1e279e`
    `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlProtocol.cs`
  - `e6dad9b36a3705133dca010cf658472c113d4d223d33169b56ca7fb1a6701013`
    `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectWindow.cs`
  - `1987663306b6a9657a47e79e0c2cbb61546a8d2fce5d8131203f28bc5a5dc7fd`
    `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`
  - `7e8f9cc06817af6f4768efc0cf867adb9860a400812dd7019cb9dc20276f5250`
    `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `e33a66b0d2354f64eb8fd9e51d255ba4099f604188483b60b366cef915282268`
    `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProjectBindingAdmissionContractTests.cs`
- Unity/MCP/live FixtureProject access or recovery/Runtime deployment/release
  rebuild/Full Rebuild/broad regression/commit/push were `NOT RUN`. TASK-072
  dist and all protected dirty/local state remain untouched.
- Completed: D1 candidate and bounded evidence were recorded; writer released
  after the two-run compile failure.
- Next actor: User/Planner.
- Next action: decide whether to authorize a narrow shared status-schema
  dependency correction and a fresh bounded validation attempt; do not dispatch
  Verifier against this snapshot.

## Planner D1 shared compile-boundary continuation - 2026-10-08

- R1/R2 remain immutable and exhausted. Bounded attribution confirms the current
  failure is a shared-source dependency on an Editor-only status schema symbol,
  not a failed behavioral requirement. Under User's standing delegation for
  routine same-scope compile repairs, Planner authorizes a separate continuation.
- Correct only the shared status-schema dependency and directly necessary constant
  references. Inspect all symbols in this shared file against both real compile
  graphs before the next run, rather than adding individual Editor dependencies.
  Keep production independent of Harness/Editor-only types; no expanded compilation
  guard, production Harness switch, status semantic change or weakened assertion.
- One fresh invocation of the existing focused wrapper with a unique run ID and
  600-second limit is authorized. Both build graphs and prepared 19+6 fixture
  chain remain required. Any failure stops this continuation; no automatic second
  run. Stable complete PASS admits the already-authorized scoped Verifier.
- Coder remains sole writer only while executing; all source/generated and live
  exclusions remain unchanged. No alteration of R1/R2 receipts or prior dist.

## D1 shared compile-boundary continuation Coder Result - 2026-10-08

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the authorized
  source/generated focused gate. The existing D1 behavior and assertions are
  unchanged; only the shared status-schema dependency was corrected.
- `UnityResDBPublishedCommandRecovery.ExpectedStatusSchema` now owns the exact
  `resdb-project-service-status-v3` value. Both Editor and Project Service
  `StatusSchemaV3` constants reference it, so the shared Core file no longer
  depends on the Harness/Editor-only protocol type in the Production graph.
- Static graph inspection confirmed the shared file now depends only on BCL,
  file-local types, `UnityResDBProtocol` and `UnityResDBJson`; both actual
  Production and Sidecar compile lists provide those shared Core declarations.
- The single authorized invocation used selector
  `focused-project-binding-admission`, RunId
  `task071-command-state-recovery-20261008-d1-continuation-r1` and the 600-second
  hard limit. No second invocation was performed.
- Immutable receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d1-continuation-r1/result.json`.
  It reports `success` after 48,944 ms, source snapshot SHA-256
  `83556ba91b8797a7f2c9ac3dc2dd366fd11b083f338757249a564be57cfe08c1`,
  original error `none`, cleanup `removed` and cleanup error `none`. The owned
  run root is absent. Receipt size is 687 bytes and receipt SHA-256 is
  `3409de676b5522bc3b83d320549aaad27d8f1fc94ae7f6802f5b31c15058e994`.
- Harness graph: PASS, 0 warnings / 0 errors. Actual Production/Sidecar graph:
  PASS, 0 warnings / 0 errors. Project binding admission primary fixtures:
  `19/19`; Full Rebuild import-queue adjacent fixtures: `6/6`.
- Current seven-file source manifest SHA-256:
  `ffdf3eef26465789824d171a3530c7a9f7802e5a502963d52d0c4d6ec280fd9f`.
  The exact file digests are preserved in the stable handoff and
  `source-snapshot.sha256` under the receipt directory.
- Stable handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d1-continuation-r1/coder-handoff.md`.
- Unity/MCP/live FixtureProject access or recovery, Runtime deployment, release
  rebuild, Full Rebuild, broad regression, commit and push were `NOT RUN`.
  TASK-072 dist and all protected dirty/local state remain untouched.
- Writer released. The already-authorized independent read-only scoped Verifier
  is admitted against this stable seven-file snapshot and focused evidence.

## Independent Verifier D1 Result - 2026-10-08

- Functional verdict: `FAIL`; evidence status: `COMPLETE` for the deterministic
  source/generated review. One BLOCKER in the new candidate's supported recovery
  path; this is not a claim of new damage to the untouched installed Runtime.
- Seven source hashes match; recomputed manifest SHA-256 is
  `ffdf3eef26465789824d171a3530c7a9f7802e5a502963d52d0c4d6ec280fd9f`.
  Receipt identity, success, 19/19 primary plus 6/6 adjacent and cleanup agree.
  Coder build/execution evidence remains valid but does not cover the host restart
  sequence below. R1/R2 failures remain unchanged.
- BLOCKER: ordinary Supervisor restart erases attributable pending-recovery
  projection and removes the only supported UI recovery entry. Completion first
  records current-command `published/pending` and its ack mismatch correctly.
  After process exit, Supervisor starts an ordinary Service for the retained
  claim; it does not request explicit recovery. The new adapter initializes its
  command projection to `None`. Host `PeekCommand` hits the retained prior ack
  mismatch before attributing the claim, then `PublishRecoveryFailure` writes
  this empty projection and exits. Project Control consequently hides
  `Complete Published Command`; another ordinary Retry repeats the sequence.
- Source locations: `ExternalControlAdapter.cs:787` (initial projection),
  `:1075` (recovery failure), `:1262` (initial published/pending), `:2059`
  (serialization); `ProductionProjectService.cs:236` (normal startup path);
  `UnityResDBProjectServiceSupervisor.cs:175` and `:759` (ordinary start);
  `UnityResDBProjectWindow.cs:645` and `:1577` (recovery availability).
  This loses the supported normal user recovery path after restart/reopen, though
  it neither changes the generation/database nor launches another Worker.
- Coverage gap: `ProjectBindingAdmissionContractTests.cs:160` and `:250` go
  directly from ordinary completion failure to a recovery-enabled adapter.
  They do not interpose ordinary `ProductionProjectServiceHost.RunAsync` with
  `recoverPublishedCommand:false` or the Supervisor restart path.
- Original UI attribution FOLLOW-UP is otherwise CLOSED: old baseline A cannot
  be attributed to new command B; status-v3 producer/Editor codec/consumer agree;
  completion follows ack/lifecycle/claim; injected retirement/terminal failures
  preserve error and recover with launch count 1; diagnostic discard preserves
  current/unknown ownership under the approved development policy.
- Review approximately seven minutes, over target300s and within hard600s.
  No test/build rerun, Unity/MCP/live access, edits, Git mutations or Coder contact.
  Installed Runtime, actual Fixture recovery, release build/install, Full Rebuild,
  broad regression and performance remain NOT RUN/DEFERRED.
- Planner received this consolidated finding and released both roles. No further
  Coder work is dispatched. Task remains DOING awaiting User disposition.

### Proposed next correction (not authorized)

- Service must preserve or reconstruct attributable current-command publication
  and incomplete closure across an ordinary process restart, using the existing
  durable claim/result/receipt/generation authority. Do not rely on any baseline
  or blindly trust stale status; keep unknown/contradictory evidence unproven.
- Ordinary startup may expose the pending-recovery conclusion but must not silently
  perform explicit old-ack retirement/recovery or launch a duplicate Worker.
  Keep original error and the supported Editor recovery entry available.
- Add the immediate production-host regression: published command -> ordinary
  completion failure -> normal host restart -> Editor recovery still available
  -> explicit recovery; assert unchanged generation/DB, one Worker launch and
  no false attribution for old A/new B. Keep the existing selector/adjacent scope.
- A User-authorized correction would use one coherent bounded Coder/Verifier
  chain; Verifier would recheck this finding and immediate regression only.
  Live operation, deployment and another Full Rebuild remain outside it.

## User-authorized restart projection repair D2 - 2026-10-08

- User accepted the proposed correction above with "同意". Its previously
  pending scope is now authorized as one Coder -> independent Verifier chain.
  D1 failure and all earlier results remain immutable.
- Only repair the normal Service restart projection gap and immediate host/UI
  regression. Reconstruct current-command publication from existing validated
  durable authority before startup failure can overwrite it with empty state.
  Preserve the initiating error and explicit UI recovery, do not automatically
  retire old acks or complete recovery during ordinary startup. Existing current
  command identity, no duplicate Worker and published DB preservation apply.
- Generated test must actually interpose ordinary production host startup with
  recovery disabled, then use explicit recovery; direct construction of a
  recovery-enabled adapter alone does not close the finding. Include old A/new B
  and contradictory/missing evidence immediate regression without broader audit.
- Implementation scope: current Service host/adapter and directly necessary
  production helpers, existing binding-admission fixtures; change Editor only if
  the same scoped host/UI path requires it. No new migration/status framework.
- Use the existing focused-project-binding-admission wrapper and six adjacent
  queue cases. Declare revised primary count. Both actual Production/Sidecar and
  Harness graphs must pass. At most two unique 600-second wrapper runs, second
  only for routine compile/fixture wiring correction; preserve failed evidence.
  Behavioral/ownership/cleanup/design failure stops and returns to Planner.
- Stable complete PASS plus released writer admits the original read-only
  Verifier automatically. Review only D1 restart finding and its immediate
  regression; target300s/hard600s, no tests/build rerun by default.
- Original Coder and Verifier are confirmed stopped and available. Resume them
  in sequence; no concurrent review/writer. All Fixture/Unity/MCP/live recovery,
  deployment/dist modification, Full Rebuild, broad tests and Git exclusions
  remain in force. Source/generated PASS is not operational acceptance.

## D2 restart projection Coder Result - 2026-10-08

- Functional verdict: `FAIL`; evidence status: `PARTIAL`. The D2 source
  candidate compiles in both required graphs, but the new contradictory-evidence
  regression did not pass. The snapshot does not admit Verifier.
- Candidate mapping: ordinary `ProductionProjectServiceHost` startup reads the
  validated current claim before `PeekCommand`; the adapter first projects that
  command as `unproven/pending`, and only promotes it to `published/pending`
  after the existing Fast result/handoff/lifecycle/active-generation validation.
  This projection helper does not adopt work, publish an ack, retire a claim or
  launch a Worker. Existing `PublishRecoveryFailure` retains the startup reason.
- Prepared production-backed primary fixtures are `20` (previous `19`): added
  `ordinary_host_restart_preserves_published_recovery_projection`. It invokes an
  ordinary production host with `recoverPublishedCommand:false` for missing,
  contradictory and valid evidence, then a recovery-enabled host, with unchanged
  generation/database and one-launch assertions. Adjacent fixtures remain `6`.
- R1 receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d2-r1/result.json`.
  Both Harness and Production/Sidecar graphs passed with 0 warnings / 0 errors;
  primary result was `19/20`. The new fixture failed while constructing its
  contradictory result because it used the create-new immutable production
  writer on an existing control file: `Index Worker immutable control file already exists.`
  Receipt status is `failure`, elapsed 43,616 ms, source snapshot SHA-256
  `03e36d4bad85e888c552a3f3f8d39212a9dbbc982a1da5404048f8f504c1c9d3`,
  cleanup `removed`, cleanup error `none`; receipt SHA-256 is
  `3c46d4f4f870fdf89068382d79e124e65d28b772d07db3639e3dac4c6e41bfbf`.
- The authorized routine fixture-wiring correction replaced only that attempted
  overwrite with canonical bytes in the owned generated fixture. Product code,
  identity validation and assertions were unchanged.
- R2 receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d2-r2/result.json`.
  Both Harness and Production/Sidecar graphs again passed with 0 warnings / 0
  errors; primary result was `19/20`. The new fixture reached and failed the
  frozen contradictory-evidence assertion:
  `Contradictory result evidence falsely attributed publication across ordinary restart.`
  The retained aggregate result does not identify which conjunct failed; no
  unproved sub-cause is claimed. Receipt status is `failure`, elapsed 38,757 ms,
  source snapshot SHA-256
  `928dcb30defe556a8c63b15d8c350f327bc2b576fa739e7810b7719aa8f2fa53`,
  cleanup `removed`, cleanup error `none`; receipt SHA-256 is
  `690f8e692c368e6272289c03a3f1423ada752349b3aa99e20c8ffda38e23c794`.
- The ordered fixture proves its missing-result assertion completed before the
  R2 failure. Valid-evidence ordinary restart, explicit recovery, final unchanged
  database/generation and completed UI projection were after the failed assertion
  and therefore `NOT RUN`. The six adjacent fixtures were also `NOT RUN`.
- Both authorized runs are consumed. No third invocation, assertion relaxation
  or post-failure product repair was performed.
- Current eight-file source manifest SHA-256:
  `ecafbaa5f0d94ac4f9f6e3f23f40199b67292f71bbeb3cb55f6d6f1325cff1a6`.
  Exact file digests are preserved in the D2 R2 handoff directory.
- Stable failure handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d2-r2/coder-handoff.md`.
- Unity/MCP/live FixtureProject recovery, Runtime deployment, release rebuild,
  Full Rebuild, broad regression, commit and push were `NOT RUN`. TASK-072 dist
  and all protected dirty/local state remain untouched.
- Writer released. Next actor: User/Planner. Decide whether to authorize a new
  bounded attribution/correction; do not dispatch Verifier against this snapshot.

## Planner D2 bounded attribution and fixture continuation - 2026-10-08

- Read-only attribution found a concrete expectation mismatch in the new fixture:
  `ProjectBindingAdmissionContractTests.cs:348` expects
  `external_index_recovery_configuration_mismatch`, whereas the unchanged
  `ProductionFastFullRebuildJob.ReadRecoveredResult` receipt-digest rejection at
  `FastFullRebuildProduction.cs:1052` emits
  `index_worker_recovery_configuration_mismatch`. The fixture sets exactly this
  receipt-digest contradiction. No production change or assertion relaxation is
  justified by the aggregate R2 error. Other conjuncts remain unproven until run.
- Under User's standing same-scope fixture-wiring repair authority, authorize
  original Coder to correct only this exact expected production error code and
  split the compound contradiction assertion into individually diagnostic checks,
  preserving every publication/completion/identity/UI expectation. Statically
  verify the existing read/validation path before running. No product changes.
- Preserve D2 R1/R2; one new unique invocation of the same bounded focused wrapper
  is authorized, with 600-second limit, both graphs, primary20 and adjacent6.
  Any failure stops this continuation; no additional invocation. A stable complete
  PASS admits the already-authorized independent finding-only Verifier.
- This corrects a test contract spelling mismatch; it neither changes the frozen
  product design nor retrospectively passes D2. All live/Git exclusions remain.

## D2 bounded attribution continuation Result - 2026-10-08

- Functional verdict: `FAIL`; evidence status: `PARTIAL`. The single authorized
  continuation run was consumed and the snapshot does not admit Verifier.
- Static verification confirmed the fixture changes only `ReceiptSha256`, while
  the unchanged `ProductionFastFullRebuildJob.ReadRecoveredResult` receipt-digest
  branch declares `index_worker_recovery_configuration_mismatch`. Product host
  and adapter hashes remained exactly those of D2 R2.
- The fixture expected code was corrected to that declaration and the compound
  contradiction assertion was split into six independent checks without removing
  or weakening exception type, error code, command identity, publication,
  completion or UI recovery expectations. No product source was changed.
- Receipt:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d2-continuation-r1/result.json`.
  Harness and Production/Sidecar graphs passed with 0 warnings / 0 errors. The
  primary suite was `19/20`; the six adjacent fixtures were `NOT RUN`.
- The new diagnostic split proved the observed failure is a
  `ProjectServiceContractException`, then failed the next check:
  `Contradictory receipt digest returned an unexpected recovery error code.`
  The actual runtime code is not retained in the aggregate receipt, so no further
  sub-cause is claimed without another authorized run.
- Receipt status is `failure`, elapsed 46,766 ms, source snapshot SHA-256
  `61632124818f7baa8d14090addc3c500236cc1a7e2ea5816e8d933090227e154`,
  cleanup `removed`, cleanup error `none`; the owned run root is absent. Receipt
  SHA-256 is
  `27902550d58453c5fd8e3de9fa74424396992504f3253367e2193663cd1ee9d7`.
- Current eight-file manifest SHA-256:
  `b930c1e2cca3272af5a59e8be020cd11688573f5858ae6788ace85c022beba66`.
  Exact digests are preserved in the stable continuation handoff directory.
- Valid-evidence ordinary restart, explicit recovery, final unchanged database/
  generation checks and adjacent fixtures remained after the failed assertion and
  are `NOT RUN`. No retry, product repair or further fixture edit followed.
- Stable failure handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d2-continuation-r1/coder-handoff.md`.
- Unity/MCP/live FixtureProject recovery, Runtime deployment, release rebuild,
  Full Rebuild, broad regression, commit and push were `NOT RUN`. TASK-072 dist
  and protected dirty/local state remain untouched.
- Writer released. Next actor: User/Planner. A new authorization is required for
  any further runtime-code attribution or fixture diagnostics; do not dispatch
  Verifier against this snapshot.

## Planner repeated-failure disposition - 2026-10-08

- Both roles are stopped; Verifier has not resumed against D2. All D2 builds
  passed, but primary20 remains19/20 and valid-evidence restart/explicit recovery
  plus adjacent6 remain unexecuted. The original D1 restart finding is OPEN.
- Correction to prior attribution: the known downstream production error-code
  spelling mismatch was real in source, but did not establish which guard the
  runtime actually reached. The continuation still rejected an unexpected code
  and failed to retain that code/message. Do not claim false publication, a
  product design contradiction, or a fixture-only root cause from this evidence.
- Stop speculative error-code substitution. This repeated test boundary failure
  triggers bounded design/evidence review under the existing workflow. The product
  invariant remains unchanged: Service reconstructs only attributable publication,
  keeps unproven evidence unproven, and leaves explicit recovery available for
  proven publication across ordinary restart without duplicate Worker execution.
- The immediate evidence gap is at the test failure boundary: actual exception
  code/message and current-command projection are not preserved before the exact
  code assertion aborts. Merely splitting the assertion did not close that gap.
- Proposed next authorized scope: persist bounded actual exception type/code/message
  and command publication/completion/identity/UI projection before assertions;
  diagnose the first divergent production-host boundary, then correct only the
  demonstrated fixture or same restart-recovery defect without weakening exact
  identity/publication checks. Preserve all failed runs and existing diagnostics.
  Use a coherent bounded diagnosis/repair/Verifier chain, not repeated guessed
  error-code substitutions. No such new run or implementation is dispatched yet.
- No changes to FixtureProject, live Service/Runtime state, existing release,
  Full Rebuild or Git. User decides the next diagnostic/repair authorization.

## User-authorized diagnostic and repair closure D3 - 2026-10-08

- User explicitly authorized the proposed complete diagnostic/repair/Verifier
  chain. Preserve all prior failed snapshots/results. Same product invariant and
  D1 restart finding; no objective expansion or new compatibility requirement.
- First retain bounded actual exception type/code/message plus current-command
  identity/publication/completion/generation/UI decision before assertions can
  abort. Diagnostics must survive owned-run cleanup via existing bounded evidence
  capture. Do not just change the expected code or accept a set of possible codes.
- One diagnostic run may intentionally retain the existing failing assertions.
  Its expected stop does not end this authorized chain: inspect retained facts,
  trace the first divergent real host/read/validation boundary, and correct only
  the proven fixture or same restart-recovery implementation defect. Reconcile
  the exact error assertion with its owning production contract, preserving
  fail-closed and all identity/state/database/no-relaunch assertions.
- Budget: at most three unique invocations of the existing focused wrapper, each
  hard600s: one diagnostic, one evidence-backed repair validation, and one optional
  routine compile/fixture-wiring correction. Stop after a complete PASS. A newly
  unrelated behavior, ambiguous evidence, unsafe cleanup, timeout or changed
  product invariant returns to Planner; no indefinite retries or broad suite.
- Use focused-project-binding-admission, both real Production/Sidecar and Harness
  graphs, primary20 (disclose any justified same-scope count change), adjacent6.
  Original D1 host restart/explicit recovery and missing/contradictory evidence
  expectations stay mandatory. Static setup/dependency inspection precedes runs.
- Original Coder resumes as sole writer, appends immutable diagnostic/fix result
  and stable handoff, then releases writer. Complete PASS automatically admits
  the original read-only Verifier for D1 restart finding and immediate regression,
  including whether diagnostic/code assertion repair preserved the contract.
  Review target300s/hard600s, no reruns by default; parent persists findings.
- No Unity/MCP, real Fixture/Library inspection or mutation, live recovery,
  deployment, dist changes, Full Rebuild, private resources, broad tests or Git
  mutation. Source/generated acceptance remains distinct from operational use.

## D3 diagnostic and repair Coder Result - 2026-10-08

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the authorized
  source/generated Coder gate. Writer is released and the original independent
  finding-only Verifier is admitted. Operational recovery remains a later gate.
- The diagnostic run retained the actual divergence before cleanup. Both graphs
  built with 0 warnings / 0 errors; primary was `19/20`; adjacent was not run.
  The ordinary host reported `external_command_ack_project_mismatch` with the
  current command still `unproven/pending`, no generation and no UI recovery.
  Receipt `task071-command-state-recovery-20261008-d3-diagnostic-r1/result.json`
  has source snapshot
  `29688f5b3a4031a0447e9e5815797e1796f61b5106431829748f53cb199e7835`,
  elapsed 49,243 ms, cleanup `removed` / `none`, and SHA-256
  `4a3a034e1cc15b8ce645f5473ce577e1803f5bec1298a85ba359e8c45c5bc505`.
- Static path tracing proved the fixture generated its handoff, result, lifecycle
  and publication under the run-scoped POC root while the actual ordinary host
  reads `ProjectServicePaths.Production(projectRoot)`. External configuration,
  request, claim, ack and status slots are shared under the generated control
  root, explaining why the host saw the claim and obsolete ack but no Worker
  evidence. No product defect or identity-check relaxation was inferred.
- The fixture-only repair now admits and executes this production-host regression
  through a production-path store, Worker controls and immutable publisher. Its
  missing, contradictory, valid restart and explicit recovery assertions all use
  that same production root. The bounded diagnostic text remains in place.
- The evidence-backed repair run built both graphs with 0 warnings / 0 errors and
  all primary behavior passed `20/20`. It then returned 1 before adjacent tests
  because `ExpectedFixtureCount` remained 19. Receipt
  `task071-command-state-recovery-20261008-d3-repair-r1/result.json` has source
  snapshot
  `d0fb090f39f84d8aba3dce3fa006001ce3e5c657c246fe8abfc91993a48759f3`,
  elapsed 45,062 ms, cleanup `removed` / `none`, and SHA-256
  `49538a0a4f31f7a5380659dd159cbfc4ee17a6852f138b2c45bbe04ae4857a59`.
- The authorized routine fixture-wiring correction changed only that exact count
  from 19 to 20. The final run
  `task071-command-state-recovery-20261008-d3-wiring-r1/result.json` passed both
  graphs with 0 warnings / 0 errors, primary `20/20`, and adjacent `6/6`.
  Receipt status is `success`, elapsed 47,076 ms, source snapshot
  `a6e4a937f5c1ed1125fe9481f6fa9b1f881b36f8809509962f2c2f3d062ee76c`,
  cleanup `removed` / `none`, absent run root, and receipt SHA-256
  `a7c08790bce78c772e4923cb8dc704bb12e210e68eafb907cf4d9e8cc4ef0244`.
- The current eight-file source manifest SHA-256 is
  `813fa0eba60c0566305b686c2116c4f9cab9ebceb135aab887fccc8699582000`.
  Stable handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task071-command-state-recovery-20261008-d3/coder-handoff.md`.
- All three D3 wrapper invocations are consumed. Unity/MCP/live FixtureProject,
  Runtime deployment, actual recovery, release rebuild/install, Full Rebuild,
  broad regression, performance, commit and push were `NOT RUN`. Protected dirty
  state and TASK-072 dist remain untouched.
- Next actor: dispatch `resdb.verifier.deep` for the already-authorized read-only
  D1 restart finding and immediate regression review. It should use this stable
  snapshot without rerunning tests by default and return one consolidated report.

## Independent Verifier D3 Finding Recheck and Planner Closure - 2026-10-08

- Functional verdict: `PASS`; evidence status: `COMPLETE` for authorized source/
  generated acceptance. Original D1 ordinary-restart recovery BLOCKER CLOSED;
  no new or residual finding in the permitted immediate-regression scope.
- All eight source hashes match; ordered manifest SHA-256:
  `813fa0eba60c0566305b686c2116c4f9cab9ebceb135aab887fccc8699582000`.
  Final receipt SHA-256:
  `a7c08790bce78c772e4923cb8dc704bb12e210e68eafb907cf4d9e8cc4ef0244`;
  snapshot `a6e4a937f5c1ed1125fe9481f6fa9b1f881b36f8809509962f2c2f3d062ee76c`.
  Success47,076ms, Harness and Production/Sidecar zero warnings/errors,
  primary20/20, adjacent6/6, cleanup removed/no error agree with stable handoff.
- Ordinary startup reconstructs current-command projection before `PeekCommand`:
  claim initially unproven/pending, promoted only after existing recovered result
  and terminal validation. Missing/contradictory evidence cannot expose recovery.
  Confirmed in `ProductionProjectService.cs:236` and `:719`,
  `ExternalControlAdapter.cs:1075` and `:1500`, `FastFullRebuildProduction.cs:1034`.
- Reconstruction is projection-only; it does not adopt work, write ack, retire
  claim/prior ack or launch Worker. Ordinary old-ack rejection preserves the
  reconstructed published/pending status and original error. Explicit recovery
  remains a separate supported action.
- The new fixture runs admission, actual production job and publisher under
  `ProjectServicePaths.Production`; both ordinary and explicit hosts read the same
  evidence. It does not copy evidence into place. Missing/contradictory checks
  preserve identity, unproven/pending, empty generation and no recovery action.
  Valid restart preserves claim/old ack, DB/generation and one launch/concurrency1;
  explicit recovery proves current ack, terminal lifecycle, retired claim,
  completed projection and unchanged publication. Locations:
  `ProjectBindingAdmissionContractTests.cs:303`, `:353`, `:408`, `:437`.
- D3 product hashes confirm fixture-only repair and count19->20. No identity or
  publication guard weakened. All historical failures remain failures.
- Verifier review approximately4min, within target300s/hard600s. No tests/builds
  rerun, live access, edits, Git mutations or Coder contact by Verifier.
- Planner accepts this scoped PASS and closes TASK-071 source/generated work.
  Prior UI attribution FOLLOW-UP and D1 restart BLOCKER are both closed. Both
  roles stopped, writer none; no further source review or run is required now.
- Runtime installation, Unity compilation/UI behavior and actual retained-claim
  recovery remain deferred. TASK-072's existing release is immutable and does
  not contain these final changes. A new local release and separately authorized
  Fixture install/recovery gate are next; no extra Full Rebuild is proposed.
- No commit/push, deployment or real Fixture operation occurred. Parent TASK-067
  remains open with its current operational evidence preserved.
