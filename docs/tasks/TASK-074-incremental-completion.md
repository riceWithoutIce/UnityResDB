# TASK-074: Incremental completion and failure diagnostics

## Status

DONE (source/generated scope; installed recovery deferred)

- Parent task: TASK-067-fixture-v2-activation
- Active actor: User/Planner
- Active writer: none
- Dispatch status: source_generated_verified_done
- User authorized repair after bounded C1r deletion attribution, 2026-10-08.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Follow the established exact profile registry and serial stable-result review.
- Selection reason: async writer ordering, durable publication/ack and diagnostics.

## Objective

Make a count-changing import observation complete through the actual production
incremental sink without sampling unprocessed writer state. Preserve actionable
failure diagnostics when application stops, while keeping old publication and
pending observations intact. Do not weaken correctness checks or replay live work.

## Frozen findings and evidence

Read .codex-artifacts/task067-r5-20261008/c1r-delete-attribution.md and
c1r-delete-failure.json. These are sufficient incident input; do not inspect real
FixtureProject or current processes. Installed R5 document hashes matched source.
PublishAsync enqueues only; the incremental producer samples CurrentIdentityCount
for a terminal before writer processing necessarily completes. Deletion permits
stale counts and candidate_catalog_count_mismatch. Exact historical exception was
not retained; do not claim a runtime reproduction from static reasoning alone.
Outer Service catch discards exception and only marks unavailable. Live state is
observation4/applied3 with prior valid generation preserved. Prior source and live
attempt reports remain immutable.

## Scope and design boundary

- FullRebuildIncrementalProduction.cs and SingleWriterFactAggregator.cs plus
  directly necessary aggregator message/API definitions. Establish one ordered
  completion contract: final counts must reflect processed preceding operations;
  preserve existing caller-declared count validation and normal completion APIs.
  Prefer a bounded explicit barrier or writer-owned terminal operation; no sleeps,
  indefinite waits, retries, negative/sentinel bypass or blanket assertion removal.
  Cancellation/writer fault must release waiters and preserve initiating failure.
- ProductionProjectService.cs queue-drain failure boundary and directly necessary
  existing status/diagnostic plumbing. Preserve bounded cause/code/message and
  observation/job context, including cleanup failure separately, through heartbeat
  updates. Reuse existing status/log fields where possible; no new wire schema,
  generic logging framework, automated reset/restart/rebuild or queue migration.
  Keep unavailable/freshness refusal and no-ack-on-failure semantics.
- FullRebuildMetaCoverageContractTests.cs or one focused incremental test class,
  minimal Harness-only selector/build wiring and existing validation wrapper.
  A new in-process test seam may control writer scheduling; no production test
  dependency. Do not fold the earlier stale active_generation presentation issue
  into this repair. Record it as deferred scope.
- This task card, bounded ignored evidence and directly necessary fixture plumbing.
  Planner owns parent card/roadmap. Preserve all unrelated dirty work.

## Acceptance criteria

- [x] Deletion-only production incremental execution succeeds even when the writer
      is held until the producer reaches completion. Folder-plus-child deletion
      also succeeds. Preserve GUID/path semantics, v2 policy and atomic publication.
- [x] Old identity/facts/edges/evidence removed; unaffected assets/relations retained.
      Accepted successor outcome binds observation and parent; ack follows acceptance.
      Retain strict rejection for genuine caller-declared count mismatch.
- [x] Barrier/completion cancellation or writer fault cannot hang, publish a partial
      candidate or acknowledge failure; preserve prior active generation and reason.
- [x] The actual Service drain failure path exposes bounded initiating diagnostics,
      does not lose them on subsequent normal status updates, and retains cleanup
      failure separately. Unavailable state never reports fresh or auto-retries.
- [x] Existing relevant production meta-coverage seven fixtures remain passing;
      sole adjacent queue six fixtures retained. New cases are deterministic and
      use actual production sink/Service path, not a substitute scheduler model.
- [x] Actual Harness and production graphs pass independently; focused evidence
      bound to source/locks; owned validation outputs cleaned; stable handoff ready.

## Verification and authorized budget

