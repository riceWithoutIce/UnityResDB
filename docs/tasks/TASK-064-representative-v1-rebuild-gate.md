# TASK-064: Representative Full Rebuild v1 gate

## Status

DONE

- Parent: `TASK-058-full-rebuild-v1-closure`
- Inputs: `TASK-033` Stage A, `TASK-056` deadline result, `TASK-062` source
  closure, and accepted `TASK-063` Fixture result.
- Active actor: `User/Planner`
- Active writer: `none`
- Coder/Verifier profile: `resdb.coder.deep` / `resdb.verifier.deep`
- Dispatch status: `stage_c_failed_closed_no_rerun`

## Objective

Reach one bounded, real representative-project Full Rebuild v1 verdict for the
reviewed `Assets` scope with `**/AIWork/**` excluded. The product target is
query-ready publication within 600 seconds. This task must separate functional
correctness, performance, and evidence completeness; a Fixture pass is not a
representative performance pass.

## Agreed Product Boundary

- `full_rebuild_coverage_v1` is the authority. Code and opaque sources use
  identity-only evidence; ordinary Unity YAML is parsed; positively classified
  large Unity YAML is identity-present but parsing is deferred in this version.
  Do not silently run v4, relabel deferred edges as complete, or weaken source
  epoch, validation, publication, query, or cleanup checks.
- The existing complete-lock Representative Dataset capture is not a required
  precondition for this first v1 trial. TASK-056 consumed one authorized
  attempt and cancelled at its 3,600-second deadline without publishing a new
  Dataset. Do not retry it under this card or adopt a partial capture.
- A source-free estimate from the existing immutable Dataset may support a
  risk decision, but it does not prove live source equality or authorize a
  rebuild by itself. Missing or stale calibration is explicit uncertainty,
  never a fabricated `<=600s` guarantee. User authorization remains required.
- The performance pass line is `<=600s`. The operational cancel-request line
  is 750 seconds. A successful publication after 600 seconds is functionally
  assessed but performance `FAIL`; a cancelled or incomplete run is not a
  functional or performance pass. Cancellation convergence time is separate.

## Stage A: v1 advisory admission

- Review and version the existing projection contract/consumer boundary so
  it reflects the enabled v1 route set (`identity_only`, `ordinary_yaml`,
  `deferred_large_yaml`) instead of requiring `large_yaml_v4` prefix admission
  and a new complete-content Dataset capture for this run. Preserve the old
  strict projection artifacts and their meanings for historical consumers.
- Use only a bounded source-free read of the already published Dataset
  Manifest/records and generated calibration evidence. Do not reopen private
  source or `.meta` content to construct the estimate. Record scope/settings/
  source-snapshot binding, route-size counts, assumptions, uncertainty, and a
  conservative risk band. Mark unsupported or changed distributions unknown.
- The report is advisory, not `eligible_for_user_authorization=true` under
  the old strict contract. It must never imply a current-project content lock
  or exact route proof. Actual Worker admission and publication remain the
  correctness authority.
- Coder performs focused generated contract verification only. A stable
  snapshot then receives one read-only frozen Verifier review. This stage
  requires separate User authorization before code or contract edits.

## Stage B: Runtime and live admission

- The representative project's last recorded side-by-side Runtime publish
  predates TASK-062. With the target Unity closed, and only after separate
  User authorization, use the supported project-local side-by-side publisher
  for the reviewed current source. Retain prior releases and protected state.
- After User reopens the exact target project, verify the Editor session,
  canonical project/configuration/scope, selected immutable Runtime and
  managed `unity_resdb` launcher binding. Require no foreign request/claim,
  conflicting staging, occupied owner/lease or active Worker; check resource
  headroom and Console Error baseline. A separate legacy `resdb-mcp` entry is
  not the production `unity_resdb` bridge and is not a hard gate by itself.
- Before the first index, `Waiting for first full index`, a stopped Service,
  and `resdb_status` returning `query_unavailable` are admissible only when
  there is no active complete generation or pending eligible work. Neither
  state proves query readiness. The live Service/Worker executable and Query
  Manager can be bound to the selected release only after the explicit index
  request starts them. Unity/MCP version strings alone are advisory.
- Before Stage C, prove that the exact target Project Control window is
  reachable, the first-run `First Full Index` control is available and maps to
  `FastFullRebuild`, and the supported `Cancel` control is visible. `Cancel`
  need not be actionable before a request exists; confirm that it becomes
  actionable after the run starts. Prepare a reliable monotonic timing anchor.
  Do not substitute a raw control-file write or process kill. If the window,
  control mapping or timing anchor is unavailable, stop before the index click.

## Stage C: one user-authorized run

- User separately authorizes exactly one Project Control first-run `First Full
  Index` click, which dispatches the v1 `FastFullRebuild` command (the control
  is labelled `Full Rebuild` after a first full index exists). After a fresh,
  bounded pre-click state check, User performs the single UI click in the exact
  target Unity window and starts a local stopwatch at the click. User reports
  the click time and any cancellation time; Planner binds the resulting command
  identity and durable command-created timestamp when available, then verifies
  launched Service/Worker identities and the actionable `Cancel` control
  against the selected Runtime. Report user-observed click-to-query-ready and
  Service/Worker timing separately. Do not substitute command creation time
  for a precise UI-click timestamp; if user timing evidence is insufficient,
  mark click-to-query-ready performance evidence inconclusive. If the click
  outcome is uncertain, do not click again. No
  command/API substitute, legacy Snapshot Build, retry, or unrelated
  Unity/MCP reconfiguration is allowed.
