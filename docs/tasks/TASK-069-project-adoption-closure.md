# TASK-069: Formal project adoption and query-binding closure

## Status

DONE

- Parent task: `TASK-067-fixture-v2-activation`
- Design authority: [Project Binding and Admission v2](../contracts/project-binding-and-admission-v2.md).
- Related contracts: `project-identity-and-coverage.md`,
  `production-project-runtime-v1.md`, `project-query-manager-v1.md`,
  `full-rebuild-import-queue-v2.md` and `fast-full-rebuild-v2.md`.
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `source_generated_done_operational_alignment_pending`
- Coder source state: `attempt9_fixture_alignment_pass_complete_stable`.
- Frozen review: `PASS / COMPLETE`; original transition-to-capture P1 closed.
  Source/generated acceptance combines prior accepted S1-S4 boundaries with
  Attempt 9 finding-only reset/commit/normal-retention closure. Historical FAILs
  remain unchanged; live/Runtime/TASK-067 C1 acceptance is not implied.
- Policy revision: one fixed development queue may be explicitly reset on
  incompatible binding transition; old-queue preservation/migration and a
  parallel per-binding queue layout are not required. This documentation
  policy alone grants no execution. User separately authorized the bounded
  Attempt 8 source/generated repair and stable-pass finding-only review below.
- Reset revision state: `FROZEN / IMPLEMENTED / ATTEMPT8 FAILED / ATTEMPT9 PASS / RECHECK ACCEPTED`.
- Newly authorized development-reset allowance: `1/1`, designated `Attempt 8`;
  consumed by the stopped focused-dispatch failure below. First failure stopped;
  no automatic retry or review followed that attempt. Attempt 9 was separately
  authorized below. No real-project reset occurred.
- New fixture-alignment allowance: `1/1`, designated `Attempt 9`; its sole
  wrapper and bounded evidence completed `PASS / COMPLETE`. Attempt 8 is unchanged.
- Original validation allowance consumed: `2/2`; both attempts stopped during
  the Sidecar locked restore before any build or fixture dispatch.
- Newly authorized graph-isolation allowance: `1/1`, designated `Attempt 3`;
  consumed by the stopped Harness-build failure below. This was explicit new
  authorization, not a retry under the original allowance.
- Newly authorized compile-wiring allowance: `1/1`, designated `Attempt 4`;
  consumed by the stopped Harness output-provenance failure below. This
  explicitly authorized serial source/generated chain retained the same
  acceptance and independent Verifier admission boundary.
- Newly authorized collection-boundary allowance: `1/1`, designated `Attempt 5`;
  consumed by the stopped production Sidecar build failure below. Existing
  product semantics, two-graph builds, `12 + 6` acceptance and separate
  Verifier admission boundary remained unchanged.
- Newly authorized selector-boundary allowance: `1/1`, designated `Attempt 6`;
  User accepted the three build-boundary constraints and authorized their
  documentation before the existing selector correction on 2026-10-06. The
  same two-graph source/generated chain and stable-pass Verifier apply.
- Newly authorized host-lifetime allowance: `1/1`, designated `Attempt 7`;
  User accepted the bounded lifecycle attribution and one coherent repair of
  no-baseline host lifetime plus fixture early-exit diagnostics on 2026-10-06.
  Prior Attempt 6 stays `FAIL / COMPLETE`; no existing result is upgraded.
- User explicitly authorized dispatch on 2026-10-05. This covers the declared
  sole-writer Coder and subsequent stable-snapshot read-only Verifier serial
  chain, including source/generated validation within the attempt allowance
  below. It does not cover live migration, Runtime publication, Unity or a
  new index run. Coder claims the writer only after successful subagent start.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: one coherent cross-component identity/configuration,
  durable capture, startup and multi-client compatibility redesign, with
  explicit legacy preservation and failure boundaries. Use the exact registry
  model/reasoning from `session-profile-routing-v1.md`; no silent fallback.
- After authorization, one sole-writer Coder prepares the stable Result. The
  parent automatically hands an admitted stable pass to a separate read-only
  Verifier and waits for completion. No concurrent review/writer, intermediate
  planning round for routine implementation details, or user status polling.

## Objective

Close the formal production entry as one continuous source/generated task:
explicit Initialize adopts the authoritative project identity, commits a local
versioned binding, enables Unity import capture and requests lightweight Service
readiness; failure has an explicit bounded retry path. Editor, Service, Worker
and query bridges use the same binding, without the legacy activation marker.

This is not actual Fixture activation or callback/query acceptance. Preserve
TASK-067's original Results, retained diagnostic resources and incomplete C1
evidence; source/generated PASS cannot upgrade those live verdicts.

## Frozen Context

- C1 resource creation completed, but its real queue/query evidence did not.
  Read-only attribution found the legacy activation prerequisite, unequal
  Editor/external project identities, different instance-algorithm domains,
  legacy notifier coupling and sequence/count ambiguity.
- Do not manufacture acceptance by creating the old activation marker,
  calling legacy StartBuild, hand-editing IDs or forcing import/reconcile.
- At task creation the target contract was `INACTIVE / NOT IMPLEMENTED`.
  TASK-069 implements its source packet without activating a real wire schema,
  project transition or consumer.
- Earlier accepted source changes and unrelated dirty/local state are the
  starting baseline. Establish a task-scoped source snapshot at authorized
  execution; repository cleanliness or a VCS tool is not a product gate.

## Scope

### S1: One binding, versioned record and explicit transition

- Keep `ProjectSettings/UnityResDBSettings.json` as logical-identity and project-
  configuration authority. Explicit first adoption may create it once through
  the supported settings writer; readers never generate identity. Existing
  valid identity is reused. The local binding derives from that validated
  effective settings snapshot, not an independent default project UUID.
- Reuse the settings-derived `unity_resdb_instance_v1` algorithm, normalized
  root and canonical hash input. Centralize the implementation and link it to
  consumers as needed; prove Editor/Service/bridge parity with canonical vectors.
  Do not rename this algorithm merely because the binding contract is v2.
- Version the existing `control/external-v1/project.json` to
  `resdb-project-config-v2`.
  Preserve the existing configuration fields and add required
  `instance_rule_version`, `settings_hash` and `capture_enabled` fields.
  `instance_rule_version` selects `unity_resdb_instance_v1`; `settings_hash`
  binds the authoritative settings snapshot; `capture_enabled` is Boolean.
  Reuse strict canonical JSON, bounded reads and atomic writes. No parallel
  activation file, persistent Service-ready flag or new tracking ID.
- Define v2 `ConfigurationHash`/wire `config_hash` from a canonical projection
  of that record excluding `capture_enabled` and `initialized_utc`, using
  `resdb-index-configuration-v2` as the projection's `config_schema` domain.
  Preserve all remaining effective binding/configuration fields in this
  projection. Whole-record SHA-256 still covers the actual complete canonical
  bytes; do not replace actual file/request digest checks with compatibility.
- Keep v1 decoding/hash meaning on its explicit legacy path. Unknown/corrupt
  records fail closed. Never reinterpret old `config_hash`, rewrite old
  generation/receipt/observation identities or silently alias old IDs.
- Implement a minimal explicit transition: validate source/target ownership,
  preserve original canonical configuration bytes in project-local binding
  history, prepare/validate the target, then atomically commit the active local
  record. Under the 2026-10-06 development-reset policy, explicitly discard/reset
  an incompatible development import queue in the existing fixed root rather
  than retain/migrate it or create parallel queue namespaces. Do not relabel
  old observations or count them as applied by the target. Preserve settings,
  binding history, published generations/databases and immutable evidence.
  Unrelated control state is not resettable; in-flight request/claim refuses.
- Reset covers old head/observations, queue-owned acknowledgements/fences and
  effective application watermarks/recovery state; it is not an empty-head
  overwrite over retained old records. Production capture and the real Service
  reader must use the same current-binding usable queue afterwards. Matching
  Initialize, restart/query/MCP, Retry and enablement changes do not clear it.
  Normal ownership/canonical/digest checks and unknown-state refusal remain.
- Reuse existing ownership/lock primitives for a quiescent transition. A live
  conflicting owner, in-flight request/claim, unsafe path, unknown ownership or
  incomplete transition refuses with a reason; do not terminate a process or
  invent an automatic recovery/migration framework. No active queue reader/
  writer or Worker may overlap the reset. Failure before destructive reset
  changes nothing. Once an authorized reset starts, queue loss is allowed and
  lossless rollback is not promised. Reset/commit failure preserves its reason,
  never reports success/ready/current and does not let partial state be consumed
  as valid; the old active record remains until atomic target replacement.
  Validate target queue preparation before reporting the binding commit as
  successful. A later Service failure does not roll back adoption or reset again.
- An old baseline is usable only with proven matching ownership/configuration
  and supported compatibility. Otherwise expose `baseline_required`, retain
  historical data and wait for a separately authorized Full Rebuild. Initialize
  or transition never creates that request. Discarded pending observations or
  lost application continuity also require an explicit baseline/rebuild; an
  emptied queue is not freshness evidence. Explicitly disabled capture keeps
  binding/queue/index data; enablement changes invalidate cached snapshots.

### S2: Initialize and Service readiness/retry

- Wire the actual Project Control Initialize handler through S1. Success means
  the validated binding/enablement commit succeeded, not merely that settings
  exist or a process was launched. Repeated matching initialization is
  idempotent; reopening reuses it and missing Library binding requires an
  explicit action with the same logical identity.
- Separate adoption, capture enablement, Service readiness and baseline state.
  No baseline means a clear waiting-for-first-index state even with a ready
  Service. Package install, MCP/query and an ID alone do not Initialize or
  create a first-index request.
- One matching healthy Service is reused. After valid adoption, its lightweight
  startup/query-transport readiness may be requested without an index Worker,
  resource scan or legacy producer activation. Preserve single-owner admission
  and normal separately authorized processing/recovery policy.
- Use one shared start/readiness entry for initialization and `Retry Service`.
  A new admitted startup attempt has a 30-second monotonic readiness deadline;
  an Editor-busy wait is visibly distinct from an admitted Starting attempt.
  Matching ownership/binding and a working normal query transport establish
  Service readiness, even if query status correctly reports no baseline.
- Failure/timeout returns a visible initiating reason, not indefinite Starting
  or an unbounded relaunch loop. Retry is bounded, prevents duplicate launch,
  preserves user processing Pause/Stop and does not create index requests.
- Distinguish missing/invalid Runtime, binding conflict, owner conflict, launch
  failure and readiness timeout. Point to supported explicit remedies; do not
  silently install Runtime, delete Library, mutate IDs, repair MCP registration,
  force client reload or require repeated Unity/Codex restarts.
- Capture enablement and queued changes survive Service startup failure. A
  capture failure remains independently visible. No configuration write or
  readiness flag alone is real callback/application evidence.
- Lightweight host/query readiness is distinct from index-processing phase.
  Initial `Stopped` or absence of a baseline alone cannot request host exit.
  Reuse the existing explicit Editor-closing/draining/cancellation observations
  for shutdown, without implicitly releasing Pause/Stop or creating index work.
  Fixture waits must expose premature host completion and its initiating reason
  instead of hiding it behind a generic query-connection timeout.

### S3: Production callback/admission/capture boundary

- The actual AssetPostprocessor adapter forwards Unity callback hints through
  one admission boundary. Resolve authoritative settings/local binding once
  per batch, reuse an immutable validated snapshot and invalidate it on any
  effective record/enablement change, not merely a changed compatibility hash.
- The production v2 writer durably captures under that binding without loading
  legacy producer activation/state or using legacy sticky fencing as admission.
  Preserve scope filtering, record ownership, queue lock and atomic observation/
  head commit. No queue-history validation removal is authorized.
- Formal results are `recorded` with actual committed observation sequence,
  `ignored` with a normal scope/relevance reason, `not_enabled` with absent-
  initialization/disabled reason, or `failed` with initiating binding/config/
  persistence reason. Sequence is not PendingCount; corruption is not disabled
  or successful empty capture. No baseline or paused/stopped processing alone
  discards enabled observations.
- Notification targets normal v2 processing/wakeup, not legacy coordinator
  mutation/build/flush. Required old freshness/count behavior stays in an
  explicit legacy adapter rather than the formal success path.
- Service owns application/publication/acknowledgement under the existing
  import-queue v2 rules. This task does not change Full Rebuild ordering,
  callback hints, terminal watermarks, coverage or parsing semantics.

### S4: Consumer and multi-client compatibility

- Update Service/Worker configuration readers, Editor queries, bridge binding
  resolution, pipe selection and handshake together. Same-copy clients use the
  same binding and one Query Manager; directory copies remain isolated even
  with the same logical project ID. Session/request IDs remain communication
  identities, not indexing or permission identity.
- Preserve query concurrency/capacity, read-only SQLite ownership and active-
  generation validation. Old bindings are explicitly rejected or unavailable,
  not silently redirected. A client using the new binding can reconnect through
  the normal transport; external client reload remains client-owned.
- Tests must consume production codecs/resolvers/queue writer and Query Manager
  transport, not reimplement the shared identity or hand-construct acceptance
  evidence. A thin Unity callback/UI glue layer may be checked statically here;
  it is not Unity compilation, a real callback or installed Runtime proof.

### Allowed paths and change boundaries

Under `Packages/com.rice.unity-resdb/`:

- `Editor/Core/UnityResDBSettings.cs`, existing pure JSON/protocol helpers only
  where directly needed, and a new pure shared binding/identity helper.
- `Editor/Control/UnityResDBExternalControlProtocol.cs`,
  `UnityResDBExternalControlStore.cs`, `UnityResDBProjectRuntime.cs`,
  `UnityResDBProjectServiceSupervisor.cs`, `UnityResDBProjectWindow.cs`, and
  directly necessary binding/readiness types in that directory. Do not change
  MCP registration management or Runtime installer/publication code.
- `Editor/Watch/UnityResDBAssetPostprocessor.cs`,
  `UnityResDBAssetChangeIngress.cs`, `UnityResDBImportQueueV2.cs`;
  `Editor/Build/UnityResDBEditorBootstrap.cs` only to isolate legacy notification.
- `Editor/Query/UnityResDBExternalQueryRun.cs` and its directly necessary
  binding/result consumers; no graph traversal or AssetDatabase query redesign.