- Add narrowly scoped selector focused-incremental-completion using the existing
  wrapper; run only new repair cases plus the existing seven production meta
  coverage fixtures and six queue fixtures. No legacy v1/full-regression suite.
- Exact command from project-service-poc/scripts:
  ./Run-Contract-Tests.ps1 -Selector focused-incremental-completion
  -RunId <unique-task074-run> -HardTimeoutSeconds 600
- Reuse the existing bounded dual-graph wrapper, pinned locked restores, isolated
  outputs and production provenance. Record fixture names/counts before execution.
  One wrapper invocation, no build/selector retries; first failure preserves original
  logs and returns PARTIAL. Routine pre-run edits/static checks stay within scope.
  Stop any run at its600s hard limit; no new attempts or expanded tests inferred.
- Coder appends Result with exact files/digests, build/test counts, original errors,
  cleanup and stable handoff. No commit/stage/push. Parent waits during coding.
- Stable PASS and writer release automatically admit one independent read-only
  original-findings/immediate-regression review; target300s/hard600s, no reruns,
  live inspections or audit expansion. Return findings once to User/Planner.

## Protected and deferred gates

No reads or writes to real FixtureProject resources/Library, consumer configs,
live queues/DB/runtime, old dist, Unity/MCP, external processes or other projects.
Use owned generated validation roots only; no system Temp fixture artifacts.
No AIServer Memory/Wiki, full regression, benchmarks, release/install, live restart,
queue replay, Full Rebuild or Git publication. Generated validation does not prove
installed activation; deployment and the retained observation recovery are later
explicit operations. Existing C1r failure stays immutable.

## Next

- Coder implements and returns stable result; passing evidence triggers the declared
  independent Verifier. Otherwise return to User/Planner without new run or repair.

## Attempt 2 Fixture Correction Authorized - 2026-10-08

- User explicitly authorized the proposed fixture-only correction and one new
  bounded verification following Attempt1. Preserve Attempt1 result and handoff.
- Only correct the generated formal configuration's CaptureEnabled,
  InstanceRuleVersion and SettingsHash binding construction in
  FullRebuildMetaCoverageContractTests.cs; use the existing production contract
  values/derivation. Do not relax validation or change production implementation,
  test assertions, selector scope or prior evidence. Same Coder profile/owner.
- One new unique RunId and same focused-incremental-completion wrapper with
  HardTimeoutSeconds600: Harness/production graphs, primary4, meta7, queue6.
  First failure stops without retry. Stable PASS and writer release automatically
  admit the declared read-only Verifier under this same grant.
- No live resources/queue/runtime, deployment, Unity/MCP or Git publication.

## Coder Result - Attempt 1 fixture-admission stop - 2026-10-08

- Functional verdict: `INCONCLUSIVE`. Evidence status: `PARTIAL`. Verifier
  admission: `DENIED`. The sole Coder writer is released; no commit, stage, push,
  Unity/MCP, real FixtureProject/Library, live queue/runtime, dist, external process
  control or second validation attempt occurred.
- Implemented the scoped source snapshot: writer-owned ordered candidate completion;
  production incremental deletion uses that terminal without sampling unprocessed
  writer state; cancellation/fault still completes through the existing Worker task;
  Service drain failures retain bounded cause/code/message, observation/job context
  and a separately labelled cleanup failure in existing `last_error`; the focused
  selector and Harness/Production graph wiring are present.
- Sole command: `./Run-Contract-Tests.ps1 -Selector
  focused-incremental-completion -RunId
  task074-incremental-completion-20261008-01 -HardTimeoutSeconds 600`.
  Harness graph: PASS, 0 warnings / 0 errors. Production graph: PASS, 0 warnings /
  0 errors. Primary fixtures: `0/4`; all four stopped during generated-project
  construction before their behavior assertions. Existing production meta coverage
  `0/7 executed` and adjacent queue `0/6 executed` because the selector stopped after
  the failed primary group.
- Original first error: `external_configuration_binding_invalid: External project
  configuration has an invalid v2 binding contract.` The frozen stack enters
  `ExternalProjectConfiguration.Validate` from `FullRebuildImportQueueV2` while
  constructing `GeneratedV2Project`. Read-only source context shows the fixture used
  the formal configuration schema without the required `CaptureEnabled`,
  `InstanceRuleVersion` and `SettingsHash` binding fields. This is fixture admission,
  not a runtime reproduction or product PASS; no correction or retry followed.