- User maintains a single local deadline timer, not recurring status polling.
  At 750 seconds (12 minutes 30 seconds) after the UI click, if accepted
  query-ready publication has not been established, User clicks the supported
  Project Control `Cancel` once and reports the time. Planner may remind User
  but cannot enforce the deadline if User is unavailable. Do not force-stop
  Unity, Service, or Worker. Record the cancellation request and its separately
  bounded terminal convergence. If UI control is lost, report the safety
  limitation immediately rather than forging a request or claiming the
  deadline was enforced.
- At most one bounded evidence read after User-confirmed completion or at the
  deadline. Preserve first errors and partial telemetry; no automatic rerun.

## Stage D: result and independent review

- Bind exact command/job/launch/request/result/lifecycle/receipt/generation/
  ack identities and hashes; verify source epoch, enabled v1 coverage,
  generation publication, SQLite integrity with compatible Runtime SQLite,
  fresh Search/Get/Dependencies/References semantics, Console Error delta,
  request/claim/staging cleanup, and any bounded direct automatic successor.
- Record command-to-query-ready wall time, Service and Worker phase totals,
  peak Worker memory, route/record counts, and the largest measured cost.
  Service process uptime and overlapping operation metrics are not build
  duration. Query behavior affected by deferred large YAML must be labelled
  incomplete with the exact policy reason, not treated as a graph error.
- Verifier reviews one stable result read-only. Functional `PASS` and
  performance `PASS` are separate. `<=600s` is the performance pass line;
  `600s..750s` is a performance failure even if publication succeeds; an
  incomplete/cancelled attempt remains `INCONCLUSIVE` for functional closure.
  Findings return to User/Planner for one disposition, not an automatic patch.

## Constraints

- Target project location and private paths stay out of tracked task text;
  keep the user-provided project binding in local operational evidence only.
- No representative resource read, Runtime publish, Unity launch, MCP action,
  Full Rebuild, cancel request, full regression, commit, or push is authorized
  by creation of this card. Each operational stage has its own User gate.
- Preserve the old published Dataset and all prior Runtime generations.
  Never reset unrelated dirty or local project state. Do not query AIServer
  Memory/Wiki unless explicitly requested.

## Next

- Actor: `User/Planner`
- Action: retain the failed representative v1 attempt as closed evidence;
  advance the separately versioned v2 meta-coverage design through one
  implementation and frozen verification gate before considering another run.
- Gate: TASK-064 does not authorize a second click, Runtime deployment, or
  another representative-project Full Rebuild.
- Dispatch status: `stage_c_failed_closed_no_rerun`.

## Stage A Coder Result - 2026-09-28

- Status: `COMPLETE` for the authorized Stage A design, implementation, and
  focused generated-contract verification. This result does not authorize or
  claim Stage B, a representative-project execution, or a current live-content
  lock.
- Source binding: branch `codex/resdb-development`, HEAD
  `9459ce254fcfcb411d09081937ac21daeee2f1e7`, staging count `0`. Validation
  source snapshot SHA-256:
  `b9884e37145381d86b7ed7b44ad823a56d00d1b7b833de6ef3e2fcc0cde231e8`.
  Existing protected local package/settings/bootstrap changes remained
  unstaged and were not restored, cleaned, or read as Dataset input.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeV1RebuildAdvisory.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeV1RebuildAdvisoryContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `docs/contracts/rebuild-projection-gate-v1.md`
  - this append-only task Result.
- Contract/implementation: added the parallel
  `resdb-representative-v1-rebuild-advisory-v1` report without changing the
  existing strict projection input, route evidence, report schemas, or their
  historical v4 meanings. The adapter reuses the existing immutable Dataset
  receipt/Manifest/canonical JSONL/order/digest/aggregate validation and opens
  no project source or `.meta` file. It aggregates only sanitized
  Provider/coverage and route-size counts.
- Route and coverage assertions: complete indexed coverage maps exactly once
  to `identity_only`, `ordinary_yaml`, or `deferred_large_yaml`; the focused
  fixture asserted `1/1/1` records respectively, `3` indexed records and `3`
  explicit excluded records. No `large_yaml_v4` route or prefix admission is
  required by this advisory. Deferred Scene/Prefab YAML is selected from the
  immutable record classification, locked length, extension and effective v1
  threshold. Worker routing, Source Epoch, validation, publication, query
  incompleteness and cleanup code paths were not modified.
- Binding and risk semantics: reports bind capture receipt, Manifest, records,
  scope, immutable Dataset snapshot, settings, effective profile, tool source
  snapshot, coverage policy, Provider mapping and optional validated
  calibration report. Reports always state `advisory_only` and never claim
  current-project content equality or old strict
  `eligible_for_user_authorization`. Exact calibrated distributions receive a
  conservative `low`, `elevated`, or `high` risk band with 50% contingency;
  missing calibration or an unsupported route/size distribution yields
  `unknown` with no fabricated upper bound. Distribution staleness and missing
  live equality remain explicit uncertainty in every report.