- `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:
  `ExternalControlProtocol.cs`, `ExternalControlAdapter.cs`,
  `ProductionProjectService.cs`, `ProjectServiceCoordinator.cs`,
  `ExternalQueryPipeBroker.cs`, `ExternalProjectQueryManager.cs`,
  `ExternalGenerationQuerySession.cs`, `FullRebuildImportQueueV2.cs` and a new
  `ProjectBindingAdmissionContractTests.cs`/directly necessary binding helper.
  `SourceEpochWorkerGate.cs` is binding/hash consumption only, not kernel,
  source-convergence, parsing or publication redesign.
- `Tools~/query-transport/ExternalQueryWireProtocol.cs` and
  `Tools~/resdb-mcp/src/UnityResDB.Sidecar/ExternalMcpBridge.cs` for binding/
  transport/version consumption only, plus their minimal compile links.
- Existing `FullRebuildImportQueueV2ContractTests.cs` for reusable generated
  setup only; keep its six assertions/fixtures. `Program.cs`, affected project
  files and `project-service-poc/scripts/Run-Contract-Tests.ps1`/
  `ProjectService.Common.ps1` for focused selector, serial affected-module build,
  source snapshot and owned-evidence plumbing only. No dependency/lock changes.

This card and narrow contract/version details in the target binding contract,
project identity, production Runtime, Query Manager and import-queue v2 docs
may change. Planner owns TASK-067/ROADMAP handoffs. Direct dependencies may be
read, not automatically edited. Necessary outside-scope semantics return to
User/Planner, not another ad hoc allowlist patch.

## Constraints

- Coder is sole writer after explicit authorization; Verifier is read-only
  after a stable admitted Result. Parent waits and persists the returned review,
  without duplicate audit or additional instructions during coding.
- Tests depend on production implementation, not the reverse. Production
  functionality must not depend on test-only classes or dependencies; no test
  implementation substitution is accepted as production behavior evidence.
- Shared `Program.cs` is allowed only with a consistent compilation boundary
  for Harness-only classes and their selector/dispatch/helper references.
  Exclude that test-only entry from production; do not remove its test-class
  guard, enable production Harness or perform a blanket selector migration.
- Harness and production graphs must independently pass real-reference builds.
  `Release` alone is not production identity, and a Harness artifact/PASS cannot
  replace production build evidence. These constraints are also recorded in
  [Lightweight Development Workflow v1](../workflows/lightweight-development-workflow-v1.md).
- Preserve accepted prior sources, unrelated dirty state, settings/configuration,
  package/lock files, local MCP entries, installed releases, all existing
  generations/queues/reports and retained C1 resources. Only owned generated
  validation fixtures may exercise settings/transition/capture/reset operations
  after a new explicit source/generated allowance. The policy does not authorize
  resetting a real project's protected queue or deleting historical evidence.
- Reuse the owned repository-local validation root, cache, receipt and cleanup
  mechanism. No C-drive spill, ad hoc temp root, persistent Unity project,
  real resource/.meta read or resource-tree enumeration. Generated bounded test
  data is not a consumer Dataset or actual FixtureProject acceptance.
- No live Unity/MCP selection/probe/reconnect, Service/Worker/bridge process
  control, Runtime install/publish, actual Initialize/Retry/migration/callback,
  new index or Full Rebuild. Owned generated test processes under the validation
  wrapper are the sole execution exception after source authorization.
- Do not weaken durable ownership, canonical/file/request integrity, prior-
  generation continuity or fail-closed behavior. Preserve old decoder/hash
  domains; do not globally rename IDs, metadata or canonical serializers.
- No global controller, daemon, HTTP route, offline filesystem watcher, new
  dependency, CodeDB change, AIServer Memory/Wiki query, full regression,
  benchmark, Git Project write, stage/commit/push or protected-state cleanup.

## Non-goals

- Closing TASK-067's real C1/D1 evidence, deploying this candidate or restarting
  clients/Unity; those remain separately authorized operational gates.
- Complex automatic lossless migration/identity aliases or generic crash/
  machine-process recovery. Unsupported transition state is explicit refusal.
- Queue-history performance optimization, new Fast/legacy parallel indexing,
  deferred large-YAML parsing, graph accuracy/performance or ZT execution.

## Acceptance Criteria

- [x] One authoritative project ID and shared existing instance rule are used
      by actual producer/consumer code; restart/copy vectors are deterministic.
- [x] v2 local record, compatibility projection and actual-byte digest are
      distinct and round-trip; enablement invalidates cache without changing
      index compatibility. Legacy hashes/records remain unchanged.
- [x] Explicit Initialize commits before success, is idempotent and does not
      implicitly index; no compatible baseline is clearly reported.
- [x] Bounded Service readiness and Retry share a real entry, preserve adoption/
      data/Pause/Stop, avoid duplicate launch and expose initiating failures.
- [x] The formal capture path has four unambiguous outcomes and no legacy
      activation/notifier dependency; durable scope/ownership checks remain.
- [x] Explicit generated transition preserves settings/prior configuration
      bytes/published data, resets the incompatible development queue, then
      proves real production capture and Service-reader usability. Old records,
      acknowledgements and progress do not survive as new effective state.
- [x] Pre-reset refusal leaves state unchanged; destructive reset/commit faults
      never report success or consume partial state. Matching Initialize/Retry/
      enablement retain current observations; post-commit Service failure does
      not roll back adoption or trigger another reset. Broken continuity reports
      a required baseline, without implicit index execution.
- [x] Same-copy clients share one Query Manager; copies/old bindings do not
      cross-route, and a new-binding client connects through normal transport.
- [x] The named source-bound builds/focused chain pass with preserved locks,
      attributable source evidence and successful owned cleanup.
- [x] Harness-only project-binding selector and test class share one compilation
      boundary; both actual graph builds pass without test-only production
      dependencies, artifact substitution or assertion weakening outside the
      explicitly approved development-reset revision.
- [x] Independent frozen review accepts S1-S4; Unity compilation, installed
      Runtime, real callbacks, Full Rebuild and performance remain NOT RUN.

## Gate Classification

- Functional hard gates: incorrect identity/hash/route, lost or relabelled
  observations, data drift, implicit index/launch, weakened ownership or
  integrity, masked initiating error, scoped fixture failure or protected edit.
- External prerequisites: source execution authorization, exact profiles and
  unambiguous writer ownership. Unity/MCP is not needed for this source task.
- Evidence/operational warnings: omitted Unity compilation/live activation/
  performance/full regression, historical TASK-067 PARTIAL, unavailable optional
  VCS, recommended-tool versions and verification budget stops.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Add `focused-project-binding-admission`; it does not exist at creation.
  Dispatch `ProjectBindingAdmissionContractTests.RunFocused` for exactly these
  twelve primary fixture groups, with bounded fault subcases as needed:
  `initialize_uses_authoritative_identity_without_index`,
  `binding_is_idempotent_across_restart_and_copy`,
  `record_digest_and_compatibility_fingerprint_are_distinct`,
  `enablement_invalidates_admission_snapshot`,
  `service_readiness_and_retry_reuse_one_owner`,
  `readiness_faults_preserve_adoption_and_data`,
  `formal_capture_has_four_outcomes_without_legacy_activation`,
  `capture_survives_pause_stop_and_missing_baseline`,
  `invalid_binding_and_queue_faults_fail_closed`,
  `explicit_transition_resets_development_queue_and_preserves_commit_boundary`,
  `same_copy_clients_share_the_production_query_manager`,
  `different_copy_and_old_binding_requests_do_not_cross_route`.
- The renamed transition group is a pending implementation target of the
  2026-10-06 policy revision, not a claim that prior executed fixtures used it.
  Replace only its retired incompatible-queue retention expectation with
  explicit reset, production capture/read, no stale progress, pre-reset refusal
  and reset/commit failure boundaries. Keep twelve primary groups, six adjacent
  fixtures, unaffected assertions and the accepted Attempt 7 lifetime subcases.
  No new validation allowance is granted by this documentation update.
- Sole adjacent suite: existing `FullRebuildImportQueueV2ContractTests.RunFocused`,
  six fixtures, in the same dispatch with separately reported counts. Expected
  primary `12/12`, adjacent `6/6`; no selector-all or extra suite.
- Working directory: `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/`.

```powershell
./Run-Contract-Tests.ps1 -Selector focused-project-binding-admission -RunId <owned-task069-attempt> -HardTimeoutSeconds 600
```

- Use the pinned SDK and existing locked restore/cache ownership. For this
  selector, keep two explicitly isolated graphs: Project Service restore/build
  uses `ResDBValidationHarness=true` and its existing validation locks; Sidecar
  restore/build uses `ResDBValidationHarness=false` and its existing production
  lock graph, including real production ProjectReferences. Do not use a Harness
  artifact substitution or `BuildProjectReferences=false` to claim the actual
  Sidecar production build passed. Within each graph, restore/build properties
  and artifact roots match; the two graphs intentionally differ.
- All five module artifact domains (Project Service, Sidecar, Stable Reader,
  Fact Aggregator and YAML Provider) are routed into disjoint graph-local
  subdirectories of the same owned run. Scope both command-line properties and
  artifact environment overrides; do not let Sidecar restore overwrite Harness
  assets or use default Fixture/Library output. Preserve shared owned cache,
  temp, lease and cleanup primitives; no ad hoc validation root or C-drive spill.
- Run serially: Project Service locked restore, Project Service Release/win-x64
  Harness `--no-restore` build, Sidecar locked production restore, Sidecar
  Release/win-x64 production `--no-restore` build including its references,
  then the unchanged focused dispatch from the Harness artifact. Use single-node
  builds, no shared compilation, no parallel builds, restore retries, new
  packages or lock changes. Disclose exact per-graph commands and preserve all
  ten protected lock digests plus source/cleanup/evidence provenance.
- Build/dispatch provenance covers all changed binding/producer/consumer files;
  link pure production helpers rather than test reimplementations. Harness/
  Sidecar compilation is not Unity Editor assembly compilation or live readiness.
- The original two validation attempts are exhausted and remain immutable.
  User explicitly authorized one additional graph-isolation validation,
  designated Attempt 3, on 2026-10-05. It allows one wrapper execution only;
  first failure stops and preserves that attempt, with no automatic Attempt 4,
  extra restore/build/selector diagnostics, semantic expansion or Verifier repair.
- That Attempt 3 allowance is now exhausted. User separately authorized the
  consolidated compile-wiring correction and one new wrapper execution as
  Attempt 4. First failure stops; no automatic Attempt 5 or Verifier repair.
  Keep the same graph isolation, serial commands and exact primary/adjacent
  dispatch. Archive the pre-validation card bytes in this attempt's owned
  evidence, because this mutable card is an input to the source digest; only
  append Result after execution and preserve the executed snapshot identity.
- Attempt 4 stopped and its allowance is exhausted. User separately authorized
  the graph-output collection normalization and one wrapper execution as
  Attempt 5. No automatic Attempt 6. Preserve exact pre-validation card bytes
  and the executed digest; canonical result reads stay bounded, and source-card
  archive inspection is bounded to `128 KiB`, distinct from Runtime wire limits.
- Attempt 5 stopped and remains immutable `FAIL / PARTIAL`. After design
  alignment, User separately authorized the existing Harness-only selector
  compilation-boundary correction and one wrapper execution as Attempt 6.
  Preparation/execution/evidence/report still fit the same 600-second total;
  no automatic Attempt 7, extra command diagnostics or expanded test suite.
- Attempt 6 stopped and remains immutable `FAIL / COMPLETE`. Following bounded
  static attribution and User acceptance, Attempt 7 permits only the host-
  lifetime/fixture-diagnostic repair and one unchanged wrapper chain. Keep the
  primary twelve groups and six adjacent fixtures; bounded new regression
  subcases stay within the two existing readiness groups. No automatic Attempt 8.
- Attempt 7 is exhausted; its Coder PASS and subsequent frozen-review FAIL stay
  immutable. After approving the development-reset revision, User separately
  authorized one Attempt 8 wrapper. Use the unchanged two actual graphs, twelve
  primary/six adjacent groups, ten locks and owned evidence rules. New reset
  subcases stay in the transition group/directly necessary owned setup; retain
  the accepted host-lifetime regressions. No automatic Attempt 9 or extra suite.
- Each validation attempt including preparation/evidence/report is bounded by
  600 seconds. Record unexpected overrun as PARTIAL and start no more checks.
  The 30-second startup deadline is tested with a monotonic clock; it is not
  the user's Full Rebuild performance target or a claim about live startup.
- Apply repeated-repair design review on related invariant failures after two
  focused repairs, or immediately on contract/field-meaning conflict or bypass
  of the production entry. Return one consolidated decision, not more patches.
- Verifier reviews one stable snapshot and the declared evidence, target
  300 seconds, hard total 600 including preparation/report. No restore/build/
  selector rerun, live probe or broad audit. Repair recheck is original findings
  and immediate regression only after the required decision.

## Result

Coder appends one sanitized Result per attempt: precise changed files, final
schema/projection/legacy mapping, shared algorithm/entry/transition boundaries,
source snapshot, exact logical commands/exits, build warnings/errors, separate
primary/adjacent counts, original failure, elapsed, evidence/cleanup and dual-axis
verdict. Keep exact run/ownership/evidence locators in ignored local evidence
and the runtime handoff, not machine paths, usernames or raw process/job/session
IDs in the durable card. No actual fixture activation is claimed.

A stable complete source-bound pass with invariant locks/protected state,
available canonical evidence and owned cleanup admits the declared read-only
Verifier automatically after source authorization. Otherwise use only the
remaining routine allowance or return to User/Planner. Verifier returns one
consolidated report for Planner to append; preserve original Results/findings.

### Coder Result - Attempt 1 - 2026-10-05

- Source snapshot SHA-256:
  `d767256bdd5604e3f98a195484106eda1f022ebeb6e273bf01f557e4732e45fc`.
- Logical command: `./Run-Contract-Tests.ps1 -Selector
  focused-project-binding-admission -RunId <owned-task069-attempt1>
  -HardTimeoutSeconds 600`.
- Project Service locked restore completed. The following Sidecar locked restore
  stopped with `NU1004` because the validation-only `ResDBValidationHarness`
  global property propagated through the pre-existing Sidecar-to-Project-Service
  project reference and changed the transitive project graph expected by the
  unchanged Sidecar lock file. No build or fixture dispatch started; primary and
  adjacent counts are therefore `NOT RUN`, not failures.
- Original wrapper result: exit `1`, elapsed `6085 ms`, status `failure`.
  Canonical failure evidence was published with SHA-256
  `cc290f879e96f2219763af1b378d15900cc677f1c112f77574bf4c68816c628c`;
  cleanup outcome was `removed` and the owned run directory is absent.
- All ten protected dependency-lock digests, including Sidecar
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`,
  and the source snapshot remained invariant after the failed attempt. No
  protected project state changed.