- Stable validation source SHA-256:
  `2bffb6aa3a9e5999ab0a759380a16faa53c023f5068f9dc19add6486ff2b1611`.
  Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/
  task074-incremental-completion-20261008-01/result.json`, SHA-256
  `92510ca1cbba9d424e1dacd56a73dc1b5ccfe3cf76ef41d63cf8df7eab59f768`.
  Wrapper status `failure`; elapsed `40548ms`; cleanup `removed`; cleanup error
  `none`; generated work root removed.
- Stable ignored handoff:
  `.codex-artifacts/task074-incremental-completion-20261008/coder-handoff.md`.
  It records exact changed-file and lock digests. The previously deferred stale
  `active_generation` presentation issue remains outside this repair.
- Next actor: User/Planner. A fixture binding correction and any new focused attempt
  require a new explicit disposition; do not start the declared Verifier from this
  non-passing snapshot.

## Coder Result - Attempt 2 compile stop - 2026-10-08

- Functional verdict: `INCONCLUSIVE`. Evidence status: `PARTIAL`. Verifier
  admission: `DENIED`. The sole Coder writer is released. Attempt 1, its Result,
  evidence and handoff remain unchanged.
- Per the authorized fixture-only correction, the generated formal configuration in
  `FullRebuildMetaCoverageContractTests.cs` now uses the existing authoritative
  settings creation/parse pattern and provides `CaptureEnabled`,
  `InstanceRuleVersion`, and `SettingsHash`. No production implementation, assertion,
  selector, scope, protected state or prior evidence was changed.
- Sole command: `./Run-Contract-Tests.ps1 -Selector
  focused-incremental-completion -RunId
  task074-incremental-completion-20261008-02 -HardTimeoutSeconds 600`.
  The Harness graph failed compilation with 0 warnings / 2 errors. Production graph,
  primary4, existing meta7 and adjacent queue6 were not executed. No retry or
  post-failure correction followed.
- Exact compiler errors: `FullRebuildMetaCoverageContractTests.cs(1036,33): error
  CS0103: 当前上下文中不存在名称“UnityResDBProjectBindingSettings”` and the same
  `CS0103` at `(1041,28)`. The first actual failure is a
  Harness test compilation-boundary failure, not product behavior or runtime evidence.
- Stable validation source SHA-256:
  `0aa1f382ed3cd25281e74907790ab106a3239cde8ac0fb3bcda97d1a5f266dfa`.
  Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/
  task074-incremental-completion-20261008-02/result.json`, SHA-256
  `058bc000e41a62a13dd5be4c80f8024ba9b5cd43f42f223e5e61a3d35ef53ccc`.
  Wrapper status `failure`; original wrapper error `dotnet failed with exit code 1.`;
  elapsed `16083ms`; cleanup `removed`; cleanup error `none`; generated work root
  removed.
- Stable ignored handoff:
  `.codex-artifacts/task074-incremental-completion-20261008/
  attempt2-coder-handoff.md`. It records all task source and lock digests.
- Next actor: User/Planner. Decide disposition of the Harness symbol-resolution
  failure. No further repair/run is authorized, and this snapshot must not enter
  independent Verifier review.

## Attempt 3 Fixture Reference Correction Authorized - 2026-10-09

- User explicitly authorized the proposed test reference correction and one
  new same-scope validation. Earlier Attempts1/2 and their handoffs are immutable.
- Correct the two unresolved fixture references using the existing authoritative
  binding-settings namespace/API with the established Harness compilation guard;
  confirm the actual factory signature before validation. Preserve configuration
  semantics, production source, assertions and selector4+7+6 scope.
- Re-establish stable source/lock identities, then invoke the same wrapper once
  with a unique Attempt3 RunId and HardTimeoutSeconds600. Pre-run static fixture
  corrections are covered; any formal validation failure stops without retry.
  Record all original errors, cleanup, counts and a new bounded handoff.