- Validation command (single bounded chain):
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-representative-v1-advisory -RunId task064-stagea-attempt1 -HardTimeoutSeconds 600`
  -> exit `0`. Locked restore ran once; lock drift checks passed. Serial
  Release/win-x64 `--no-restore` build ran once with `0` warnings and `0`
  errors. The focused selector ran once and passed `5/5` fixtures. Runner
  evidence status was `success`, elapsed `22,704 ms`, retained tail
  `Focused representative v1 advisory fixtures: 5/5`.
- Focused cases covered canonical source-free output and strict round-trip;
  three-route and excluded coverage; absence of v4 prefix evidence; a numeric
  conservative risk band for a fully calibrated distribution; explicit
  `unknown` for missing calibration; records digest drift, unknown JSON fields,
  output ownership and failure cleanup. Runner AST, `git diff --check`, path
  allowlist and generic disclosure checks passed.
- Cleanup: validation run root was removed (`cleanup_outcome=removed`); its
  bounded evidence remains under the validation evidence root. No source,
  `.meta`, Dataset payload, logical path, GUID, machine identity or private
  project path was copied into tracked output. Original error: `none`.
- Evidence limitation: no private representative Dataset path or calibration
  artifact binding was supplied to Coder, so the newly implemented adapter was
  verified with generated immutable Dataset fixtures only. No project-specific
  route counts or risk band are claimed by this Result; consuming the existing
  private immutable Dataset remains a separately bound source-free operation.
- NOT RUN: representative source or `.meta` reads, private Dataset execution,
  Runtime publication, Unity/MCP, Service/Worker, Index, Full Rebuild, Dataset
  capture, query, full regression, Stage B/C/D, AIServer Memory/Wiki, Git
  stage/commit/push.
- Next handoff: `User/Planner`; action: dispatch `resdb.verifier.deep` for one
  read-only frozen Stage A review. Gate: `stage_a_focused_contract_pass`;
  dispatch status: `ready_for_verifier`.

## Stage A Verifier Result - 2026-09-28

- Verdict: `FAIL` for frozen Stage A implementation acceptance. Evidence
  execution itself is complete and internally consistent: branch
  `codex/resdb-development`, HEAD `9459ce254fcfcb411d09081937ac21daeee2f1e7`,
  source snapshot
  `b9884e37145381d86b7ed7b44ad823a56d00d1b7b833de6ef3e2fcc0cde231e8`,
  evidence `task064-stagea-attempt1/result.json`, focused `5/5`, original error
  `none`, cleanup `removed`, and staging empty. No P0 was found.
- `[P1] Calibration compatibility is not enforced.`
  `RepresentativeV1RebuildAdvisory.CreateAndWrite` calls only
  `calibration.Validate()`, stores calibration hashes, and then evaluates its
  cells. It does not require calibration source snapshot, settings/profile/
  configuration, or route-distribution binding to match the current advisory
  input. A format-valid stale or different-source calibration can therefore
  produce `low`/`elevated`/`high` instead of the required `unknown` for changed
  or unsupported distributions. Existing assumptions disclose staleness but
  do not fail closed; focused fixtures do not cover mismatched calibration
  identity. This violates the frozen source snapshot/calibration binding and
  risk semantics.
- `[P2] Dataset snapshot digest is not self-validating on readback.`
  The producer computes `DatasetSnapshotSha256` from receipt/Manifest/records/
  scope, but report validation only checks lowercase 64-hex shape. A canonical
  report can be read with an arbitrary valid digest; no tamper fixture exists.
  This is a persistence-integrity follow-up after the P1 and does not indicate
  that the current generated producer output was wrong.
- Positive scope checks: advisory-only output and explicit no-current-lock
  semantics; source-free Dataset aggregation; identity-only/ordinary/deferred
  v1 route mapping; no v4 prefix admission; old strict projection/v4 artifacts
  preserved; production Worker, Source Epoch, publication, query and cleanup
  paths unchanged; production threshold alignment confirmed.
- NOT RUN by Verifier: private Dataset or representative source/.meta reads,
  Dataset capture, Unity/MCP, Runtime/Service/Worker/Index, Full Rebuild,
  query/device/performance/full regression, restore/build/selector rerun,
  stage/commit/push, task/evidence edits, and AIServer Memory/Wiki.
- Next actor: `User/Planner`. Next action: decide whether to authorize one
  narrow repair covering calibration identity/distribution fail-closed and,
  optionally, Dataset snapshot digest self-validation with deterministic
  fixtures. Do not dispatch Coder or authorize Stage B/C until that decision.

## Stage A Coder Result - Attempt 2 - 2026-09-28

- Status: `PARTIAL`. The authorized P1/P2 implementation and deterministic
  fixtures were added, but the single bounded focused chain stopped at its
  first selector failure. This result is not `ready_for_verifier` and does not
  authorize Stage B/C or an automatic Attempt 3.
- Source binding: branch `codex/resdb-development`, HEAD
  `9459ce254fcfcb411d09081937ac21daeee2f1e7`, staging count `0`. Validation
  source snapshot SHA-256:
  `2792b63b3ff5c301f10c6cd62eef9c9ec273559b0b4905e86ebfe77cd22a012c`.
- Attempt 2 changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeV1RebuildAdvisory.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeV1RebuildAdvisoryContractTests.cs`
  - `docs/contracts/rebuild-projection-gate-v1.md`
  - this append-only task Result.
- Implemented P1 boundary: a format-valid calibration can produce a numeric
  risk band only when its tool source snapshot, settings/effective-profile and
  activation-threshold identity, immutable receipt/Manifest/records/scope
  binding, and mapped route/size/count distribution exactly match the current
  advisory. Missing or incompatible evidence returns `unknown`, a null upper
  bound, and deterministic mismatch uncertainty without changing advisory-only
  semantics.
- Implemented P2 boundary: report validation recomputes the canonical Dataset
  snapshot SHA-256 from the persisted receipt, Manifest, records and scope
  digests. A different valid-looking lowercase 64-hex digest is rejected on
  readback. The producer and validator share the same deterministic helper.
- Focused fixtures: added source-snapshot, settings/profile, Dataset-binding
  and route/size distribution incompatibility cases plus a valid-shape Dataset
  snapshot tamper case. Existing compatible calibration uses a sanitized
  strict projection input derived from the same generated immutable Dataset.