- The in-scope routine correction keeps the top-level Sidecar Harness/artifact/
  isolation properties but removes `ResDBValidationHarness` propagation only
  from its existing Project Service project reference. This preserves the
  locked production dependency graph while the wrapper builds Project Service
  separately with the validation harness before the serial Sidecar build with
  `BuildProjectReferences=false`. It changes no dependency or lock file and no
  binding/admission semantics.
- Attempt verdict: `FAIL`; evidence status: `COMPLETE`. One routine validation
  allowance remains. Unity compilation, installed Runtime, actual Initialize or
  Retry, live callback/application, MCP, Full Rebuild, performance and release
  acceptance remain `NOT RUN`.

### Coder Result - Attempt 2 - 2026-10-05

- Source snapshot SHA-256:
  `fc95b8f0fe72101c4cc32f365fe382efda3f905fe4b92dbbad986a12a115537c`.
  Static preflight before dispatch passed for 160 C# syntax inputs under
  `RESDB_PROVIDER_VALIDATION_HARNESS`, four PowerShell AST inputs, four project
  XML inputs, the 303-file validation source set and scoped whitespace checks.
- Logical command: `./Run-Contract-Tests.ps1 -Selector
  focused-project-binding-admission -RunId <owned-task069-attempt2>
  -HardTimeoutSeconds 600`.
- Project Service locked restore completed. Sidecar locked restore again stopped
  with the same `NU1004` graph mismatch: Project Service and Fact Aggregator
  project-reference dependencies differed and the validation-only Unity YAML
  Provider Harness reference remained visible. The attempted project-reference
  `GlobalPropertiesToRemove` isolation therefore did not affect NuGet's restore
  graph for this top-level invocation. No build or fixture dispatch started;
  primary `12/12` and adjacent `6/6` are `NOT RUN`.
- Original wrapper result: exit `1`, elapsed `3415 ms`, status `failure`.
  Canonical failure evidence was published with SHA-256
  `6551d2bbdaf432014195fb66aa5fc3acec06ea4f407a2e90f2f4526a4aca3660`;
  cleanup outcome was `removed` and the owned run directory is absent.
- The source snapshot and all ten dependency-lock digests remained invariant
  after the failed attempt. The unchanged Sidecar lock digest is
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
  Protected Fixture, Unity/MCP, package, settings, generation, queue and retained
  TASK-067 evidence state was not mutated.
- Attempt verdict: `FAIL`; evidence status: `COMPLETE`. Overall functional
  verdict is `INCONCLUSIVE` and overall evidence status is `PARTIAL`: source
  implementation and static checks exist, but no affected-module compilation or
  focused behavioral assertion has execution evidence. Both authorized Coder
  attempts are consumed, so the stable-pass read-only Verifier is not admitted.
- Planner decision is required before further work. The frozen card simultaneously
  requires the Sidecar graph to receive the Harness property, preserve the
  existing lock, and follow the validation-enabled Project Service reference;
  the current wrapper does not satisfy that combination without lock drift.
  A successor must explicitly choose and authorize one reviewed graph boundary,
  such as a non-propagating Sidecar validation property/entry or a separate
  compile reference to the already-built Project Service artifact. Updating the
  dependency lock or adding a dependency remains unauthorized. Do not treat an
  additional command as attempt 3 under this card.

### Coder Result - Attempt 3 - 2026-10-05

- The graph-only adjustment changed
  `project-service-poc/scripts/ProjectService.Common.ps1`,
  `project-service-poc/scripts/Run-Contract-Tests.ps1` and the Sidecar project
  file, plus this task's execution metadata/Result. It split Harness and
  Production intermediates/outputs for Project Service, Sidecar, Stable Reader,
  Fact Aggregator and YAML Provider under one owned run. Harness uses
  `ResDBValidationHarness=true`; Production uses `false`; both use serial real
  project references. The old `BuildProjectReferences=false` bypass and the
  unsuccessful Sidecar project-reference property-removal metadata are absent.
- Static preflight passed before dispatch: the 303-file source list had 236 C#
  inputs parsed with `RESDB_PROVIDER_VALIDATION_HARNESS` and no syntax errors;
  four PowerShell AST inputs and seven project XML inputs had no parse errors;
  Harness/Production property evaluation was disjoint; scoped and full
  whitespace checks passed with line-ending warnings only. The dispatched
  source snapshot SHA-256 was
  `8b5a88efb264a7098e9d196b6e6bd83eecc9da55549b873da9c8bc632255f8a1`.
- Logical command: `./Run-Contract-Tests.ps1 -Selector
  focused-project-binding-admission -RunId <owned-task069-attempt3>
  -HardTimeoutSeconds 600`; wrapper exit `1`. The Harness locked restore
  completed and its isolated assets were admitted. The following Harness
  Project Service Release/win-x64 `--no-restore` build, including real project
  references, stopped with zero warnings and five errors.
- The build reported `CS0117` because both production/shared control protocol
  call sites and the focused admission fixture reference a missing
  `ComputeBindingInstanceId` member, and `CS0103` at two adjacent import-queue
  fixture call sites because `UnityResDBProjectBindingSettings` is unavailable.
  This is the initiating source-compilation failure; no graph retry or product
  correction was started.
- Sidecar production locked restore/build and focused dispatch did not start.
  Primary `12/12` and adjacent `6/6` are therefore `NOT RUN`, not assertion
  failures. The read-only Verifier is not admitted.
- Canonical evidence reports `failure`, original error `dotnet failed with exit
  code 1.`, elapsed `19713 ms`, cleanup `removed` and cleanup error `none`; its
  SHA-256 is
  `db20e4fd6c94828337751ed7dca51d43337987924b476e4acab7842a74bbabdc`.
  The owned run directory is absent. The source snapshot and all ten protected
  lock digests remained invariant; the Sidecar lock remains
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Attempt verdict: `FAIL`; attempt evidence status: `COMPLETE`. Overall source
  acceptance is `FAIL / PARTIAL`: affected-module compilation did not close,
  fixtures and frozen review did not run, and no Attempt 4 is authorized.
  Unity compilation, installed Runtime, actual Initialize/Retry, live callback/
  application, MCP, Full Rebuild, performance and release acceptance remain
  `NOT RUN`.

### Coder Result - Attempt 4 - 2026-10-05

- This repair changed only
  `Editor/Control/UnityResDBExternalControlProtocol.cs`,
  `project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`,
  `project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildImportQueueV2ContractTests.cs`
  and this card's current metadata/append-only Result. Both existing
  `ComputeBindingInstanceId` forwarding declarations now belong to their actual
  protocol types and each still calls the single linked
  `UnityResDBProjectBindingIdentity.ComputeInstanceId`; the wrongly placed
  status-type declarations were removed. The adjacent fixture adds only an
  alias for the existing shared `UnityResDBProjectBindingSettings` type. No
  identity/hash/legacy meaning, shared helper, project file, wrapper, schema,
  route, fixture assertion, dependency or lock changed.
- Before execution, the exact task-card bytes were preserved with a sibling
  checksum in the attempt's owned evidence directory. The archive is `49197`
  bytes with SHA-256
  `f88493e28ed7393e8d7522aeb204420e2c97eaadc591125ab8552d3f2c2bc67d`.
  The dispatched 303-file source snapshot SHA-256 was
  `b97c31a10a335772fd5f161de50d3dac7c6753f719c1965ebaa54f2fd124c839`.
- Logical command: `./Run-Contract-Tests.ps1 -Selector
  focused-project-binding-admission -RunId <owned-task069-attempt4>
  -HardTimeoutSeconds 600`; wrapper exit `1`. Harness locked restore completed.
  The Harness Project Service Release/win-x64 `--no-restore` build, with serial
  real project references and isolated five-module artifacts, completed with
  zero warnings and zero errors.
- Immediately after that successful build, the wrapper's Harness graph-output
  provenance assertion stopped with `The property 'Count' cannot be found on
  this object. Verify that the property exists.` No wrapper correction or
  additional command was started. Production Sidecar locked restore/build and
  focused dispatch did not start; primary `12/12` and adjacent `6/6` are
  therefore `NOT RUN`, not assertion failures. The independent read-only
  Verifier is not admitted.
- Canonical evidence reports `failure`, the same original property error,
  elapsed `26572 ms`, retained log tail `none`, cleanup `removed` and cleanup
  error `none`; its SHA-256 is
  `79bd45b4e7572c33b406beb4646661499d522fb3af0622ac83105acaaf1de65a`.
  The owned run directory is absent while the card archive/checksum and result
  remain. The execution-time source snapshot and all ten protected lock digests
  remained invariant; the Sidecar lock remains
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Attempt verdict: `FAIL`; attempt evidence status: `COMPLETE`. Overall source
  acceptance is `INCONCLUSIVE / PARTIAL`: the declared compile wiring is proven
  by the Harness build, but production Sidecar compilation, both fixture counts
  and frozen review remain unexecuted. The one Attempt 4 allowance is exhausted;
  no Attempt 5 is authorized. Unity compilation, installed Runtime, actual
  Initialize/Retry/migration/callback, MCP, Full Rebuild, performance and release
  acceptance remain `NOT RUN`.

### Coder Result - Attempt 5 - 2026-10-06

- Branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. This attempt changed only
  `project-service-poc/scripts/ProjectService.Common.ps1` inside
  `Assert-ProjectServiceGraphBuildOutputs`, plus this card's current metadata
  and append-only Result. The `if` result is now normalized at the assignment
  boundary by an explicit collection named `assemblyOutputs`. The same Harness/
  Production module lists, DLL filter, graph-local roots, zero-output reason and
  per-output descendant/provenance validation remain; no output is selected or
  skipped. No C#, project file, wrapper entry, fixture/assertion, schema,
  dependency or lock changed in this attempt.
- Validation preparation began at `2026-10-05T15:59:37.4530558Z`. Pre-wrapper
  preparation was `183135 ms`; the wrapper receipt duration was `50195 ms`;
  bounded preparation/execution/evidence capture reached `403323 ms`, and
  Result finalization began at `460386 ms`. The final reconstruction/report
  checkpoint completed at `643759 ms`, exceeding the `600000 ms` total limit by
  `43759 ms`; no further validation check was started after detecting this.
  These are source-validation timings, not development, Service-readiness or
  Full Rebuild performance claims.
- The exact pre-validation task card was archived with its checksum and a
  preparation-start record in this attempt's owned evidence. The card archive
  is `61208` bytes with SHA-256
  `2d3ef882789d681ffbba9197563fdb5d5d25e9598d89ead642eeaf7896886d45`;
  the dispatched 303-file source snapshot SHA-256 was
  `f0c0d1a234a3bad8d583342f8531521fb1e160c15fa66a96d8aa36c4596b292c`.
- Logical command: `./Run-Contract-Tests.ps1 -Selector
  focused-project-binding-admission -RunId <owned-task069-attempt5>
  -HardTimeoutSeconds 600`; wrapper exit `1`. Harness locked restore and
  Release/win-x64 real-reference build completed with zero warnings/errors.
  All five Harness graph outputs passed the repaired descendant/provenance
  check. Production Sidecar locked restore also completed, closing the earlier
  restore-only `NU1004` gap for this executed snapshot.
- The production Sidecar Release/win-x64 real-reference build then stopped with
  zero warnings and three errors: two `CS0103` errors in Project Service
  `Program.cs` because `ProjectBindingAdmissionContractTests` is unavailable in
  the production graph, followed by the parent Sidecar `MSB4181`. This is the
  initiating affected-module compilation failure. `Program.cs` is outside the
  authorized one-function repair; no correction or additional command started.
  Primary `12/12` and adjacent `6/6` are `NOT RUN`, not assertion failures, and
  the independent read-only Verifier is not admitted.
- The bounded canonical receipt is `593` bytes and reports `failure`, original
  error `dotnet failed with exit code 1.`, retained log tail `none`, cleanup
  `removed` and cleanup error `none`; its SHA-256 is
  `658f90c6692952e9011844f24f4d2da5802bbf0c5b8c5c762665ad4dca8a5d93`.
  The owned run directory is absent while the archive/checksum/timing record and
  receipt remain. The execution source and all ten protected lock digests stayed
  invariant; Sidecar remains
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Attempt verdict: `FAIL`; attempt evidence status: `PARTIAL` because final
  reporting exceeded the total validation budget. Overall source acceptance is
  `FAIL / PARTIAL`: Harness and production restore boundaries now execute, but
  the production consumer build, focused fixture counts and frozen review do
  not close. Attempt 5 is exhausted; no Attempt 6 is authorized.
  Unity compilation, installed Runtime, actual Initialize/Retry/migration/
  callback, MCP, Full Rebuild, performance and release acceptance remain
  `NOT RUN`.

## Next

- Actor: `User/Planner`.
- Action: align the separate TASK-067 C1 operational prerequisites.
- Gate: source closure only; no real reset, Runtime publication, Unity/callback
  or index operation is authorized. C1 remains `NOT ADMITTED`.
- Dispatch status: `source_generated_done_operational_alignment_pending`.

## Planner Source Chain Authorization - 2026-10-05

- User requested task dispatch. The authorization covers S1-S4 as one coherent
  source/generated task, the sole-writer deep Coder and subsequent stable-pass
  deep Verifier, including at most two Coder validation attempts as specified
  above. No semantic expansion or automatic Verifier-finding repair is allowed.
- Dispatch is prepared in subagent mode with the exact registered Profiles.
  Coder claims writer ownership on successful start; the parent waits for its
  stable return and does not inspect or append instructions during execution.
- Original TASK-067 C1 evidence and retained resources remain unchanged. This
  authorization does not permit live transition, Unity/MCP, Runtime publication,
  index execution, resource access, repository publication or protected cleanup.
- Next actor: `resdb.coder.deep`.
- Next action: execute the frozen card and return the stable source/evidence
  handoff, or one consolidated stop requiring User/Planner direction.

## Planner Source Chain Disposition - 2026-10-05

- Received the stopped Coder's stable handoff. Overall functional verdict is
  `INCONCLUSIVE`; evidence status is `PARTIAL`. TASK-069 remains `DOING`, owned
  by User/Planner with no active writer. Neither source completion nor a
  production implementation failure is inferred from a restore-only result.
- Both authorized attempts are exhausted. Their canonical evidence files were
  read within a size bound and their SHA-256 values match the two Coder Results;
  both report `failure`, cleanup `removed`, cleanup error `none`, and elapsed
  times of `6085 ms` and `3415 ms`. These times are validation attempts, not
  Service readiness or Full Rebuild durations.