- Complete stable PASS and writer release admit the original independent read-only
  review automatically. No live inspection, deployment, Unity/MCP, replay/reset,
  resource cleanup, Full Rebuild or Git publication is included.

## Coder Result - Attempt 3 primary fixture stop - 2026-10-09

- Functional verdict: `FAIL`. Evidence status: `COMPLETE`. Verifier admission:
  `DENIED`. The sole Coder writer is released. Attempts 1/2, their handoffs and
  evidence remain immutable; no retry, post-failure correction, commit, stage,
  push, Unity/MCP, live FixtureProject/Library, runtime queue, distribution or
  external process control occurred.
- The authorized fixture reference correction added only a Harness-scoped alias
  from `UnityResDBProjectBindingSettings` to the authoritative
  `RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings` in
  `FullRebuildMetaCoverageContractTests.cs`. The existing calls still use the
  confirmed `CreateDefaultAdoptionBytes(string projectId)` and
  `Parse(string projectRoot, byte[] bytes)` signatures. Production repair,
  assertions, binding semantics and selector scope were unchanged.
- Sole command: `./Run-Contract-Tests.ps1 -Selector
  focused-incremental-completion -RunId
  task074-incremental-completion-20261009-03 -HardTimeoutSeconds 600`.
  Harness and Production locked real-reference graphs both built with zero
  warnings/errors and passed all five declared output-provenance checks.
- Primary fixtures returned `2/4`. The preserved original errors are
  `v2_completion_cancellation_and_writer_fault_preserve_state: The
  completion-cancellation baseline did not publish.` and
  `v2_service_drain_failure_diagnostics_persist: The service diagnostics
  baseline did not publish.` The selector then stopped; existing production
  meta coverage is `0/7 executed` and adjacent import queue is `0/6 executed`.
  This is focused generated-fixture behavior evidence, not live activation or a
  historical exception reproduction.
- Stable validation source SHA-256:
  `02df0fc509778aeaea4e6e62badcdeee673f2e0eba78dffb25e7993c2117c268`.
  The only changed validation source file is
  `FullRebuildMetaCoverageContractTests.cs`, SHA-256
  `abe711533ce0bee174a451e0e060c10edced612768f50e85afa6f13dbd41fdf4`;
  all frozen production repair and wrapper hashes match Attempt 2.
- Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/
  task074-incremental-completion-20261009-03/result.json`, SHA-256
  `02563f133a849ab05430f5a2bfc4674a9806a9701d6ba250923641e6cb157bdd`.
  Wrapper status `failure`; elapsed `52088ms`; cleanup `removed`; cleanup error
  `none`; generated run root removed. All ten protected lock digests remained
  equal to Attempt 2 before and after execution.
- Preflight inventory:
  `.codex-artifacts/task074-incremental-completion-20261008/
  attempt3-preflight.md`, SHA-256
  `1ffd8bb29c29002027950caf7f02c86062cf5c6091c248a5c9a8e998139abbc4`.
  New bounded handoff:
  `.codex-artifacts/task074-incremental-completion-20261008/
  attempt3-coder-handoff.md`.
- The original timing-source bug remains source-level confirmed by the frozen
  incident inputs and repair; no exact historical exception proof is claimed.
  The deferred stale `active_generation` presentation issue remains out of scope.
- Next actor: User/Planner. Decide disposition of the two primary fixture
  baseline-publication failures. Attempt 3 is exhausted and this snapshot does
  not admit the independent Verifier.

## Planner Attempt 3 Intake and Bounded Fixture Attribution - 2026-10-09

- Attempt3 remains immutable FAIL/COMPLETE for the executed focused run; overall
  behavior acceptance remains incomplete. The two delayed deletion cases passed;
  cancellation/writer-fault and Service diagnostic behavior were not reached.
- Stopped Coder performed a read-only attribution using source/retained evidence,
  without edits or commands rerun. It exceeded its120s target (approximately four
  minutes); this is attribution overhead, not index performance or another test run.
- Confirmed fixture contradiction: AddIdentityOnly writes a C# comment, whereas
  Cancelled.asset/Faulted.asset are classified yaml_candidate and parsed as Unity
  YAML. Use .cs for these identity-only deletion cases, or actual valid YAML;
  preserve the held-writer cancellation/failure assertions. Writer-fault subcase
  was not executed because cancellation baseline failed first.
- Confirmed fixture contradiction: production:true uses production paths, but
  shared ProductionFixture creates a contract_fixture execution profile via
  CreatePoc. Production request validation requires a registered profile; the
  registry contains acceptance_pending/development_validation. Correct fixture
  profile selection using ProductionIndexJob.ObserveExecutionProfile for production
  paths; retain CreatePoc for non-production. Do not relax the registry or validator.
- Baseline assertions discard Outcome/Reason. Retained history lacks exact runtime
  causes, so the above are static deterministic contradictions, not recovered
  exception transcripts. Preserve result/Outcome/Reason in future failure messages.
- Proposed coherent fixture-only continuation: correct these baseline inputs and
  production fixture profile selection, retain diagnostic results, then one original
  4+7+6 dual-graph wrapper and stable-PASS-only independent review. No product repair
  expansion, live recovery, release or rerun has occurred. Next actor User/Planner.

## Attempt 4 Coherent Fixture Correction Authorized - 2026-10-09

- User authorized the proposed unified fixture repair and original-range validation.
  Preserve Attempts1/2/3 and their source/evidence handoffs without overwrite.
- Scope: change Cancelled.asset/Faulted.asset to identity-only .cs fixture paths;
  select the existing registered production execution profile for production
  ProductionFixture paths while retaining CreatePoc on non-production paths;
  retain baseline results and include Outcome/Reason in assertion diagnostics.
  Files: FullRebuildMetaCoverageContractTests.cs, FastRouteIntegrationContractTests.cs
  and task/result evidence only. Preserve production repair/validators/assertions.
- Check all directly affected generated baselines statically before the run; no
  production/test guard relaxation or alternate profile registration. One unique
  Attempt4 wrapper, same selector4+7+6 and dual graphs, hard600s, first-failure stop.
  Static routine corrections within the named fixture scope are authorized.
- Stable full PASS and writer release automatically admit independent original
  findings/immediate-regression review. No real state/release/replay/Unity/MCP/Git
  operation is included. Parent waits; no concurrent source writer or live test.

## Coder Result - Attempt 4 existing meta binding stop - 2026-10-09

- Functional verdict: `FAIL`. Evidence status: `COMPLETE`. Verifier admission:
  `DENIED`. The sole Coder writer is released. Attempts1/2/3 and their evidence
  remain immutable. No retry, post-failure correction, commit, stage, push,
  Unity/MCP, live FixtureProject/Library, runtime queue, distribution or external
  process control occurred.
- The authorized fixture corrections changed only
  `FullRebuildMetaCoverageContractTests.cs` and
  `FastRouteIntegrationContractTests.cs`: completion cancellation and writer-fault
  now use identity-only `.cs` paths; production fixture paths observe the existing
  registered execution profile while non-production paths retain `CreatePoc`; the
  three affected baseline failures now preserve `Outcome/Reason`. Production
  implementation, validators, semantic assertions, selector and queue behavior were
  unchanged.
- Sole command: `./Run-Contract-Tests.ps1 -Selector
  focused-incremental-completion -RunId
  task074-incremental-completion-20261009-04 -HardTimeoutSeconds 600`.
  Harness and Production locked real-reference graphs both built with zero
  warnings/errors and passed all five declared output-provenance checks.
- Primary fixtures passed `4/4`, including both delayed deletions, the combined
  cancellation/writer-fault boundary and the actual Service diagnostic path.
  Existing production meta coverage returned `4/7`; the first three fixtures all
  failed while reading the shared configuration with
  `external_configuration_binding_invalid: External project configuration has an
  invalid v2 binding contract.` The remaining four meta fixtures passed. The sole
  adjacent import queue is `0/6 executed` because the selector stopped after meta.
- Read-only source context after the formal stop identifies the shared
  `PrepareV2Configuration` helper as still constructing the formal configuration
  without `CaptureEnabled`, `InstanceRuleVersion` or `SettingsHash`, using the
  non-binding `ComputeInstanceId` path. This is a fixture contradiction and not a
  product regression; no correction or retry followed.
- Stable validation source SHA-256:
  `45951a4b131a1f1a69d8f65bf4c2d72a94a740ace35f252eee9f54e863135d5c`.
  Changed validation sources: `FullRebuildMetaCoverageContractTests.cs`, SHA-256
  `157628d065ca4355e048cbfd52dfac3fa458138ef96a2bcc139fee52eb3324bd`,
  and `FastRouteIntegrationContractTests.cs`, SHA-256
  `b3f8b4badb9a431f63097ebe12c17d72b4d65e80bd011f153914cfb1123ac2e0`.
  All production repair and wrapper hashes remained equal to Attempt3.
- Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/
  task074-incremental-completion-20261009-04/result.json`, SHA-256
  `1f91418a650b7b1b601e8c524c960d3e7c4c25b4f11883788ad194f2ae1334ea`.
  Wrapper status `failure`; elapsed `47236ms`; cleanup `removed`; cleanup error
  `none`; generated run root removed. All ten protected lock digests remained equal
  to Attempt3 before and after execution.