- Single validation command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-representative-v1-advisory -RunId task064-stagea-attempt2 -HardTimeoutSeconds 600`
  -> exit `1`. Locked restore ran once and succeeded. Serial
  Release/win-x64 `--no-restore` build ran once with `0` warnings and `0`
  errors. The focused selector ran once and passed `5/6` fixtures.
- Original error: `incompatible_calibration_is_explicitly_unknown` failed
  before advisory evaluation because the distribution-mismatch fixture changed
  the strict input buckets without recomputing the old projection result;
  `RebuildProjectionReport.Validate()` rejected the internally inconsistent
  fixture with `The rebuild projection report identity or matrix accounting is
  invalid.` The failure is at the distribution-mismatch subcase; earlier
  source, configuration and Dataset mismatch subcases completed.
- Cleanup/evidence: validation run cleanup was `removed`; bounded evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task064-stagea-attempt2/result.json`.
  `git diff --check` completed without a patch error. Existing protected local
  package/settings/bootstrap state remained unstaged and was not restored,
  cleaned, or used as Dataset input.
- NOT RUN: retry, Attempt 3, other suites, private Dataset or representative
  source/`.meta` reads, Runtime publication, Unity/MCP, Service/Worker/Index,
  Full Rebuild, query/device/performance/full regression, Stage B/C/D,
  AIServer Memory/Wiki, Git stage/commit/push.
- Next handoff: `User/Planner`; action: decide whether to authorize one narrow
  fixture repair that creates a fully self-consistent strict calibration report
  for the mismatched route/size distribution, followed by one new bounded
  validation chain. Gate: `attempt_2_first_failure_preserved`; dispatch status:
  `awaiting_user_planner_decision`.

## Stage A Coder Result - Attempt 3 - 2026-09-28

- Status: `COMPLETE` for the authorized deterministic fixture repair. Attempt
  3 changed no production implementation or contract semantics and does not
  authorize Stage B/C.
- Source binding: branch `codex/resdb-development`, HEAD
  `9459ce254fcfcb411d09081937ac21daeee2f1e7`, staging count `0`. Validation
  source snapshot SHA-256:
  `71d46fbd7005b0df5c39d2a27ad24e8320663dec7592ef0e86941aba5b052ce0`.
- Attempt 3 changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeV1RebuildAdvisoryContractTests.cs`
  - this append-only task Result.
- Fixture repair: after changing the strict projection input route/size buckets
  for the distribution-mismatch case, the fixture now recomputes its projection
  from that input and the unchanged validated calibration cells. The resulting
  `RebuildProjectionReport` is internally self-consistent and reaches the v1
  advisory compatibility gate, where it deterministically produces `unknown`,
  a null upper bound, and `calibration_distribution_mismatch`. Production
  adapter behavior and Attempt 2 P1/P2 semantics were not changed.
- Single validation command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-representative-v1-advisory -RunId task064-stagea-attempt3 -HardTimeoutSeconds 600`
  -> exit `0`. Locked restore ran once and succeeded. Serial
  Release/win-x64 `--no-restore` build ran once with `0` warnings and `0`
  errors. The focused selector ran once and passed `6/6` fixtures.
- Focused closure: compatible generated calibration retains its conservative
  numeric advisory; missing calibration and source/settings-profile/Dataset/
  distribution incompatibility all remain advisory-only and yield `unknown`;
  canonical Dataset snapshot readback rejects a valid-shape mismatched digest.