- The bounded receipts retain only the generic dotnet exit error and no log
  tail. Detailed `NU1004` attribution comes from the Coder's immutable Results;
  the Planner did not reproduce restore or claim an independent transcript.
- Affected-module builds, twelve primary groups and six adjacent fixtures are
  all `NOT RUN`. A complete stable source-bound pass is absent, so the declared
  read-only Verifier is `NOT ADMITTED` and was not started. No third attempt,
  lock update or automatic repair is authorized by the previous dispatch.
- The Coder reports all ten lock digests and protected state unchanged, both
  owned run roots removed and staging empty. The returned final working-source
  digest, not build/test evidence, is
  `9b6be3263710cde6470718363a3db86252ae060d27fe6ac2c45d549762b6136f`.
  The Planner preserves existing dirty state and does not repeat that audit.
- Bounded read-only build-boundary attribution covered only the two affected
  project files and the focused wrapper. The wrapper passes
  `ResDBValidationHarness=true` into Sidecar restore; the referenced Project
  Service uses that property to select its validation lock and add the YAML
  Provider Harness project. This graph differs from Sidecar's existing lock.
  The retained `GlobalPropertiesToRemove` change did not close that restore
  boundary and is not a verified fix. No product-source review was performed.
- Recommended decision, not authorization: keep Project Service's isolated
  Harness graph and validate the actual Sidecar through its existing production
  lock graph, with explicit per-graph properties, isolated artifacts and build
  provenance. Keep the serial build and unchanged `12 + 6` focused acceptance;
  do not update locks merely to accommodate leaked test-only properties. Freeze
  this verification-boundary adjustment and a new bounded allowance before
  Coder resumes. S1-S4 product semantics remain unchanged.
- Original TASK-067 C1 remains `INCONCLUSIVE / PARTIAL / NOT ADMITTED` with its
  diagnostic assets and historical evidence retained. Unity/MCP, live migration,
  actual Initialize/Retry/callbacks, Runtime publication, index/Full Rebuild,
  performance, stage/commit/push and protected cleanup remain `NOT RUN`.
- Completed: both Coder Results received; Verifier admission denied; current
  task, parent handoff and roadmap synchronized without rewriting attempts.
- Next actor: `User/Planner`.
- Next action: decide the graph-isolation adjustment and explicitly authorize
  a new bounded validation allowance within this coherent task.
- Dispatch status: `validation_graph_decision_required_no_verifier`;
  writer `none`.

## Planner Validation Graph Adjustment Authorization - 2026-10-05

- User accepted the graph-isolation recommendation and explicitly authorized
  one new bounded validation within TASK-069, followed by its independent
  read-only Verifier only on an admitted stable source-bound pass. No new task,
  product-semantic change, lock update or automatic retry is authorized.
- This record supersedes only the active verification graph/property boundary
  and allowance. Original Attempts 1/2, their Results, receipts, initiating
  errors and prior authorization/disposition remain unchanged. Attempt 3 is
  a newly authorized attempt, not an implicit extension of the old `2/2`.
- Frozen graph boundary: production Sidecar is restored and built against its
  unchanged production ProjectReference graph, with the Harness property false;
  Project Service's generated assertions run from its separately restored and
  built Harness graph. Keep all module outputs/intermediates graph-local inside
  the same owned run, including environment overrides. Do not depend on the
  failed `GlobalPropertiesToRemove` metadata to isolate NuGet restore.
- Coder may change only `project-service-poc/scripts/Run-Contract-Tests.ps1`,
  `ProjectService.Common.ps1` and the affected Project Service/Sidecar project
  files for this graph/build/evidence plumbing. Removing the unsuccessful
  project-reference metadata is allowed. Keep actual production references,
  packages, locks, S1-S4 code behavior, schemas, fixtures and all assertions.
  Direct dependencies may be read, not edited; needed outside-scope fixes stop
  for User/Planner. Do not modify Directory.Build.props or global configuration.
- One existing-wrapper invocation, pinned SDK, serial builds and unchanged
  primary `12/12` plus adjacent `6/6` acceptance. Preparation/evidence/report
  for this validation are within `600 seconds`; any failure, timeout, drift or
  cleanup/evidence failure stops with the initiating reason and no rerun.
  Implementation/static preparation must not hide extra builds or test runs.
- Source-bound production build evidence must identify both graphs' properties,
  isolated outputs and real compiled consumers. A restore-only or skipped-
  reference result cannot be promoted to source PASS. Original production/UI
  integration remains unreviewed until the admitted S1-S4 frozen Verifier.
- Return exact changed files relative to this new authorization and the complete
  TASK-069 source packet, source digest, per-step commands/exits, separate fixture
  counts, locks/protected-state continuity, elapsed, original error, canonical
  evidence/cleanup and next handoff. Keep machine/run locators in local evidence
  and the runtime handoff; sanitize the append-only Result in this card.
- Sole-writer Coder claims the writer only after successful resume. Parent waits
  without concurrent source review or extra work requests. The separate deep
  Verifier reviews S1-S4 and graph/evidence acceptance, read-only, target `300`
  / hard `600 seconds`; it does not rerun commands, edit files or contact Coder.
- Original TASK-067 C1 and all live/operational exclusions remain unchanged.
  No Unity/MCP, actual migration/Initialize/Retry/callback, Runtime deployment,
  real resource read, Full Rebuild, full regression, performance, stage/commit/
  push or protected cleanup. Only the wrapper's owned generated processes and
  artifacts are execution exceptions.
- Completed: new graph boundary and one-attempt serial-chain authorization frozen.
- Next actor: `resdb.coder.deep`.
- Next action: resume sole-writer graph correction, then return Attempt 3 Result.
- Dispatch status: `graph_isolation_authorized_coder_pending_start`; writer `none`.

## Planner Attempt 3 Disposition and Bounded Compile Attribution - 2026-10-05

- Received the stopped Coder's stable final handoff and writer release. Attempt
  3 is `FAIL / COMPLETE`; overall source acceptance remains `FAIL / PARTIAL`.
  TASK-069 stays `DOING`, User/Planner owns the next decision, and no active
  writer remains. Original Attempts 1/2/3 and earlier authorizations are retained.
- Independently read the bounded canonical receipt: `593 bytes`, SHA-256
  `db20e4fd6c94828337751ed7dca51d43337987924b476e4acab7842a74bbabdc`,
  status `failure`, elapsed `19713 ms`, cleanup `removed`, cleanup error `none`.
  Its original error is the generic dotnet exit; no detailed log tail is retained.
  The five-error build attribution comes from the Coder Result and the bounded
  static call-site/definition check, not a repeated command or full transcript.
- Harness locked restore passed; its first Release build stopped with zero
  warnings and five errors. Sidecar production restore/build, twelve primary
  groups and six adjacent fixtures are `NOT RUN`. The earlier Sidecar `NU1004`
  is not proven closed: this attempt did not reach that graph. No full graph-
  isolation or behavioral PASS is inferred from Harness restore alone.
- Bounded read-only attribution found the shared production identity helper
  already present and linked by the Project Service project. The forwarding
  `ComputeBindingInstanceId` methods are instead declared on Editor/Service
  status types while production configuration and the primary fixture call
  protocol types. The adjacent import-queue fixture uses the shared settings
  type without its Editor namespace import/alias. These are concrete compile-
  wiring gaps, not evidence requiring a new instance algorithm, default settings
  fallback or changed binding/schema meaning. No broader source audit occurred.
- The dispatched evidence binds source digest
  `8b5a88efb264a7098e9d196b6e6bd83eecc9da55549b873da9c8bc632255f8a1`.
  The source enumerator includes this mutable task card, so a later working-
  source digest after Result/metadata changes is not the attempted snapshot or
  successful compilation evidence. A difference alone does not establish code
  drift. The Coder reports execution-time source and ten locks unchanged;
  Planner does not claim a repeated protected-state/source audit.
- Consolidated recommendation, not authorization: repair actual helper entry/
  declaring-type ownership and the adjacent fixture namespace together within
  this same task. Preserve the one shared algorithm, legacy behavior, all
  assertions, isolated real production graph and unchanged `12 + 6` acceptance.
  Freeze an explicit affected-file boundary and new bounded allowance before
  Coder resumes; do not split individual compiler messages into separate tasks
  or bypass production consumers to obtain a green build.
- The newly authorized allowance is exhausted. No Attempt 4, extra restore/
  build/test or Verifier was started. Stable-pass Verifier admission is denied.
  TASK-067 C1 remains `INCONCLUSIVE / PARTIAL / NOT ADMITTED`; retained assets,
  prior Runtime, queue, generation and evidence remain protected. No Unity/MCP,
  actual Initialize/Retry/migration/callback, deployment, real resource read,
  index/Full Rebuild, performance, stage/commit/push or protected cleanup.
- Completed: stable failure evidence received, bounded compile attribution
  consolidated, Verifier admission denied, parent/roadmap handoff synchronized.
- Next actor: `User/Planner`.
- Next action: decide the coherent compile-wiring correction and, if accepted,
  separately authorize its source/generated serial chain. No automatic repair.
- Dispatch status: `attempt3_compile_wiring_decision_required_no_verifier`;
  writer `none`.

## Planner Unified Compile-Wiring Repair Authorization - 2026-10-05

- User accepted the consolidated recommendation and authorized continuation
  within TASK-069. This covers the sole-writer Coder and automatically subsequent
  independent read-only Verifier only after the existing stable-PASS admission.
  It does not create another task or change S1-S4, the identity algorithm,
  binding/schema meaning, production routing or fixture assertions.
- Implementation edits are limited to these three existing files under
  `Packages/com.rice.unity-resdb/`:
  `Editor/Control/UnityResDBExternalControlProtocol.cs`,
  `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`,
  `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildImportQueueV2ContractTests.cs`.
  This card's current execution metadata and append-only Attempt 4 Result may
  also change. Planner owns parent/roadmap updates; direct dependencies are
  read-only. No project-file, wrapper, shared-helper or other source edit.
- Correct forwarding-member ownership so existing protocol call sites reach
  the already-linked `UnityResDBProjectBindingIdentity.ComputeInstanceId`.
  Preserve one implementation and the existing instance/hash domains; remove
  the wrongly placed forwarding methods rather than retaining parallel paths.
  Add only the missing shared-settings namespace import/alias in the adjacent
  fixture. Do not introduce test substitutes, default identity/settings,
  null-forgiving workarounds, skipped assertions or a new algorithm.
- Original Attempts 1/2/3, their receipts and Planner decisions remain immutable.
  This separately authorized Attempt 4 permits exactly one existing-wrapper
  invocation, within `600 seconds` including validation preparation/evidence/
  report, with pinned SDK, isolated Harness/production artifacts and ten locked
  dependency digests unchanged. No new package, lock update or graph bypass.
- Sequence remains Harness locked restore/build, real production Sidecar locked
  restore/build, then exact primary `12` and sole adjacent `6`. First failure,
  timeout, drift, evidence or cleanup problem stops that attempt and returns the
  initiating reason. No hidden build/test preflight, automatic Attempt 5, further
  compiler repair, expanded suite or silent source-scope extension.
- Preserve an exact pre-validation card byte copy and its hash under this
  attempt's existing owned evidence location, without replacing earlier output.
  Bind it to the wrapper's executed source digest and disclose final working
  snapshot separately. The read-only Verifier can reconstruct the attempted
  digest from unchanged executable inputs plus the archived card; later Result
  changes must not be misreported as verified code or silently ignored drift.
  This is evidence packaging, not a wrapper/schema change or new artifact root.
- Coder uses the declared deep Profile, claims the writer after successful
  resume, and returns stable changed-file/evidence/command/count/cleanup details
  plus explicit writer release. Parent waits without inspecting changing code
  or adding work. The separate deep Verifier reviews frozen S1-S4 and declared
  evidence read-only, target `300` / hard `600 seconds`; no command reruns.
- Any necessary outside-scope correction or cross-component contract conflict
  returns one consolidated decision to User/Planner. Do not convert another
  failure into successive one-message patches or bypass the production entry.
- All live exclusions remain: no Unity/MCP, actual Initialize/Retry/migration/
  callback, Service/Worker/bridge control, Runtime publication, real resource/
  private Dataset read, index/Full Rebuild, performance, full regression,
  AIServer, stage/commit/push or protected cleanup. Only existing wrapper-owned
  generated validation processes/data are exceptions. TASK-067 C1 remains
  `INCONCLUSIVE / PARTIAL / NOT ADMITTED` with retained assets unchanged.
- Completed: unified three-file correction and one-attempt serial authorization
  frozen in the existing coherent task.
- Next actor: `resdb.coder.deep`.
- Next action: claim sole writer, repair the declared compile wiring and return
  the stable Attempt 4 Result for automatic frozen Verifier admission or stop.
- Dispatch status: `attempt4_compile_wiring_authorized_coder_pending_start`;
  writer `none` until the Coder claims it.

## Planner Attempt 4 Disposition and Tool Boundary Attribution - 2026-10-05

- Received the stopped Coder's stable final handoff and writer release. Attempt
  4 is `FAIL / COMPLETE`; overall functional acceptance is `INCONCLUSIVE` with
  `PARTIAL` evidence. TASK-069 remains `DOING`, User/Planner, writer none.
  The declared compile-wiring correction now has successful Harness build
  evidence, but no production Sidecar or behavioral acceptance is inferred.
- The bounded canonical receipt is `647 bytes`, SHA-256
  `79bd45b4e7572c33b406beb4646661499d522fb3af0622ac83105acaaf1de65a`.
  It records `failure`, the original missing-Count property error, elapsed
  `26572 ms`, cleanup `removed`, cleanup error `none`, retained log tail `none`.
  Its duration is wrapper execution, not Full Rebuild or a claimed total
  development duration. The owned run is absent; earlier receipts remain.
- Independently checked the pre-validation card archive size/hash: `49197`
  bytes and
  `f88493e28ed7393e8d7522aeb204420e2c97eaadc591125ab8552d3f2c2bc67d`.
  The wrapper binds execution source
  `b97c31a10a335772fd5f161de50d3dac7c6753f719c1965ebaa54f2fd124c839`.
  Coder reports exact reconstruction using archived card bytes and unchanged
  executable inputs. Planner did not repeat the whole source fingerprint audit;
  the later working/card digests are documentary snapshots, not a passed test.