- Preflight inventory:
  `.codex-artifacts/task074-incremental-completion-20261008/
  attempt4-preflight.md`, SHA-256
  `a353ab46efe76b47216f2995021a382993d0de3f55ec66f36b08f1693005f04b`.
  New bounded handoff:
  `.codex-artifacts/task074-incremental-completion-20261008/
  attempt4-coder-handoff.md`.
- Primary `4/4` is focused generated evidence for the repaired completion and
  diagnostic contracts. It does not prove the unrun queue group, live activation,
  retained-observation recovery, deployment, Full Rebuild, performance or release
  acceptance. The original timing-source bug remains source-level confirmed; no
  exact historical exception proof is claimed. The stale `active_generation` issue
  remains deferred.
- Next actor: User/Planner. Decide disposition of the shared meta fixture binding
  helper. Attempt4 is exhausted and this snapshot does not admit the independent
  Verifier.

## Planner Same-scope Fixture Continuation - 2026-10-09

- Attempt4 retained immutable FAIL: new primary4/4, existing meta4/7, queue NOT RUN.
  Coder stopped and released writer. The remaining failures share the already
  diagnosed formal fixture configuration omission; no production finding emerged.
- User has authorized the whole repair and unified fixture preparation/validation,
  and previously allowed Planner to directly approve routine same-scope repairs.
  Apply that standing authorization to this necessary shared-helper correction;
  avoid another confirmation for the same generated binding construction.
- Scope only PrepareV2Configuration in FullRebuildMetaCoverageContractTests.cs:
  reuse authoritative settings bytes/parse and formal v2 fields, without changing
  validators, production code, assertions or the4+7+6 selector. Verify all directly
  participating fixture configuration constructors statically before the new run.
- Preserve Attempt4 logs/handoff. One fresh bounded wrapper HardTimeoutSeconds600,
  same dual graphs and suite; stop on a new behavioral/ownership/publication
  failure or scope conflict. No changes to real state, release, cleanup/replay or
  external systems. Stable complete PASS triggers independent read-only review.

## Coder Result - Attempt 5 stable fixture closure - 2026-10-09

- Functional verdict: `PASS`. Evidence status: `COMPLETE`. Verifier admission:
  `ADMITTED`. Writer released; no stage, commit or push occurred.
- The only source correction was `PrepareV2Configuration` in
  `FullRebuildMetaCoverageContractTests.cs`. It now materializes authoritative
  default adoption settings, parses those exact bytes against the generated project
  root, and constructs the formal v2 configuration from the parsed binding identity,
  roots, excludes and settings hash. It supplies `CaptureEnabled`,
  `InstanceRuleVersion` and `SettingsHash`; the stale non-binding
  `ComputeInstanceId` path was removed from this helper.
- Static constructor audit found no equivalent stale setup in the selected surface:
  primary `4` and the remaining meta fixtures use the already-correct
  `GeneratedV2Project`; adjacent queue `6` uses the already-correct `NewPaths`.
  Production implementation, validators, assertions, selector and queue semantics
  were unchanged.