- Cleanup/evidence: validation run cleanup was `removed`; bounded evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task064-stagea-attempt3/result.json`.
  Evidence status is `success`; original error is `none`. `git diff --check`
  passed before the bounded chain. Existing protected package/settings/
  bootstrap state remained unstaged and was not restored, cleaned, or read as
  Dataset input.
- NOT RUN: other suites, private Dataset or representative source/`.meta`
  reads, Runtime publication, Unity/MCP, Service/Worker/Index, Full Rebuild,
  query/device/performance/full regression, Stage B/C/D, AIServer Memory/Wiki,
  Git stage/commit/push.
- Next handoff: `User/Planner`; action: dispatch `resdb.verifier.deep` for one
  read-only finding-only review of the original Stage A P1/P2 and their adjacent
  regression. Gate: `attempt_3_focused_contract_pass`; dispatch status:
  `ready_for_verifier`.

## Stage A Verifier Result - Attempt 3 - 2026-09-28

- Verdict: `PASS_WITH_FOLLOW_UP` for the frozen Stage A P1/P2 scope; no P0,
  P1, or P2 findings remain in scope. This does not authorize Stage B/C or a
  representative-project run.
- Evidence binding: branch `codex/resdb-development`, HEAD
  `9459ce254fcfcb411d09081937ac21daeee2f1e7`, staging empty, source snapshot
  `71d46fbd7005b0df5c39d2a27ad24e8320663dec7592ef0e86941aba5b052ce0`;
  evidence `.codex-artifacts/unityresdb-validation/evidence/project-service/task064-stagea-attempt3/result.json`.
  Evidence status `success`, run id `task064-stagea-attempt3`, focused selector
  `6/6`, elapsed `22661 ms`, original error `none`, cleanup `removed`.
- P1 closure: calibration is checked before numeric evaluation and must match
  tool/source snapshot, settings/effective profile/activation threshold,
  immutable Dataset receipt/Manifest/records/scope, and mapped route/size/count
  distribution. Any mismatch returns advisory-only `unknown` with a null upper
  bound before calibration cells are consumed.
- P2 closure: report validation recomputes the canonical Dataset snapshot
  digest from persisted receipt/Manifest/records/scope and rejects a
  valid-shape but content-mismatched digest on readback.
- Adjacent regression: advisory-only/no current-project lock semantics,
  identity-only/ordinary/deferred-large-YAML v1 routes, historical strict/v4
  artifacts, source-free Dataset ownership/cleanup, and existing production
  paths remain unchanged by Attempt 3.
- NOT RUN: private Dataset or representative source/.meta reads, Dataset
  capture, Unity/MCP, Runtime/Service/Worker/Index, Full Rebuild, query/device
  or performance validation, full regression, and Git stage/commit/push.
- Next handoff: `User/Planner`; action: record Stage A acceptance and decide
  whether to authorize Stage B runtime publication/live admission. Gate:
  `stage_a_frozen_pass_with_follow_up`; dispatch status:
  `awaiting_stage_b_authorization`.

## Stage B Coder Result - Attempt 1 - 2026-09-28

- Status: `BLOCKED` during publication admission. No Runtime publication or
  live admission mutation was attempted. Stage C remains unauthorized and was
  not entered.
- Source binding: branch `codex/resdb-development`, HEAD
  `9459ce254fcfcb411d09081937ac21daeee2f1e7`, staging count `0`. Existing
  protected package/settings/bootstrap state remained unstaged and unchanged.
- Admission evidence: the only locally observable Unity Editor process was
  already running with an explicit project binding, and existing Project
  Service/query bridge processes resolved to one older immutable Runtime
  release for that same local binding. The task requires the reviewed target
  Unity to be closed before the one allowed side-by-side publication, while the
  Stage B authorization forbids Coder from forcing Unity, MCP, Service, or the
  bridge to close or reconnect. The reviewed private target binding was not
  duplicated into tracked text.
- Publication command/exit: `NOT RUN`; release id: `none`; new Runtime manifest
  digest: `NOT RUN`; active-pointer digest: `NOT RUN`; launcher
  `-ValidateOnly`: `NOT RUN`. The existing active pointer and every historical
  Runtime release were retained.
- Live binding/admission: `NOT RUN` because publication admission failed before
  a selected release existed. Scope/settings, idle single-Worker state,
  owner/lease identity, foreign request/claim/staging, resource headroom and
  Console Error baseline were not asserted. Project Control reachability and
  the supported `Cancel` control were not asserted.
- Original blocker: `stage_b_target_not_closed`. Closing or reconnecting the
  observed Unity/Service/bridge processes would exceed the explicit Stage B
  authority; publishing while they remain live would violate the frozen
  quiescent publication precondition.
- NOT RUN: Runtime restore/publish/install/activation/ValidateOnly, manifest or
  pointer readback, Unity/MCP actions, Service/bridge restart, Dataset or
  representative source/`.meta` reads, Index, Full Rebuild, Snapshot Build,
  cancellation, query execution, performance/full regression, Stage C/D,
  AIServer Memory/Wiki, Git stage/commit/push. No `Library/ResDB` evidence was
  scanned, cleaned, or modified.
- Next handoff: `User/Planner`; action: close the exact reviewed target Unity
  through the normal user-controlled workflow, confirm that its Service/query
  bridge lifecycle has quiesced, preserve the private target binding in local
  operational evidence, then explicitly authorize one new Stage B publication
  attempt. Gate: `target_unity_closed_and_binding_precise`; dispatch status:
  `awaiting_user_planner_action`.

## Stage B Planner Correction and Continuation - 2026-09-29

- The reviewed target remains the representative project, not FixtureProject.
  The prior observed Editor and ResDB Service/bridge processes belonged to
  FixtureProject; they do not establish that the representative target was
  live. Preserve Attempt 1 unchanged, but do not reuse its inferred target
  identity as admission evidence.
- User confirmed normal closure of both projects. One bounded process check
  found no Unity Editor or representative-target ResDB Service/Worker/bridge.
  A remaining FixtureProject MCP bridge is unrelated and must be preserved.
  Target-specific locks and publication ownership still require publisher
  admission; process absence alone is not a lock proof.
- Continue the existing User-authorized Stage B with one publication attempt
  for the explicitly supplied local representative-project binding. Use only
  the supported side-by-side publisher and manifest/pointer/launcher validation;
  retain historical releases and protected state. Stop on first failure.
- No process termination, Unity launch, MCP reconnect, Dataset/source read,
  Index, Full Rebuild, Git commit or push is authorized by this continuation.
  After publication, return to User/Planner for normal target reopening and
  later live admission. Stage C remains unauthorized.

## Stage B Coder Result - Attempt 2 - 2026-09-29

- Status: `COMPLETE` for the authorized side-by-side Runtime publication and
  read-only release validation. This result does not claim live admission and
  does not authorize Stage C.
- Source binding: branch `codex/resdb-development`, HEAD
  `9459ce254fcfcb411d09081937ac21daeee2f1e7`, staging count `0`. The precise
  representative target identity was supplied in private operational
  dispatch; its absolute path is intentionally absent from tracked task text.
  The observed FixtureProject bridge remained untouched and was not used as a
  target or publication blocker.
- Admission: the supplied target root existed, had the required Unity project
  shape, no target Unity/ResDB process was present, and its existing active
  pointer and immutable release root were readable. No target control/lease
  artifact indicated a conflicting owner. The supported publisher was then
  invoked exactly once with the supplied target root; no process was stopped or
  reconnected and no FixtureProject output was targeted.
- Publication command/exit: one supported publisher invocation, equivalent to
  `pwsh -NoLogo -NoProfile -NonInteractive -File <repo>/Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ProjectRoot <reviewed-target-project-root>`
  -> exit `0`. Publisher restore/build, Verify-Distribution, native SQLite
  identity check and project-local activation all completed successfully.
- New immutable release: `releases/20260929T062752464Z-a7223a3c1c1e/win-x64`.
  Active pointer manifest entry count: `245`. Active pointer SHA-256:
  `68018d5cf1cd82e3ec46384b903e9a57e3ceeb31bebb862c055ff974d4014029`.
  Runtime manifest SHA-256:
  `fffffe86b0b6cd74b886544be36b97d07c1decf1a33a11b8537c1ee4200baa2d`;
  the pointer-declared manifest digest matched exactly. Historical releases
  were retained.
- Launcher validation: selected project-local launcher `-ValidateOnly` was run
  once against the reviewed target and returned exit `0`, resolving the new
  `UnityResDB.Sidecar.exe` without starting Unity, Service or MCP.
- Live binding/admission: `NOT RUN` by contract. The target must be normally
  reopened by User before checking live Unity, Project Service and query bridge
  Runtime identity, scope/settings, idle single-Worker admission, owner/lease,
  foreign request/claim/staging, resource headroom and Console Error baseline.
  Project Control reachability and the supported `Cancel` control were also not
  asserted. Stage C remains unauthorized.
- Original error: `none`. No Dataset, Assets, `.meta`, Index, Full Rebuild or
  performance operation was performed. Existing protected local state remained
  untouched; no repository file was staged, committed or pushed.
- NOT RUN: target live reopening, Unity/MCP actions, Service/query bridge
  restart or reconnect, Project Control inspection, Full Rebuild/Snapshot Build,
  cancellation, Dataset capture, source reads, full regression, Stage C/D,
  AIServer Memory/Wiki, Git stage/commit/push.
- Next handoff: `User/Planner`; action: normally reopen the precise reviewed
  target, then dispatch one read-only live-admission check against this exact
  release. Gate: `runtime_publication_validateonly_passed_target_reopen_required`;
  dispatch status: `awaiting_target_reopen`.

## Stage B Live Admission Result - Attempt 3 - 2026-09-29

- Status: `BLOCKED` on the first live Runtime identity mismatch. The target was
  normally reopened by User and the read-only check did not trigger, restart,
  reconnect, or terminate any process. Stage C remains unauthorized.
- Source/runtime binding: branch `codex/resdb-development`, HEAD
  `9459ce254fcfcb411d09081937ac21daeee2f1e7`, staging count `0`; selected release
  remained `releases/20260929T062752464Z-a7223a3c1c1e/win-x64`. The precise
  target location remains only in private operational evidence.
- Positive identity evidence: the live Editor command binding, canonical
  `resdb-editor-session-v1`, project configuration, and stopped Service owner
  agreed on one project/instance identity. The configured v1 production scope
  remained `Assets` with `**/AIWork/**` excluded. The Editor session was open
  and its recorded process identity was live.
- Blocking identity evidence: the production Project Service owner was
  `stopped` with no matching live owner process. The only target-local running
  query bridge was a legacy project-local executable using a separate legacy
  configuration; its executable did not resolve beneath the selected immutable
  Runtime release. Its configured scan scope also differed from the canonical
  v1 production scope. Therefore live Unity, Service, and query bridge identity
  could not be bound to the newly selected release.
- Admission disposition: fail closed as
  `live_runtime_bridge_identity_mismatch`. No automatic configuration repair,
  launcher substitution, Service start, MCP reconnect, or process termination
  was attempted. The unrelated FixtureProject bridges and external CodeDB
  processes were preserved.
- Resource observation before the stop: the target volume retained more than
  100 GiB free and the Editor process was responsive. These facts do not
  override the Runtime identity blocker and do not establish complete resource
  admission.
- NOT RUN after the first blocker: idle single-Worker proof, foreign request/
  claim/staging inspection, complete owner/lease admission, Console Error
  baseline, Project Control window/Cancel-control reachability, Index, Full
  Rebuild, Snapshot Build, query calls, cancellation, performance measurement,
  Stage C/D, Unity/MCP action, Runtime republish, Git stage/commit/push.
- Original error: no command exception; the semantic blocker is the observed
  legacy bridge/new active Runtime mismatch with Service stopped. Existing
  protected local state and historical Runtime releases remained unchanged.
- Next handoff: `User/Planner`; action: decide the supported user-controlled
  activation path that makes the target's Project Service and query bridge
  launch from the selected immutable release. Do not authorize Stage C until a
  subsequent read-only check binds all live components and Project Control
  safety controls. Gate: `live_components_resolve_selected_release`;
  dispatch status: `awaiting_user_planner_decision`.

## Stage B MCP Registration Probe - 2026-09-29

- User repaired and validated the project-level `unity_resdb` registration,
  then restarted Codex. The current registration is a managed MCP block with
  the project-local `Start-UnityResDBMcp.ps1` launcher and the five read-only
  ResDB tools. The separate legacy `resdb-mcp` registration was not changed.
- One read-only `unity_resdb.resdb_status` call reached the tool and returned
  `query_unavailable: The project Query Manager is unavailable`, not a
  transport/load error. The selected active pointer still names the immutable
  Stage B release `20260929T062752464Z-a7223a3c1c1e` and its recorded manifest
  digest. No lasting target ResDB bridge process was observed in the bounded
  process snapshot, so this probe does not independently prove a live bridge
  executable identity or query readiness.
- The Project Control MCP panel showed Runtime `Validated`, registration
  `Repair required` and Service `Waiting for first full index` before the
  user's repair. The stopped Service is consistent with the pre-first-index
  lifecycle; it is not by itself a Runtime publication failure.
- NOT RUN: query calls, Index/Full Rebuild, Service start, MCP reconnect/retry,
  source or Dataset reads, Console baseline, Project Control Cancel inspection,
  performance validation, Git stage/commit/push. Stage C remains unauthorized.
- Next handoff: `User/Planner`; action: align the pre-first-index Stage B
  acceptance boundary before further live admission. Gate:
  `managed_mcp_loaded_query_manager_not_yet_available`; dispatch status:
  `awaiting_user_planner_decision`.

## Stage B Planner Admission Decision - 2026-09-29

- User accepted a pre-first-index Stage B gate. The earlier Attempt 3
  `BLOCKED` and MCP probe remain immutable history; neither is rewritten as a
  pass. Its legacy `resdb-mcp` process is a separate registration, not the
  managed `unity_resdb` bridge selected by this task.
- The pre-run hard gate is project/configuration/Runtime/launcher identity,
  clean ownership and request state, resource and Console baselines, and
  reachable Project Control with a visible supported cancellation control.
  The first-run button is `First Full Index` and dispatches `FastFullRebuild`.
- Service stopped with `Waiting for first full index` and MCP
  `query_unavailable` are admissible only with no active complete generation
  or pending eligible work. The actual Service/Worker executable binding,
  actionable `Cancel`, query readiness and publication remain post-click
  evidence, not fabricated preconditions.
- This decision authorizes only the remaining read-only Stage B checks.
  It does not authorize the index click, source/Dataset reads, process
  termination, Runtime republish, configuration edits, Git commit or push.

## Stage B Read-Only Admission - 2026-09-29

- Status: `PARTIAL`, not a Stage B PASS or Stage C authorization. The exact
  target Unity MCP reported one `Client` instance bound to the reviewed
  project. Editor state was idle, not compiling or refreshing, and the
  `Unity ResDB` Project Control window was open.
- Canonical control configuration and live Editor session agreed on project,
  instance, package and configuration identity. Scope remained `Assets` with
  `**/AIWork/**` excluded. The selected immutable Runtime and managed
  `unity_resdb` launcher were already validated by the Stage B publication
  and registration probe; this check did not republish or reconnect them.
- No active generation existed. Request and claim directories contained zero
  entries; Worker staging contained zero entries. No target Service or Worker
  process was observed. The persisted owner was `stopped`, and bounded
  exclusive-read probes found the Service, Worker-launch and Worker locks
  unoccupied. Nine historical manifest-job directories were retained and not
  cleaned; no current claim selected any of them.
- The persisted Project Service status was an old cancelled-run snapshot,
  including `paused=true` and `dirty=true`; its timestamp preceded this Editor
  session. Those fields were not treated as current live admission state.
  The new coordinator initializes unpaused, but its post-start state remains
  unobserved until an explicitly authorized index request.
- One Unity MCP Console Error read returned `0` entries. At observation time,
  free physical memory was about `13.32 GiB`, target-volume free space about
  `117.2 GiB`, and Unity working set about `4.22 GiB`. These are pre-run
  observations, not a memory or performance guarantee. The active production
  profile binding named `development_validation` version `1`.
- The target Project Control window was visible to Unity MCP and Windows UI
  Automation, but the IMGUI controls were not exposed as accessibility
  elements. Two Windows window-capture attempts timed out. Therefore the
  Index-tab `First Full Index` and `Cancel` controls were not visually proven,
  and Planner's ability to perform a timed UI click was not established.
- NOT RUN: Index/Full Rebuild, Service/Worker launch, source/Dataset reads,
  status/query retry, Runtime republish, process termination, control-file
  write, Console clear, performance validation, Git stage/commit/push.
- Next handoff: `User/Planner`; action: provide one current screenshot of the
  exact Project Control Index tab and decide the supported click/timing actor
  if direct Windows capture remains unavailable. Gate:
  `project_control_index_ui_and_timing_actor`; dispatch status:
  `awaiting_user_index_tab_evidence`.

## Stage B Index UI Evidence - 2026-09-29

- User supplied a current Project Control Index-tab screenshot after the
  read-only admission check. It shows configuration `Initialized`, Service
  `stopped`, active generation `None`, and no index, run-control or cancel
  request. `First Full Index` is available; `Cancel` is visible but disabled
  before a request. The control's source maps the first-run button to
  `FastFullRebuild`; post-request enablement remains unobserved.
- The screenshot closes the Index-tab visibility gap only. The displayed
  `Resume` state is not accepted as current live Service evidence because the
  persisted status is an older cancelled-run snapshot. No button was clicked
  by Planner or User as part of this evidence handoff.
- Direct Windows screenshot capture remained unavailable, so Planner's
  ability to perform the single UI click, acquire a monotonic click timestamp
  and use the same visible `Cancel` control at the 750-second deadline is not
  established. Stage B remains `PARTIAL`; Stage C is not authorized.
- Next handoff: `User/Planner`; action: decide whether to restore reliable
  Planner UI control or explicitly revise the user-operated click/timing and
  cancellation evidence contract. Gate: `single_ui_click_and_deadline_actor`;
  dispatch status: `awaiting_click_timing_decision`.

## Stage B Planner Operator Decision - 2026-09-29

- User elected to operate both supported Project Control controls. User will
  click `First Full Index` once only after separate Stage C authorization and
  fresh bounded pre-click admission, start a local stopwatch at that click,
  and click `Cancel` once at 750 seconds if accepted query-ready publication
  has not been established. User will report the click and cancellation times.
- Planner may remind User of the deadline and will bind subsequent command,
  Service and Worker evidence, but cannot enforce cancellation if User is
  unavailable. No raw control-file/API substitute or process kill is allowed.
  Command-created time is not a precise substitute for the UI-click time;
  insufficient user timing evidence makes click-to-query-ready performance
  inconclusive.
- The prior Index UI evidence and Stage B `PARTIAL` result remain unchanged.
  This actor decision does not authorize Stage C, click either control, start
  a timer, launch Index, or read representative resource content now.
- Next handoff: `User/Planner`; action: separately authorize Stage C, then
  refresh bounded pre-click admission before the single User-operated run.
  Gate: `explicit_stage_c_authorization_and_fresh_pre_click_admission`;
  dispatch status: `awaiting_separate_stage_c_authorization`.

## Stage C Pre-Click Admission - 2026-09-29

- User explicitly authorized Stage C. This entry records only the fresh
  read-only pre-click check; no Index or Cancel control was clicked.
- The only connected Unity MCP instance identified the reviewed representative
  project. Editor activity was idle, compilation/refresh/tests were inactive,
  and the Project Control window was open. Console Error returned zero entries.
- The external `resdb-project-config-v1` control configuration retained roots
  `Assets` and excludes `**/AIWork/**`; the live Editor session matched its
  project, instance, package and configuration identity. The separate
  `ProjectSettings/UnityResDBSettings.json` had an empty excludes array, but
  the external command reads the control configuration; the two settings were
  not conflated.
- The selected active Runtime pointer still named the Stage B immutable
  release, and its manifest digest matched the pointer. The managed
  `unity_resdb` status remained `query_unavailable` before a first index.
  The persisted Service status was a historical stopped/cancelled snapshot,
  not a live paused-state assertion.
- Requests, claims and Worker staging were empty; Service, Worker and
  Worker-launch locks were unoccupied. No target Service/Worker process or
  active complete generation was observed. The separate legacy `resdb-mcp`
  process remained out of scope. Free physical memory was approximately
  13.32 GiB and target-volume free space approximately 117.20 GiB.
- Admission: `PASS` for one User-operated first-run click, subject to User
  confirming the same Project Control Index tab still shows `First Full Index`
  enabled and starting a local stopwatch at the click. At 750 seconds without
  confirmed accepted query-ready publication, User must click `Cancel` once.
  Planner cannot enforce that deadline if User is unavailable. Do not repeat
  an uncertain click or substitute an API/control-file/process operation.
- Next handoff: `User`; action: perform the single supported UI click and
  report its local time; retain the 750-second cancellation timer. Gate:
  `one_user_operated_first_full_index`; dispatch status:
  `awaiting_user_click`.

## Stage C Start Observation - 2026-09-29

- User reported clicking `First Full Index` once. No second click, API request,
  control-file write or process action was performed by Planner.
- A single bounded start observation found an external `index.claim.json`
  with `authority=unity_window`, `command=full_rebuild_v1`, command id
  `089b2be8-e6ad-482f-9701-76ad5f77567a`, and durable command-created time
  `2026-09-29T13:49:10Z`. The claim matched the admitted project, instance
  and configuration identities. This is not a precise UI-click timestamp.
- Service status was `running`, unpaused, with worker phase
  `validating_manifest`; active generation was still empty. Two target
  Sidecar processes started from the selected immutable Runtime release.
  No publication, query readiness or completed result was claimed.
- User's local stopwatch remains the deadline authority. If query-ready
  publication has not been confirmed at 750 seconds after the actual click,
  User must click the supported `Cancel` once and report the time. Approximate
  command-created-plus-750 is `2026-09-29T14:01:40Z` (22:01:40 local), but
  this must not replace an earlier actual-click deadline.
- Next handoff: `User`; action: report actual click time and retain the
  deadline timer; Planner will evaluate bounded completion or cancellation
  evidence after User confirmation. Dispatch status:
  `stage_c_run_in_progress`.

## Stage C Terminal Closure - 2026-09-29

- Overall TASK-064 disposition: `DONE` as a bounded evidence attempt, with
  representative Full Rebuild functional verdict `FAIL`. This is not a
  product acceptance pass or a `<=600s` performance measurement. The one
  User-operated `First Full Index` request is final for this task; no retry or
  Cancel request was needed after the terminal failure.
- The external `full_rebuild_v1` command and its `full_rebuild_coverage_v1`
  Worker result closed on the same command/job/launch identity. Command
  creation was `2026-09-29T13:49:10Z`; the terminal ack was completed at
  `2026-09-29T13:51:22Z` with disposition `failed` and error code
  `source_epoch_route_failure`. The exact UI-click time was not recorded, so
  command creation is not claimed as click-to-query-ready timing.
- The canonical `full_rebuild_result_v2` recorded `outcome=failed`,
  `reason=source_epoch_route_failure`, `published=false`, no receipt, no
  candidate status, and empty active generations before and after. The
  terminal lifecycle also recorded `failed`, one successful Worker launch,
  maximum Worker concurrency one, and no published generation. Later Service
  status was idle with worker phase failed, first full index incomplete, and
  no active generation. External request and claim directories were empty;
  the failed job's fast-staging directory was empty on read-only inspection.
- Service job timing was 131.377 s; Worker phase timing was 130.852 s. The
  Worker completed 42.117 s of manifest baseline and entered 88.687 s of
  candidate build before failure. Candidate validation and publication were
  not entered. The result recorded peak Worker working set of 514,703,360
  bytes (about 491 MiB). These are partial failure timings, not a completed
  rebuild baseline or evidence that the 600-second target was met or missed.
- The terminal result exposes only the aggregate route-failure reason, not a
  source-bound per-file cause. A subsequent historical-Dataset comparison
  identified conflicted `.meta` candidates as a plausible explanation. User
  reported repairing those files after the failed run; that new state was not
  reverified and is not used to relabel the immutable result. Historical
  missing-meta counts are likewise not asserted as current live counts.
- The separately approved [Full Rebuild v2 meta-coverage contract]
  (../contracts/fast-full-rebuild-v2.md) defines silent exclusion for absent
  `.meta` and diagnosed exclusion for proven conflict markers. It is a design
  decision only. The installed Runtime and this attempt still use the v1
  missing-meta failure rule; no v2 implementation, deployment or reacceptance
  occurred under TASK-064.
- NOT RUN after failure: second Index request, Cancel, query-readiness check,
  Source Epoch or resource re-scan, Runtime update, full regression, new
  representative performance attempt, and independent Stage D acceptance.
  Existing consumer resources and local runtime evidence were not modified
  by this closure entry.
- Next actor: `User/Planner`. Next action: authorize and track one coherent
  v2 implementation/verification task covering scanner, Source Epoch,
  publication, query completeness and user diagnostics. Only after that task
  passes may Runtime publication and a new representative run receive their
  own separate gates. Dispatch status: `awaiting_v2_implementation_task`.