- Harness locked restore and real-reference Release/win-x64 build passed with
  zero warnings/errors. The next graph-output assertion failed before Sidecar
  production restore/build or primary `12`/adjacent `6`. These remain `NOT RUN`,
  not failed fixture assertions. The old Sidecar `NU1004` is still not proven
  closed. No admitted stable complete PASS exists; Verifier was not started.
- Bounded read-only attribution covered only the stopped wrapper call and its
  graph-output helper. `Assert-ProjectServiceGraphBuildOutputs` assigns the
  output of an `if` statement to an untyped variable; the branch-local array
  expression does not guarantee a collection after pipeline enumeration.
  Zero/one matches can become null/a scalar before `.Count` is inspected.
  This is a concrete verification-tool collection-shape boundary, not evidence
  of a changed identity algorithm, consumer contract or random Runtime failure.
  No test, build, reproduction command or product-source audit was performed.
- Recommended decision only: freeze one same-task tool correction that makes
  zero/one/many matches an explicit collection while retaining the missing-
  artifact failure reason, correct graph roots and descendant/provenance checks.
  Preserve both real build graphs, locks, source archive and all `12 + 6`
  assertions. Do not delete the output check, substitute a Harness DLL for
  production or broaden this into product redesign/another parallel route.
- The one Attempt 4 allowance is consumed. No automatic Attempt 5, tool repair,
  extra restore/build/test, or Verifier is authorized. Coder reports ten locks
  and execution-time source unchanged; staging is empty and HEAD unchanged.
  Existing dirty/protected state is preserved, not re-audited or cleaned.
- Original TASK-067 C1 stays `INCONCLUSIVE / PARTIAL / NOT ADMITTED`. Retained
  resources and historical Runtime/queue/generation/evidence are protected.
  No Unity/MCP, real Initialize/Retry/migration/callback, Runtime publication,
  real resource/private Dataset, index/Full Rebuild, performance, full regression,
  AIServer, stage/commit/push or protected cleanup.
- Completed: stable Attempt 4 received, original compile gap distinguished
  from tool failure, one bounded tool attribution recorded, parent/roadmap
  synchronized and Verifier admission denied without command reruns.
- Next actor: `User/Planner`.
- Next action: decide and explicitly authorize the collection-shape correction
  with a new bounded source/generated validation allowance, or defer it.
- Dispatch status: `attempt4_wrapper_collection_decision_required_no_verifier`;
  writer `none`.

## Planner Tool Collection Boundary Authorization - 2026-10-05

- User accepted the consolidated tool-boundary correction and authorized
  continuation in TASK-069. This covers sole-writer Coder and the subsequent
  independent read-only Verifier only on admitted stable complete PASS.
  Attempts 1-4, their Results, evidence and decisions remain immutable.
- Implementation edits are limited to
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/ProjectService.Common.ps1`,
  inside `Assert-ProjectServiceGraphBuildOutputs` only, plus this card's current
  metadata and append-only Attempt 5 Result. Parent/roadmap belong to Planner.
  No production C#, project file, wrapper, fixture, shared helper, schema,
  dependency, lock or unrelated source edit is authorized.
- Make matched outputs an explicit collection for zero/one/many results at
  the assignment boundary. A purpose-specific local name may replace the
  automatic-variable-like name. Preserve the same module list, DLL filter,
  graph-local roots, zero-output failure reason and per-output descendant/
  provenance checks. Do not skip the assertion, accept absent outputs, select
  only the first match, substitute a Harness artifact or weaken any test.
- One newly authorized Attempt 5 uses the existing wrapper and exact sequence:
  Harness locked restore/build, real-reference production Sidecar locked
  restore/build, then primary `12` and sole adjacent `6`. SDK, serial single-node
  builds, disabled shared compilation, isolated five-module artifact/environment
  domains and ten invariant lock digests remain as frozen. No graph redesign.
- Validation preparation/execution/evidence/report must fit `600 seconds`.
  Record preparation timing separately from wrapper duration rather than
  claiming that its receipt includes all development time. One wrapper only;
  first failure, timeout, drift, evidence or cleanup problem stops and retains
  the initiating reason. No extra build/test preflight, standalone tool suite,
  new fixture framework, automatic Attempt 6 or silent scope extension.
  Static AST/collection-shape checks do not replace the actual build/focused run.
- Retain the exact pre-validation card byte archive/checksum under this fresh
  attempt's existing owned evidence, preserving all earlier output. Keep the
  executed source digest and final working/card digests distinct. Canonical
  receipt inspection is bounded to `64 KiB`; the growing source-card archive
  may be read within `128 KiB` after checking size. This source-document bound
  changes no Runtime request/result/schema byte limit or product requirement.
- Coder claims writer only on successful resume, returns exact changed files,
  command/exits, separate graph/build/fixture counts, original error, elapsed,
  source/card archive/locks/evidence/cleanup and NOT RUN boundaries, then releases
  writer. Parent waits without reviewing changing sources or adding work.
  Stable complete PASS automatically starts a separate deep Verifier for the
  frozen S1-S4 and declared evidence, target `300` / hard `600 seconds`, read-only
  without restore/build/selector reruns or contact with Coder.
- Needed outside-scope corrections or contract/production-entry conflicts
  return one consolidated decision, not another automatic patch or new task.
  All live exclusions remain: Unity/MCP, actual Initialize/Retry/migration/
  callback, Runtime install/publish, process control outside owned validation,
  real resource/.meta/private Dataset, index/Full Rebuild, other suites/full
  regression, performance, AIServer, stage/commit/push and protected cleanup.
  TASK-067 C1 remains `INCONCLUSIVE / PARTIAL / NOT ADMITTED`; retained state stays.
- Completed: one-function collection correction and one-attempt serial chain
  frozen within the coherent existing task.
- Next actor: `resdb.coder.deep`.
- Next action: claim writer, apply the collection normalization and return the
  stable Attempt 5 Result for automatic read-only admission or first-failure stop.
- Dispatch status: `attempt5_tool_collection_authorized_coder_pending_start`;
  writer `none` until the Coder claims it.

## Planner Attempt 5 Disposition and Budget Stop - 2026-10-06

- Received the stopped Coder's stable final handoff and writer release. Attempt
  and overall source acceptance are `FAIL / PARTIAL`; TASK-069 stays `DOING`,
  User/Planner, writer none. No independent source review has been admitted.
  Original Attempts 1-5, their evidence and Planner decisions remain unchanged.
- Bounded receipt intake confirmed `593 bytes`, SHA-256
  `658f90c6692952e9011844f24f4d2da5802bbf0c5b8c5c762665ad4dca8a5d93`,
  `failure`, wrapper duration `50195 ms`, generic dotnet exit error, retained
  log tail `none`, cleanup `removed` and cleanup error `none`. The source-card
  archive is `61208 bytes`, SHA-256
  `2d3ef882789d681ffbba9197563fdb5d5d25e9598d89ead642eeaf7896886d45`.
  These hashes match the stable handoff. Detailed compiler attribution and
  preparation/report timings are the Coder's immutable Result, not a reproduced
  build, independently reconstructed transcript or another source audit.
- Actual Harness restore/build and all five output-provenance checks passed
  after collection normalization, with zero warnings/errors. Production Sidecar
  locked restore also passed, closing the earlier `NU1004` restore gap for this
  executed snapshot. This is not proof that production compilation or S1-S4
  behavior passed; graph/build acceptance is still incomplete.
- The next real-reference production build failed with two `Program.cs`
  `CS0103` diagnostics for unavailable `ProjectBindingAdmissionContractTests`,
  followed by parent Sidecar `MSB4181`. The parent error is the consequence of
  the Project Service compilation failure, not evidence of a third independent
  defect. Primary `12` and adjacent `6` remain `NOT RUN`, not failed assertions.
- The wrapper's `50195 ms` must not be treated as the whole validation budget.
  Coder reports preparation `183135 ms`, evidence checkpoint `403323 ms`,
  reconstruction/report checkpoint `643759 ms`, and necessary Result correction/
  final handoff at `762262 ms`. The `600000 ms` preparation/execution/evidence/
  report limit was exceeded; evidence remains `PARTIAL`. These are source-
  validation orchestration timings, not Full Rebuild duration, a product
  performance result or proof of a particular I/O bottleneck.
- After this budget stop, Planner performs only receipt/document intake and
  durable handoff. No Program/fixture inspection, new source fingerprint audit,
  reproduction, restore/build/test, or Verifier was started. The one allowance
  is exhausted; no Attempt 6 or repair is inferred from the returned snapshot.
- Recommended decision only: align the selector/test-class compilation boundary
  for Harness and actual production together within TASK-069, without adding
  test-only dependencies to production or changing identity, routing, schemas
  or assertions. Freeze that affected-file boundary and simplify bounded
  evidence/report handling before a newly authorized validation. Any required
  source attribution waits for that decision; do not substitute another graph
  bypass, silent fixture omission or open-ended compiler patch loop.
- The wrapper binds source
  `f0c0d1a234a3bad8d583342f8531521fb1e160c15fa66a96d8aa36c4596b292c`.
  Coder reports archived-card reconstruction and ten invariant lock digests,
  owned run removed, empty staging and unchanged HEAD. Planner does not repeat
  that audit after the stop. Later document/working digests are not compilation
  or behavioral evidence.
- TASK-067 C1 remains `INCONCLUSIVE / PARTIAL / NOT ADMITTED`. Retained resources,
  prior Runtime/queue/generation/evidence and unrelated dirty state are preserved.
  No Unity/MCP, live adoption/Initialize/Retry/migration/import, Runtime publish,
  private/real resources, index/Full Rebuild, performance, full regression,
  AIServer, stage/commit/push or protected cleanup.
- Completed: stable Attempt 5 and partial-budget evidence received, current
  task/parent/roadmap synchronized, Verifier denied and further checks stopped.
- Next actor: `User/Planner`.
- Next action: decide the coherent production-selector boundary correction
  and bounded reporting/validation allowance, or defer; no automatic repair.
- Dispatch status: `attempt5_production_selector_decision_required_budget_partial`;
  writer `none`.

## Planner Build-Boundary Decision and Attempt 6 Authorization - 2026-10-06

- User accepted the three development constraints and requested they be recorded
  before implementation. Planner recorded them in the workflow and this card:
  tests depend on production, Harness-only classes/dispatch share a compilation
  boundary, and both real build graphs have independent acceptance. This is a
  compile-entry responsibility correction, not identity/schema/route redesign.
- Bounded read-only alignment confirmed the test class is guarded by
  `RESDB_PROVIDER_VALIDATION_HARNESS` while its existing Program selector is
  unguarded. The project defines that symbol only for Harness. Runtime branch
  nonexecution cannot satisfy C# compilation. This agrees with Attempt 5's two
  `CS0103` diagnostics; no build or failure reproduction was performed during
  alignment. Parent Sidecar `MSB4181` remains a propagated error, not a third
  independent defect.
- Implementation edits are limited to
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`,
  around the complete `focused-project-binding-admission` dispatch. Use the
  existing Harness symbol consistently with its class. Preserve all twelve
  primary groups, six adjacent fixtures, exact count checks and exit semantics
  in Harness. Preserve normal Service/Worker/Sidecar paths and other selectors.
  No test-class/project/wrapper/dependency/lock/identity/schema/route/assertion
  edits, production Harness enablement or artifact substitution are authorized.
- Attempts 1-5, their receipts and prior Planner decisions remain immutable.
  This is one separately authorized Attempt 6 within the same coherent task,
  not a retry under an exhausted allowance or a new task. Execution remains
  subagent with the exact registered deep Coder and Verifier Profiles. The
  prior writer is stopped and released; a new handle may resume the stable
  task only after checking writer availability. No concurrent writer/review.
- One existing-wrapper invocation retains this exact serial sequence:
  Harness locked restore/build and five-module provenance, production Sidecar
  locked restore/real-reference build and provenance, then the unchanged
  primary `12` and sole adjacent `6` dispatch from the Harness artifact.
  SDK, single-node builds, disabled shared compilation, isolated artifacts/
  environments and all ten locks remain invariant. First failure, timeout,
  drift, evidence or cleanup problem stops; no rerun or extra preflight build.
- Validation preparation, execution, evidence and report have a 600-second
  total budget. Start one monotonic budget record before preparation, keep
  preparation and wrapper durations separate, and reserve the final 60 seconds
  for a compact Result/handoff. If that reserve is reached without a stable
  complete chain, stop new checks and report PARTIAL. Do not convert the
  wrapper duration into product performance or claim retroactive compliance.
- Before the wrapper, archive the exact frozen card bytes and SHA-256 under
  this attempt's existing owned evidence location. Bind the execution source
  digest to those bytes. Afterward reconstruct that executed digest once from
  unchanged code inputs plus the archived card; disclose the current document
  snapshot separately. Keep canonical receipt reads at 64 KiB and source-card
  archive reads at 128 KiB. No digest/schema/wrapper redesign is authorized.
- Coder appends one concise immutable Attempt 6 Result, with graph commands/
  exits, warning/error and separate fixture counts, exact changed files, source/
  archive/lock/receipt binding, original error, cleanup, monotonic elapsed,
  NOT RUN and next handoff. Reuse attributable wrapper evidence instead of
  recreating a full historical narrative. Metadata updates are allowed only
  after validation; retain the pre-validation card as the executed source.
- Stable complete PASS automatically starts the separate read-only Verifier
  for original S1-S4, declared evidence and this build-boundary correction,
  target 300 / hard 600 seconds including preparation/report. No restore/build/
  selector rerun, source/card/evidence write or contact with Coder. Findings
  return once to User/Planner; no automatic repair or Attempt 7.
- Planner owns the workflow, parent card and ROADMAP. Coder edits only the
  declared Program boundary plus this card's current metadata/append-only Result.
  Parent waits during coding and review. All live, resource, Runtime, Unity/MCP,
  performance, repository publication and protected-cleanup exclusions remain.
  TASK-067 C1 stays `INCONCLUSIVE / PARTIAL / NOT ADMITTED`.
- Completed: three build-boundary constraints recorded before modification;
  one coherent compile-entry repair and bounded serial chain frozen.
- Next actor: `resdb.coder.deep`.
- Next action: claim sole writer and return the stable Attempt 6 result.
- Dispatch status: `attempt6_selector_boundary_authorized_coder_pending_start`;
  writer `none` until successful Coder start.

### Coder Result - Attempt 6 - 2026-10-06

- Branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. This attempt changed only
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  plus this card's current metadata and append-only Result. The complete
  `focused-project-binding-admission` dispatch is now guarded by
  `RESDB_PROVIDER_VALIDATION_HARNESS`, matching its test class. Its twelve
  primary groups, six-fixture adjacent call, count checks and exit behavior are
  unchanged. No test, project, wrapper, dependency, lock, identity, schema,
  route, assertion or other selector changed.