- Exactly one wrapper invocation ran:
  `./Run-Contract-Tests.ps1 -Selector focused-incremental-completion -RunId
  task074-incremental-completion-20261009-05 -HardTimeoutSeconds 600`.
  Both Harness and Production graphs passed with `0 warnings / 0 errors` and all
  five outputs passing provenance in each graph. Primary passed `4/4`, existing
  production meta coverage passed `7/7`, and adjacent import queue passed `6/6`.
- Canonical result status is `success`, elapsed `49687ms`, original error `none`,
  cleanup `removed`, cleanup error `none`; the generated run root is absent.
  Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/
  task074-incremental-completion-20261009-05/result.json`, SHA-256
  `6fe6cda001c25286aaa8844b4ef9901631051aa613792c2b9f980c450ab62fa0`.
- Stable validation source SHA-256:
  `bb0b21cd430a8dcff72a8a0b25dfc2b397cbc9d8296d6878b7fb53a3c0f38102`.
  Corrected fixture source SHA-256:
  `c26b84e7cee57d94923d1beaed90f5d5181f46d4d6c160c44f439e0cb87b6d99`.
  All ten protected lock digests remained equal to Attempt4 before and after the
  run. Attempts1-4 evidence and handoffs remain immutable.
- Preflight:
  `.codex-artifacts/task074-incremental-completion-20261008/
  attempt5-preflight.md`, SHA-256
  `a3f72b666033f91f580da1922199fc43b6ea3c21548e3ddfdcff5f270cccdd7b`.
  New handoff:
  `.codex-artifacts/task074-incremental-completion-20261008/
  attempt5-coder-handoff.md`.
- This is focused generated dual-graph evidence for `primary4 + meta7 + queue6`.
  It is not Unity, live activation, retained-observation recovery, deployment,
  Full Rebuild, performance or release acceptance. The original timing bug remains
  source-level confirmed, not exact historical exception proof. The stale
  `active_generation` presentation issue remains deferred.
- Next actor: independent Verifier. Review the frozen Attempt5 snapshot against the
  original findings and immediate regressions only; do not expand into a new audit.

## Independent Finding Recheck - 2026-10-09

- Verifier returned PASS/COMPLETE, no BLOCKER or FOLLOW-UP in frozen scope;
  original findings and immediate regressions CLOSED. No files edited or commands
  rerun. Review elapsed574.963s: exceeds300s target, below600s hard stop; record
  orchestration warning, not product performance evidence. Current review ended.
- Independently matched source bb0b21cd430a8dcff72a8a0b25dfc2b397cbc9d8296d6878b7fb53a3c0f38102,
  handoff431006b55933afd355c640d6b04ae9dd58755b5253a5a3fde2b7828fb246a261,
  evidence6fe6cda001c25286aaa8844b4ef9901631051aa613792c2b9f980c450ab62fa0,
  and all10 locks. Stable receipt success,4/4+7/7+6/6,49,687ms,cleanup removed/none.
- Writer-owned terminal waits for all preceding queued operations, while the old
  explicit count API still strictly rejects candidate_catalog_count_mismatch.
  Production deletion cases run through real sink; cancellation/writer fault keep
  prior generation and pending observation without publishing or acknowledging.
- Actual Service drain path retains bounded initiating cause and observation/job
  context, with independently labelled cleanup failure. Subsequent heartbeat does
  not erase diagnostics; unavailable prevents further sink calls. Fixtures confirm
  no hidden retries and Harness-only seams retain compilation guards. Production
  generated fixture uses registered production execution profile.
- Evidence limitation: build logs were cleaned by wrapper; independent review
  accepts the dual-graph0-warning/error and each5-output provenance statements
  from stable handoff plus enforced wrapper checks, not new log revalidation.
  No Unity/installed-runtime/live-resource/Full Rebuild/performance/release claim.
  Deferred stale active_generation presentation remains outside this review.
- Planner accepts source/generated closure, marks TASK-074 DONE within that scope.
  Attempts1-4 and live C1r deletion failure stay immutable. No Git staging/commit/
  push, distribution, install, Service restart or pending observation replay.
- Next actor User/Planner: align new local release/Fixture installation and retained
  observation4 recovery, followed by actual deletion/query and owned-cleanup proof.