- The one authorized wrapper used pinned SDK `10.0.300`. Logical graph steps
  and exits were: Project Service locked restore with
  `ResDBValidationHarness=true`, `BuildInParallel=false`, disabled fallback
  folders and five Harness-owned artifact roots (`0`); Project Service
  `Release/win-x64 --no-restore --no-incremental --disable-build-servers
  -maxcpucount:1 -p:UseSharedCompilation=false
  -p:BuildProjectReferences=true` build with the same graph properties (`0`);
  Sidecar locked restore with `ResDBValidationHarness=false`, the same restore
  isolation and five Production-owned artifact roots (`0`); Sidecar production
  build with the same build flags, real ProjectReferences and Production graph
  properties (`0`); then Harness dispatch of
  `focused-project-binding-admission --project-root <owned-synthetic-project>
  --run-id <owned-task069-attempt6>` (`1`). Both builds reported `0` warnings
  and `0` errors, and all five expected outputs in each graph passed descendant
  and provenance checks.
- Primary fixtures were `10/12`. Both failures were `TimeoutException: The
  production Query Manager did not become reachable` in
  `service_readiness_and_retry_reuse_one_owner` and
  `readiness_faults_preserve_adoption_and_data`. The first is the canonical
  initiating error. The primary assertion gate returned before the sole
  adjacent suite, so adjacent is `0/6 NOT RUN`, not failed. The wrapper exit is
  `1`; no retry, diagnostic command, repair, Attempt 7 or Verifier began.
- The exact pre-validation card archive is `76163` bytes, SHA-256
  `379e701f13329c162bdd1b752875b7d5fa95a5edf98af677d4782e8b2f97897d`.
  The dispatched and once-reconstructed 303-file source digest is
  `7f7680202f7ecbd7de814b3b48a7442473c8bee74805840351c8977827063a58`,
  matching the receipt. The canonical receipt is `960` bytes, SHA-256
  `66867e1afb69fe1e0b4a6b073bf4f369b0cf2d5e23d0ebe080208b37d5c74608`;
  it reports `failure`, wrapper duration `51158 ms`, cleanup `removed` and
  cleanup error `none`. The owned run is absent while its evidence remains.
- All ten protected lock digests matched before and after execution:
  Project Service production `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  and Harness `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`;
  provider lock `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Aggregator production `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  and Harness `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`;
  YAML Provider Harness `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  and production `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`;
  Stable Reader Harness `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  and production `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`;
  Sidecar `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Validation preparation began at `2026-10-06T02:33:06.7990926Z` from the
  retained monotonic record. Archive/source preparation reached `2420 ms`, the
  wrapper receipt duration was `51158 ms`, and bounded receipt/archive/lock/
  cleanup evidence plus the single reconstruction reached `106393 ms` total.
  Result finalization started with more than the reserved final 60 seconds
  available; these are validation-orchestration timings, not product startup,
  Full Rebuild or performance results.
- Attempt verdict: `FAIL`; evidence status: `COMPLETE`. The requested compile
  boundary and both real build graphs are proven for the executed snapshot, but
  the focused behavioral acceptance failed and does not admit frozen review.
  Unity compilation, installed Runtime, actual Initialize/Retry/transition/
  import/callback, MCP, private resources, Full Rebuild/index, performance,
  release acceptance, full regression and TASK-067 C1 remain `NOT RUN` or
  unchanged from their prior incomplete state.
- Completed: the authorized selector compilation-boundary repair, single
  Attempt 6 wrapper and bounded complete evidence report are finished; writer
  ownership is released.
- Next actor: `User/Planner`.
- Next action: assess the two focused Query Manager reachability timeouts and
  decide whether to authorize a separately bounded next step; do not start
  Verifier or Attempt 7 from this failed result.

## Planner Attempt 6 Disposition - 2026-10-06

- Received the stopped Coder's stable Result and explicit writer release.
  Attempt 6 is `FAIL / COMPLETE`; TASK-069 remains `DOING`, User/Planner, writer
  none. Complete attempt evidence does not mean complete functional acceptance.
  Original Attempts 1-6 and prior Planner decisions remain unchanged.
- The accepted constraints were recorded before the implementation change.
  The Coder reports only the complete Program project-binding dispatch gained
  the matching Harness guard. Both actual graph restores/builds passed with
  zero warnings/errors and five expected outputs per graph. The prior compile
  boundary failure is closed for this executed snapshot; no live Runtime or
  actual Initialize/Retry behavior is inferred from these builds.
- The focused primary result is `10/12`. Both
  `service_readiness_and_retry_reuse_one_owner` and
  `readiness_faults_preserve_adoption_and_data` report production Query Manager
  reachability timeout. The primary gate stopped before the sole adjacent
  suite, so `0/6 NOT RUN` is not an adjacent failure. This is behavioral test
  evidence, not proof that fixture timing or production readiness is the cause.
  No further attribution, source audit, command reproduction or repair followed.
- Bounded receipt intake confirmed `960 bytes`, SHA-256
  `66867e1afb69fe1e0b4a6b073bf4f369b0cf2d5e23d0ebe080208b37d5c74608`,
  status `failure`, execution source
  `7f7680202f7ecbd7de814b3b48a7442473c8bee74805840351c8977827063a58`,
  wrapper `51158 ms`, initiating timeout, cleanup `removed` and error `none`.
  The archived card is `76163 bytes`, SHA-256
  `379e701f13329c162bdd1b752875b7d5fa95a5edf98af677d4782e8b2f97897d`.
  Intake hashes match the returned handoff; Planner did not repeat the 303-file
  executed-source reconstruction or protected/lock audit. Later document
  updates are not the source snapshot exercised by the failed selector.
- Coder reports preparation checkpoint `2420 ms`, evidence checkpoint
  `106393 ms` and final handoff checkpoint `331757 ms` from its retained
  monotonic start, within the 600000-ms allowance. Wrapper time remains separate
  from the validation-preparation/evidence/report total; neither is Full Rebuild
  duration or live Service startup performance. Ten locks stayed invariant and
  owned cleanup succeeded according to the source-bound Coder evidence.
- A stable complete functional PASS is absent. Verifier is `NOT ADMITTED /
  NOT RUN`; Attempt 6 is exhausted and no Attempt 7 is authorized. Recommended
  next decision only: attribute the two named readiness-fixture timeouts as one
  coherent boundary before another repair, distinguishing generated fixture
  scheduling/waiting from actual Query Manager readiness. Do not infer a new
  identity algorithm, add bypasses or merely increase timeouts without cause.
- TASK-067 C1, retained assets, protected state and all operational exclusions
  remain unchanged. No Unity/MCP, actual migration/Initialize/Retry/import,
  Runtime publication, real resources, index/Full Rebuild, performance, other
  suites/full regression, stage/commit/push or protected cleanup.
- Completed: recorded constraints, compile-boundary repair and failed bounded
  behavioral result received; current parent/roadmap handoff synchronized.
- Next actor: `User/Planner`.
- Next action: decide the bounded attribution and any repair scope for the two
  focused reachability timeouts; do not dispatch from this recommendation alone.
- Dispatch status: `attempt6_reachability_decision_required_no_verifier`;
  writer `none`.

## Planner Host-Lifetime Decision and Attempt 7 Authorization - 2026-10-06

- User accepted the bounded static attribution and the proposed coherent
  lifecycle repair. Initial coordinator phase is `Stopped`; the old host gate
  exits on that phase with no Worker, disposing the just-created broker. An
  Editor-open observation also cannot start processing without a baseline.
  The two generated readiness groups therefore have a concrete lifecycle
  explanation, not evidence that longer waits or a fake index request are needed.
  Attribution used existing source/evidence only, with no reproduction or edit.
- The governing S2 requirement remains unchanged: a valid admitted lightweight
  host can answer ordinary bound `status` with `available=false` before the first
  index. Query readiness does not authorize source-root resolution, watchers,
  reconcile, Worker launch or implicit processing resume. Host shutdown follows
  existing explicit Editor-closing/draining/cancellation intent, not an initial
  processing phase. The binding contract records this clarified responsibility;
  no new persistent marker, controller, identity, schema or user action is added.
- Implementation edits are limited to two existing files under
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:
  `ProductionProjectService.cs`, in `ProductionProjectServiceHost.RunAsync`'s
  premature shutdown boundary only; and `ProjectBindingAdmissionContractTests.cs`,
  in its two readiness groups, `WaitForStatusAsync` and directly necessary
  fixture-local diagnostic/closed-session helpers. Reuse existing adapter
  lifecycle observations, including `EditorClosing`; do not change coordinator,
  adapter, broker, query protocol, production readers, Program, projects or wrapper.
- Preserve all original assertions and twelve primary/six adjacent counts.
  Strengthen the existing groups with bounded generated subcases proving that
  no-baseline status is genuinely reachable while host remains alive and no
  source scan/Worker starts; explicit close/cancellation still releases owned
  host/broker/lease; and a prematurely completed/faulted host is reported promptly
  with its reason. Retain normal bound query calls, duplicate-owner refusal,
  mismatch rejection and adopted configuration/observation preservation. Do not
  replace the real host with a test broker, weaken assertions or extend waits
  merely to obtain a pass. Other groups and the adjacent suite stay unchanged.
- Prior Attempts 1-6, evidence and Planner decisions remain immutable. Restore
  the same stopped deep Coder as sole writer, then automatically start a separate
  deep Verifier only after stable complete PASS. A single User authorization
  covers both stages, not automatic finding repair or another attempt. Parent
  waits without inspecting changing code or adding work during execution.
- Attempt 7 permits exactly one existing wrapper invocation with the unchanged
  pinned SDK, serial Harness locked restore/real-reference build and provenance,
  production Sidecar locked restore/real-reference build and provenance, then
  primary `12` / sole adjacent `6`. Preserve all ten locks, graph-local artifacts
  and environments, single-node build and disabled shared compilation. First
  failure, drift, timeout, evidence or cleanup issue stops; no retry, extra build/
  test diagnostic, outside-scope correction or automatic Attempt 8.
- Preparation/execution/evidence/report total is 600 seconds, with the final
  60 seconds reserved for compact Result/handoff. Retain a monotonic start and
  distinguish preparation, wrapper and total elapsed. Archive exact card bytes
  and SHA-256 before validation in the existing owned evidence location; after
  Result updates reconstruct the executed digest once using unchanged code plus
  that archive. Canonical receipt cap64 KiB, card archive cap128 KiB. No wrapper,
  digest, receipt-schema, artifact-root or historical evidence rewrite.
- Coder appends one compact immutable Result with exact changed paths, graph
  commands/exits, fixture/subcase counts, source/card/lock/receipt binding,
  initiating error, cleanup, elapsed, NOT RUN and explicit writer release.
  Planner owns contract/parent/ROADMAP; Coder owns only the two implementation
  files and this card's current metadata/append-only Result.
- The stable-pass Verifier reviews original frozen S1-S4 and declared evidence,
  plus this lifetime/diagnostic boundary and immediate shutdown/Pause regression,
  target300 / hard600 seconds including preparation/report. It is strictly
  read-only, does not rerun commands or contact Coder, and returns findings once
  to User/Planner. No prior independent full source acceptance is inferred.
- All live/resource/runtime/process/publication/full-regression/performance
  exclusions remain. TASK-067 C1 stays `INCONCLUSIVE / PARTIAL / NOT ADMITTED`;
  preserved assets, local MCP config and existing Runtime/evidence are untouched.
- Completed: accepted lifetime invariant, two-file repair boundary and one-
  attempt serial source/generated/review chain frozen in the existing task.
- Next actor: `resdb.coder.deep`.
- Next action: claim writer on resume and return stable Attempt 7 evidence.
- Dispatch status: `attempt7_host_lifetime_authorized_coder_pending_resume`;
  writer `none` until successful resume.

### Coder Result - Attempt 7 - 2026-10-06

- Branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. This attempt changed only
  `ProductionProjectService.cs`, `ProjectBindingAdmissionContractTests.cs` and
  this card's current metadata/append-only Result. In
  `ProductionProjectServiceHost.RunAsync`, a quiescent `Stopped` processing
  phase now exits the admitted host only with the adapter's existing
  `EditorClosing` observation. No keepalive/ready state, implicit resume,
  source scan, Worker start, index request or other lifecycle owner was added.
- The two existing readiness groups remain two of the original twelve primary
  groups and preserve their existing assertions. Their four added lifecycle
  subcase boundaries passed: `4/4` healthy no-baseline host/status liveness with
  no source resolution or Worker; duplicate-lease fault and completed-host
  readiness diagnostics reported in under one second; explicit Editor close
  released host/broker/lease; and cancellation released host/broker/lease while
  preserving adopted configuration, enabled capture and durable observation.
  The normal query manager, duplicate-owner refusal, mismatched-configuration
  `InvalidArguments` rejection and production host calls were not substituted.
- The one authorized wrapper used pinned SDK `10.0.300`. Logical steps/exits
  were Project Service locked restore with `ResDBValidationHarness=true`,
  disabled fallback folders, `BuildInParallel=false` and five Harness graph-
  local artifact roots (`0`); Project Service `Release/win-x64 --no-restore
  --no-incremental --disable-build-servers -maxcpucount:1
  -p:UseSharedCompilation=false -p:BuildProjectReferences=true` build with the
  same graph properties (`0`); Sidecar locked restore with
  `ResDBValidationHarness=false`, the same restore isolation and five Production
  graph-local roots (`0`); Sidecar production real-ProjectReference build with
  the same build flags/properties (`0`); and the unchanged Harness
  `focused-project-binding-admission --project-root <owned-synthetic-project>
  --run-id <owned-task069-attempt7>` dispatch (`0`). Both builds reported `0`
  warnings and `0` errors; all five expected outputs per graph passed descendant
  and provenance checks. Primary was `12/12`; sole adjacent was `6/6`.
- The exact pre-validation card archive is `91391` bytes, SHA-256
  `153ad183464e514608482ae3d0cc37ee6e3d28353afa922da28f97d2866bf606`.
  The precomputed and receipt-bound 303-file execution source digest is
  `d00a24248fb2bfd7626c5af4fbda13a538063bf34d2791031d7d44c5a2522d6a`.
  The canonical receipt is `660` bytes, SHA-256
  `d39b7894de1cdce45566e679b061ec3c78845740084a7b3f121679d3aa3dccb6`;
  it reports `success`, original error `none`, wrapper duration `35256 ms`,
  cleanup `removed` and cleanup error `none`. The owned run is absent while its
  evidence remains.
- All ten protected lock digests matched before and after execution:
  Project Service production `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  and Harness `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`;
  provider lock `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Aggregator production `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  and Harness `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`;
  YAML Provider Harness `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  and production `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`;
  Stable Reader Harness `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  and production `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`;
  Sidecar `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Validation preparation began at `2026-10-06T04:27:31.9597571Z` from the
  retained monotonic record. Archive/source preparation reached `433 ms`, the
  wrapper receipt duration was `35256 ms`, and bounded receipt/archive/lock/
  cleanup evidence reached `76695 ms` total. Result finalization began with
  more than the reserved final 60 seconds available. These are validation-
  orchestration timings, not Service startup, Full Rebuild or performance claims.
- Attempt verdict: `PASS`; evidence status: `COMPLETE`. This source/generated
  result admits the separately declared frozen read-only review; it does not
  claim Unity compilation, installed Runtime, actual Initialize/Retry/transition/
  import/callback, MCP, private resources, Full Rebuild/index, performance,
  release acceptance or full regression. TASK-067 C1 remains unchanged.
- Completed: the authorized host-lifetime/fixture-diagnostic repair, single
  Attempt 7 wrapper and complete bounded evidence report are finished; writer
  ownership is released.
- Next actor: `resdb.verifier.deep`.
- Next action: perform the separately declared read-only frozen S1-S4 and
  immediate lifetime/shutdown/Pause review without rerunning commands or
  modifying source/evidence.

## Planner Attempt 7 Stable Intake and Review Admission - 2026-10-06

- Coder has completed and released the writer. Attempt 7 is `PASS / COMPLETE`:
  both actual Harness/Production graph restores/builds and five-output graph
  provenance passed, primary `12/12`, sole adjacent `6/6`, added lifecycle
  subcase boundaries `4/4`, original error `none`, cleanup `removed`.
- Bounded intake confirms the returned canonical receipt (`660` bytes,
  SHA-256 `d39b7894de1cdce45566e679b061ec3c78845740084a7b3f121679d3aa3dccb6`)
  and exact pre-validation card archive (`91391` bytes,
  SHA-256 `153ad183464e514608482ae3d0cc37ee6e3d28353afa922da28f97d2866bf606`).
  Receipt status/counts/executed source/cleanup match the stable handoff.
  Before this Planner update, current card SHA-256 was
  `4870a5afbfa8ecf0a85a367f3c758264be3605de5ebbf1d6418f5debfb8b16f6`;
  the prior accepted Program digest is unchanged. Branch/HEAD/staging match the
  returned identity; unrelated dirty and protected local state is preserved.
- Execution source remains the archived-card-bound 303-file digest
  `d00a24248fb2bfd7626c5af4fbda13a538063bf34d2791031d7d44c5a2522d6a`.
  Coder's sole post-Result reconstruction matched it. Later Planner metadata is
  not the card exercised by validation. Parent did not repeat the tests,
  reconstruction or full code audit; the independent review checks the frozen
  source/evidence. Reported final validation handoff was `168237/600000 ms`.
- The existing serial authorization now admits one separate deep read-only
  Verifier. Original frozen S1-S4 have not yet received complete independent
  source acceptance; review also covers this lifetime/diagnostic boundary and
  immediate shutdown/Pause regression. No command rerun, card/source/evidence
  write, contact with Coder, scope expansion or automatic repair is authorized.
- Prior Results/decisions remain immutable; all operational exclusions remain.
  TASK-067 C1 is still `INCONCLUSIVE / PARTIAL / NOT ADMITTED`.
- Completed: stable Coder result and bounded evidence intake received.
- Next actor: `resdb.verifier.deep`.
- Next action: return the one independent frozen report, target300/hard600
  seconds including preparation and reporting; Planner persists it.
- Dispatch status: `attempt7_frozen_review_admitted_pending_start`; writer `none`.

## Verifier Frozen S1-S4 Review - Attempt 7 - 2026-10-06

- Profile: `resdb.verifier.deep`, independent strictly read-only review after
  stable Coder completion. Functional verdict: `FAIL`. Evidence status:
  `COMPLETE` for this authorized source review, not live/product acceptance.
- Reviewed branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty. Execution identity
  remains the receipt/archived-card-bound 303-file digest
  `d00a24248fb2bfd7626c5af4fbda13a538063bf34d2791031d7d44c5a2522d6a`.
  Verifier independently matched receipt size/hash (`660` bytes,
  `d39b7894de1cdce45566e679b061ec3c78845740084a7b3f121679d3aa3dccb6`) and
  pre-validation card archive (`91391` bytes,
  `153ad183464e514608482ae3d0cc37ee6e3d28353afa922da28f97d2866bf606`).
  No source reconstruction or validation rerun was performed.
- Receipt reports success, primary `12/12`, adjacent `6/6`, original error
  `none`, wrapper `35256 ms`, cleanup `removed` and cleanup error `none`.
  All ten current protected lock hashes match the declared values. Exact
  per-graph commands, zero-warning/error builds, five-module provenance and
  lifecycle `4/4` are attributable to the immutable Coder Result/Planner
  intake, not independently contained in the bounded receipt/raw transcript.

### Finding P1: preserved old queue blocks formal capture after transition

- `Editor/Control/UnityResDBProjectBindingTransition.cs:73-109` commits the
  target active binding while preserving existing generated state. Its
  quiescence check at `150-187` checks requests, claims and Service lease but
  does not resolve an existing import queue.
- `Editor/Watch/UnityResDBImportQueueV2.cs:418-423` always selects the one fixed
  queue root. `ReadHead` at `589-597` rejects the preserved head if its prior
  project/instance/configuration identity differs from the new formal binding.
  After Initialize reports a committed capture-enabled v2 binding, the next
  in-scope callback therefore returns `Failed` with
  `queue_persistence_failed:InvalidDataException`. Old data is preserved, but
  the new binding cannot capture without an undeclared delete/move/migration.
- The generated transition fixture in
  `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProjectBindingAdmissionContractTests.cs:423-505`
  creates this old-identity queue and verifies preservation, but never captures
  under the new binding afterwards. The `12/12` result does not prove that
  transition-to-capture boundary. This violates frozen S1 transition usability
  and S3 enabled-capture behavior. It is a source-candidate P1, not a current
  deployed-product BLOCKER.
- File locations above are relative to `Packages/com.rice.unity-resdb/`.

### Other frozen boundaries verified and limits

- Shared settings authority and `unity_resdb_instance_v1` implementation span
  Editor, Service, Worker-facing configuration and Sidecar. v2 compatibility
  fingerprint, actual-record digest and enablement-cache invalidation remain
  distinct. Initialize commits before readiness; matching adoption is
  idempotent, Retry is bounded/shared and does not request an index.
- Formal capture retains four outcomes, durable head/observation order and no
  legacy activation/notifier prerequisite. Production Query Manager/broker and
  ordinary named-pipe transport retain same-copy sharing, different-copy
  isolation and old-binding rejection.
- Attempt 7 host lifetime and immediate shutdown/Pause regression are accepted
  statically: no-baseline host stays alive without source-root resolution,
  watcher, Worker or index request; existing EditorClosing plus Stopped/no
  Worker controls normal exit. Cancellation, close, Pause/Stop, lease, broker
  and single-owner boundaries remain intact. The Attempt 6 Harness selector
  guard and separate actual production/Harness compilation boundaries remain.
- NOT RUN: restore/build/selector/wrapper rerun, source reconstruction, process
  operations, Unity compilation/Unity MCP, installed Runtime, actual Initialize/
  Retry/transition/callback, live query, FixtureProject/private resources,
  Full Rebuild/index, performance, full regression and release acceptance.
  No source/card/config/evidence mutation, staging, commit, push or cleanup.
  TASK-067 C1 remains `INCONCLUSIVE / PARTIAL / NOT ADMITTED`.
- Elapsed at final evidence checkpoint: `529515 ms`. Target300 was exceeded;
  the 600-second hard total was respected. No new check or repair was started.
- Completed: initial frozen S1-S4 source review plus Attempt 7 lifetime and
  immediate shutdown/Pause regression, with one P1 finding.
- Next actor: `User/Planner`.
- Next action: decide the queue-ownership/transition contract, such as distinct
  target-owned queue location or explicit refusal/migration disposition,
  before authorizing repair. Do not auto-dispatch Coder.

## Planner Attempt 7 Review Disposition - 2026-10-06

- The independent report is received and preserved above. Attempt 7 Coder
  `PASS / COMPLETE`, `12/12 + 6/6`, successful owned cleanup and reviewed
  host-lifetime repair remain valid; they cannot upgrade the overall task over
  the P1. Current frozen functional verdict is `FAIL`, evidence `COMPLETE`.
  Task stays `DOING` awaiting User's design/repair decision, writer `none`.
- This is an ownership/transition contract boundary, not permission for another
  timeout/identity bypass or a queue-deletion workaround. Align retained old
  data versus target-owned capture, supported transition/refusal behavior and
  a production capture-after-transition assertion before a repair dispatch.
  Parent has not repeated the tests, source reconstruction or code review.
- Prior Results, parent C1, protected local state and operational exclusions
  remain unchanged. No automatic Attempt 8, Runtime/Unity/index or publication.
- Completed: one frozen review report and current handoff recorded.
- Next actor: `User/Planner`.
- Next action: decide the queue-ownership/transition design; a repair requires
  a new explicit bounded authorization in this coherent task.
- Dispatch status: `attempt7_transition_queue_design_decision_required`;
  writer `none`.

## Planner Development Explicit-Reset Policy Frozen - 2026-10-06

- User clarified that this is unreleased development with no large deployed
  user base, accepted abandoning/overwriting incompatible old queues, and
  approved documenting the development explicit-reset policy. The earlier
  proposed per-binding isolation/retention design is not selected.
- Workflow and both binding/import-queue contracts now define one fixed queue,
  explicit incompatible transition/reset, no old-queue migration requirement,
  complete effective-state reset and production capture/reader closure. Matching
  Initialize, normal startup/query/MCP, Retry and enablement-only changes retain
  the queue. Ownership/path/quiescence and current-format integrity remain.
- Settings/logical identity, source resources, installed Runtime, published
  generations/databases, canonical binding history and immutable evidence are
  not reset targets. If pending observations are discarded or application
  continuity is lost, require a separately authorized baseline/rebuild without
  an implicit command or a false caught-up claim.
- Pre-destructive refusal preserves state. Once reset is explicitly admitted,
  old development queue loss is accepted, not a promise of lossless rollback.
  Reset/commit faults keep their initiating reason and cannot report success or
  consume partial state. A later Service readiness failure is separate and
  cannot trigger another queue reset. Exact implementation/attempt admission
  remains the next source stage, not a real-project cleanup authorization.
- Current S1/acceptance and the pending transition fixture target are revised
  before any repair. Only the retired incompatible-queue retention expectation
  changes; preserve other identity/commit/producer/consumer assertions, primary
  twelve/adjacent six and accepted lifetime regressions. Recheck is the original
  transition-to-capture P1 and immediate reset/commit/normal-retention regression,
  not another full S1-S4 audit. The unchanged unreleased task objective stays in
  TASK-069; no released wire/hash/identity compatibility promise is changed.
- Original Coder Attempts 1-7, frozen Verifier FAIL/P1, executed snapshots and
  historical decisions remain immutable. Policy adoption alone neither closes
  the P1 nor changes overall acceptance; reset implementation/validation is
  `PENDING`. No new attempt allowance or role dispatch is inferred.
- Completed: workflow, contracts, current acceptance and parent/roadmap aligned
  to the approved development-reset policy, documentation only.
- Next actor: `User/Planner`.
- Next action: explicitly authorize a bounded coherent source/generated repair
  and subsequent stable-pass finding-only Verifier under this revised contract.
- Dispatch status: `development_reset_policy_frozen_awaiting_repair_authorization`;
  writer `none`.

## Planner Development Reset Attempt 8 Authorized - 2026-10-06

- User authorized the bounded source/generated repair against the already
  frozen explicit-reset revision. This one serial authorization includes the
  sole-writer `resdb.coder.deep` and stable-complete-PASS-only independent
  `resdb.verifier.deep` finding recheck, not live reset or another attempt.
  Prior Attempts 1-7 and review/decision history remain immutable.
- The coherent implementation boundary is existing explicit Initialize/
  binding transition, fixed development queue and its reusable application
  progress, plus the production-backed transition fixture. Source inspection
  confirms both the queue and the production incremental sink use sequence-keyed
  fixed roots; resetting only the queue head would not clear old effective
  acknowledgement/recovery progress. No new queue namespace or tracking ID.
- Resettable production-layout state is limited to the owned
  `Library/ResDB/control/import-queue-v2` queue and reusable
  `Library/ResDB/service/external-v1/runtime/incremental-v2` application state.
  The latter's intents/outcomes are active sequence-recovery state, not authority
  to delete Worker result/lifecycle receipts, generation manifests/databases,
  publication markers, task/validation evidence or unrelated runtime files.
  Resolve and validate exact contained targets before any owned generated reset;
  preserve lock/ownership safety for the complete destructive window.
- Allowed implementation edits, relative to `Packages/com.rice.unity-resdb/`:
  `Editor/Control/UnityResDBProjectBindingTransition.cs`;
  `Editor/Control/UnityResDBExternalControlStore.cs` only for existing explicit
  Initialize/transition wiring and matching-binding no-reset behavior;
  `Editor/Watch/UnityResDBImportQueueV2.cs` only for directly necessary reset/
  ownership/lock helper reuse and normal producer safety;
  `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildImportQueueV2.cs`
  only for reset-aware existing queue/progress consumption;
  the same directory's `FullRebuildIncrementalProduction.cs` only for reusable
  application-state reset/admission, not indexing routes or publication design;
  and `ProjectBindingAdmissionContractTests.cs` only for the renamed transition
  group and directly necessary owned fixture/fault setup. Minimal private/shared
  helpers remain in these existing files. Do not change Program, projects,
  wrapper, locks, identity/record/wire schemas, codecs or normal query protocol.
- Implement explicit incompatible transition/reset under existing binding,
  queue and application/Service ownership primitives. No active reader/writer,
  Worker or request/claim may overlap. Unknown ownership, unsafe/reparse path or
  active use refuses with its reason. Reuse source/target binding validation;
  do not bypass queue identity or reinterpret old bytes. Matching Initialize,
  Retry, startup/query and enablement-only changes must retain current state.
- Reset complete effective old state, prepare a canonical target-owned usable
  queue and atomically commit the target record only after successful reset
  preparation. Stale old-binding capture/application must not recreate or claim
  the old head/progress after admission. Before destructive work, refusal leaves
  state unchanged; afterwards queue loss is accepted but partial-reset/commit
  faults cannot report success/ready/current or consume partial data. Keep the
  initiating error; no claimed multi-file atomicity/lossless rollback, new
  persistent ready/reset controller or silent recovery loop.
- Preserve authoritative settings/identity and exact prior configuration history,
  published generations/databases and immutable evidence. Discarded pending
  state or lost application continuity requires baseline/rebuild, never a false
  caught-up claim or automatic index. A later Service failure preserves adopted
  target state and cannot reset its newly captured observations again.
- The generated transition group must prove the original P1 is closed by the
  actual production writer and Service reader after reset; old observations,
  acknowledgements, fences and reusable application state do not become new
  progress. Include directly adjacent normal matching/enablement retention,
  pre-reset ownership/active-use refusal, destructive/commit initiating-failure
  boundaries and no implicit index. Replace only the expressly retired old-queue
  retention expectations; preserve all unaffected assertions, primary12/adjacent6
  and Attempt 7's real readiness/lifetime/close/cancellation boundaries.
- Exactly one unchanged wrapper is allowed:
  `./Run-Contract-Tests.ps1 -Selector focused-project-binding-admission -RunId <owned-attempt8> -HardTimeoutSeconds 600`
  from the existing scripts directory. Pinned SDK `10.0.300`; serial Harness
  locked restore/real-reference build/five-output provenance, production Sidecar
  locked restore/real-reference build/five-output provenance, then Harness12+6.
  Preserve graph-local artifacts/environment, single-node/no shared compilation
  and all ten locks. First build/test/drift/timeout/evidence/cleanup failure stops;
  no retry, second invocation, extra diagnostic build/test or automatic Attempt 9.
- Validation preparation/execution/evidence/report total is hard600 seconds,
  final60 reserved for report, with a retained monotonic start. Archive exact
  pre-validation card bytes/SHA before invocation because the card is a source
  digest input. After Result, reconstruct executed source once using unchanged
  code plus that archive, not mutable current card; preserve original digest.
  Receipt read cap64KiB, card/archive cap128KiB. Do not rewrite receipts/digest
  wrapper or historical evidence. Append one compact immutable Result with exact
  paths, commands/exits, counts, source/card/lock/receipt/cleanup/time bindings,
  original error, NOT RUN and writer release; consume allowance `1/1`.
- Only a stable functional PASS with complete bound evidence and owned cleanup
  admits one separate read-only Verifier automatically. Recheck only the prior
  transition-to-capture P1 and immediate reset/commit/normal-retention regression,
  using unaffected accepted review evidence rather than repeating all S1-S4.
  Target300/hard600 seconds including preparation/report; no command rerun,
  source/card/evidence write or Coder contact. Return findings once to Planner.
- Parent waits without inspecting changing code, adding work or parallel review.
  No real Fixture/consumer/private resources, Unity/MCP, actual Initialize/reset/
  callback, Runtime/process operation, index/Full Rebuild, performance, other
  suites/full regression, AIServer, stage/commit/push or protected cleanup.
  Wrapper-owned generated fixtures are the sole execution/reset exception.
  TASK-067 C1 remains `INCONCLUSIVE / PARTIAL / NOT ADMITTED`.
- Completed: Attempt 8 scope, one validation allowance and serial recheck frozen.
- Next actor: `resdb.coder.deep`.
- Next action: claim writer on start and return stable bounded Attempt 8 evidence.
- Dispatch status: `attempt8_development_reset_authorized_coder_pending_start`;
  writer `none` until successful start.

### Coder Result - Attempt 8 - 2026-10-06

- Branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. Attempt 8 edited only this card,
  `Editor/Control/UnityResDBProjectBindingTransition.cs`,
  `Editor/Watch/UnityResDBImportQueueV2.cs`, and Project Service
  `FullRebuildImportQueueV2.cs`, `FullRebuildIncrementalProduction.cs` and
  `ProjectBindingAdmissionContractTests.cs`. It implemented the frozen explicit
  development reset, lock-held current-binding checks, owned queue/application
  validation and the production-backed transition fixture. The final static
  pass also made unknown observation files refuse reset and bound a fence to its
  deterministic canonical head. Unrelated dirty/protected state was preserved.
- The one authorized wrapper used pinned SDK `10.0.300`. Logical graph steps and
  exits were: Project Service locked Harness restore (`0`); Project Service
  `Release/win-x64 --no-restore --no-incremental --disable-build-servers
  -maxcpucount:1 -p:UseSharedCompilation=false
  -p:BuildProjectReferences=true` Harness build (`0`); Sidecar locked Production
  restore (`0`); Sidecar production real-ProjectReference build with the same
  build controls (`0`); then the Harness `focused-project-binding-admission
  --project-root <owned-synthetic-project> --run-id
  task069-coder-attempt8-20261006` dispatch (`1`). Both builds reported `0`
  warnings and `0` errors; all five expected outputs in each graph passed owned
  descendant and provenance checks.
- Primary fixtures were `11/12`. The sole failure was
  `explicit_transition_resets_development_queue_and_preserves_commit_boundary`:
  `InvalidOperationException: Unknown observation ownership was changed or
  accepted by the reset.` This is the canonical initiating error. The primary
  assertion gate returned before the sole adjacent suite, so adjacent is `0/6
  NOT RUN`, not failed. No retry, diagnostic build/test, repair, Attempt 9 or
  Verifier began.
- The exact pre-validation card archive is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task069-coder-attempt8-20261006/task-card.pre-validation.md`,
  `119240` bytes, SHA-256
  `4c46afadf7ef51035c30de560b77839e2c95d316b3c14c0115ce5417bc66cb4d`.
  The precomputed and receipt-bound 303-file execution source digest is
  `71ca68ca83bd99085f9bf53f482251c16c4cab1a3673f69792b09addfaeb2e3a`.
  The bounded canonical `result.json` is `948` bytes, SHA-256
  `c3830e3bd3c877af00e87b6e426ab2996e4be337d3dd4b0eaa943fe7c44b224b`;
  it reports `failure`, wrapper duration `36173 ms`, cleanup `removed` and
  cleanup error `none`. The owned run is absent while its evidence remains.
- All ten protected lock digests matched before and after execution: Project
  Service production `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  and Harness `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`;
  provider lock `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Aggregator production `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  and Harness `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`;
  YAML Provider Harness `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  and production `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`;
  Stable Reader Harness `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  and production `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`;
  Sidecar `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Validation preparation began at `2026-10-06T12:46:00.1258810Z` from retained
  monotonic timestamp `10764908577086` at frequency `10000000`. The wrapper
  receipt duration was `36173 ms`; bounded receipt/archive/lock/cleanup evidence
  reached `134285 ms` total. These are orchestration timings, not product startup,
  Full Rebuild or performance claims.
- Attempt verdict: `FAIL`; evidence status: `PARTIAL`. Both source-bound build
  graphs and cleanup are proven for the executed snapshot, but focused behavioral
  acceptance failed and the adjacent suite did not run. Unity compilation,
  installed Runtime, real-project Initialize/reset/import/callback, MCP, private
  resources, Full Rebuild/index, performance, release acceptance and full
  regression remain `NOT RUN`; TASK-067 C1 remains unchanged.
- Completed: the authorized Attempt 8 implementation, single wrapper and bounded
  failure evidence report are finished. Writer ownership is released.
- Next actor: `User/Planner`.
- Next action: assess the focused transition-fixture failure and decide whether
  to authorize a separately bounded next step; do not start Verifier or Attempt 9.
- Post-Result reconstruction ran exactly once over the 303 executed source paths,
  substituting the archived card bytes for the mutable card. It reproduced
  `71ca68ca83bd99085f9bf53f482251c16c4cab1a3673f69792b09addfaeb2e3a`
  exactly at monotonic total `252547 ms`; no source, wrapper or receipt changed.

## Planner Attempt 8 Failure Intake - 2026-10-06

- Stable Coder handoff received with writer released. Functional verdict is
  `FAIL`, evidence `PARTIAL`: primary `11/12`; sole adjacent `0/6 NOT RUN`.
  The initiating transition assertion is preserved verbatim in the Coder
  Result and receipt. Both actual-reference build graphs and their five-output
  provenance checks passed per the immutable Coder Result; this intake does
  not repeat compilation, tests or source review.
- Bounded receipt and archived-card sizes/digests independently match that
  Result. Receipt binds the 303-file execution digest and reports `failure`,
  `36173 ms`, cleanup `removed` / error `none`. The retained one-time
  archive-substituted reconstruction record matches the same execution digest.
  Mutable card updates are not substituted for the archived execution identity.
- Branch/HEAD remain unchanged and staging is empty. The pre-existing frozen
  history prefix matches its pre-dispatch digest. Current metadata/Next are
  synchronized; authorization and Coder Results remain immutable.
- Independent finding-only review is `NOT ADMITTED`; no new finding, root-cause
  conclusion, retry or repair is generated by this administrative intake.
  The prior source-candidate P1 is not closed. This generated-fixture failure
  is not evidence of live-project data loss.
- TASK-067 C1 remains `INCONCLUSIVE / PARTIAL / NOT ADMITTED`. No real queue
  reset, Unity/MCP, Runtime, resource, index/Full Rebuild or Git publication ran.
- Completed: bounded failure intake and parent/roadmap handoff synchronized.
- Next actor: `User/Planner`.
- Next action: decide a bounded attribution or a separately authorized next
  attempt; do not dispatch Verifier or resume live C1 from Attempt 8.
- Dispatch status: `attempt8_failed_partial_user_decision_required`;
  writer `none`.

## Planner Attempt 8 Attribution - 2026-10-06

- Read-only source tracing found `ReadHead()` rejects generated `foreign.json`
  as an uncommitted observation before the reset-specific unowned-observation
  check. The fixture expected that later message; its combined assertion
  short-circuited before preservation checks. No rerun or write occurred during
  attribution. Attempt 8 stays `FAIL / PARTIAL`; the prior P1 is not closed.

## Planner Fixture Alignment Attempt 9 Authorized - 2026-10-06

- User authorized only the unknown-observation assertion in
  `ProjectBindingAdmissionContractTests.cs`: expect the exact first `ReadHead`
  refusal and separate reason/preservation diagnostics. Keep every protection
  predicate, primary12/adjacent6 and lifetime boundary. No production edits.
- Allowance `0/1`: `./Run-Contract-Tests.ps1 -Selector
  focused-project-binding-admission -RunId <owned-attempt9>
  -HardTimeoutSeconds 600`. Retain pinned SDK, two actual-reference locked
  graphs, ten locks and five outputs each. Total preparation/execution/report
  hard600s; reserve final60s. First failure stops; no retry or Attempt 10.
- Archive exact pre-validation card; reconstruct once after Result with that
  archive substituted. Receipt/handoff reads cap64KiB; card/archive cap128KiB.
  Use a compact card index and full new owned `coder-handoff.json` report;
  preserve all existing history/evidence. No reporting-content omission.
- Stable `PASS / COMPLETE` admits a fresh `resdb.verifier.deep` finding-only
  review of original transition/capture P1 plus immediate reset/commit/normal
  retention regression. Reuse accepted S1-S4 evidence; no test rerun/full audit.
- Both subagent starts are authorized. No real reset, Unity/MCP, Runtime,
  resources, index/Full Rebuild, extra suites or Git publication. C1 unchanged.

### Coder Result - Attempt 9 - 2026-10-07

- Edited only this card and the unknown-observation assertion in
  `ProjectBindingAdmissionContractTests.cs`: the fixture now expects the exact
  first `ReadHead` refusal and reports reason/admission separately from unchanged
  preservation predicates. Production sources, wrapper, locks and other cases
  were not edited.
- The sole run `task069-coder-attempt9-20261007` used SDK `10.0.300`; serial
  locked Harness restore/build and production Sidecar restore/real-reference
  build all exited `0`, each build had `0` warnings/errors, and all five outputs
  per graph passed provenance. Primary `12/12`; sole adjacent `6/6`.
- Receipt `result.json` is `660` bytes, SHA-256
  `b1b6011144855d41858b15123a31817e5f33dfebd4e84b1d635bd07232c92ad2`;
  it binds 303 sources at
  `ca380fa900666bebb2327f1b781874a7632c0c169015fc320a14a5c1f9ac3e99`,
  reports `37331 ms`, original error `none`, cleanup `removed`/`none`. All ten
  Attempt 8-indexed lock digests matched before/after. The exact card archive is
  `127923` bytes, SHA-256
  `0ed74b13027cf744836c98654da557ab996e577669b000d041c545ab0fb91216`.
- Full identities, commands, timings, limits and `NOT RUN` gates are in the
  completion-sealed owned handoff below. TASK-067 C1 remains unchanged.

#### Attempt 9 Completion Seal

- Functional verdict `PASS`; evidence `COMPLETE`; writer released. Full handoff:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task069-coder-attempt9-20261007/coder-handoff.json`,
  `13808` bytes, SHA-256
  `7ccdc7ec06cabdb97bf3b50e782bebec4b3ef48244150af1485b9a8be3daa436`.
- The one archive-substituted reconstruction matched the executed digest. Next
  actor is `resdb.verifier.deep` for the authorized finding-only review; no rerun.

## Planner Attempt 9 Intake - 2026-10-07

- Stable `PASS / COMPLETE` admitted: receipt/archive/handoff/fixture and ten
  locks match; prior history is unchanged. Execution identity remains bound to
  the archived card, not subsequent review metadata.
- Writer `none`; independent deep review covers only original P1 and adjacent
  reset/commit/retention. No rerun, new repair, live reset or Git publication.

## Planner Source Closure - 2026-10-07

- Verifier `PASS / COMPLETE`, original P1 `CLOSED`, no new immediate findings.
  Full report: `.codex-artifacts/unityresdb-validation/evidence/project-service/task069-coder-attempt9-20261007/verifier-handoff.md`,
  `5268` bytes, SHA-256 `2af3945671f221e9976dd9160a6633ab135771ca4b4981612624d1af5a0b02a6`.
- Warning: `358032 ms` exceeded target300, respected hard600. Source/generated
  `DONE` combines prior accepted review with this finding-only closure.
- Completed: source closure recorded. Next actor: `User/Planner`.
- Next action: align TASK-067 C1 separately; no live/reset/Git gate opens.
