# TASK-058: Full Rebuild v1 product closure

## Status

DOING

- Parent tasks: `TASK-021`, `TASK-022`, `TASK-023`, `TASK-024`, `TASK-025`, `TASK-051`, `TASK-055`, `TASK-056`, `TASK-057`
- Roadmap capability: one user-facing Full Rebuild product path
- Active actor: `User/Planner`
- Active writer: `none`
- Execution mode: formal session, serial Coder -> Verifier

## Objective

Close the first user-facing Full Rebuild product boundary as one continuous
route. Full Rebuild creates an immutable, queryable, verifiable and atomically
published resource-relation generation for an explicit scope and versioned
coverage policy. It must preserve source-epoch convergence, graph semantics,
failure atomicity, cancellation, cleanup, old-generation continuity and the
`<=600s` representative 100k+ resource product target.

The product has one Full Rebuild entry. The word Fast is not a second product
path or user-visible mode. Forensic Capture remains an explicitly selected
diagnostic operation and is neither a prerequisite nor performance evidence for
Full Rebuild.

## Frozen v1 coverage

- `.meta` identity and required structured fields remain fully validated.
- Ordinary allowlisted Unity YAML uses its production single-stream route for
  parsing, required evidence and stability checks.
- `.cs`, `.shader` and `.lua` are `code_target` identity-only resources; their
  source bodies and dynamic/configuration references are not parsed.
- Ordinary binary and other non-parseable resources are `opaque` or
  `meta_only` according to the existing versioned contract.
- Large Unity YAML is not parsed in v1. It must be explicitly represented as
  `deferred` with a versioned reason such as `large_yaml_policy_disabled`; it
  must not be silently omitted, mislabeled as ordinary YAML or presented as a
  complete outgoing-dependency result. Its identity/search visibility and
  query-level incompleteness behavior must be frozen before implementation.
- The effective scope, roots, excludes, provider registry, coverage policy,
  schema versions and route decisions are part of the generation binding.

## Continuous route

```text
explicit Full Rebuild request
  -> project/runtime/scope admission
  -> Watcher and source epoch
  -> zero-content initial inventory
  -> identity-only, ordinary YAML and deferred-large-YAML routes
  -> bounded Aggregator and SQLite candidate
  -> zero-content final inventory and convergence proof
  -> coverage, identity, receipt and database validation
  -> atomic generation publication
```

The route must not silently start the legacy Worker, fall back to Forensic
Capture, publish a partial candidate, or alter the configured scope to meet a
time limit.

## Scope

- Full Rebuild command/profile/result identity and coverage-policy contract.
- Project Service admission, external control handoff and production Worker
  route that are used by the single user-facing entry.
- Source-epoch, Watcher, route ownership, candidate validation, SQLite
  publication, recovery and cleanup boundaries.
- Generation/query completeness reporting for indexed, identity-only, opaque,
  deferred, unsupported, missing-meta and failed inputs.
- Repository-generated contract fixtures and the bounded FixtureProject gate.
- One separately authorized representative-project Full Rebuild after all
  synthetic and FixtureProject gates pass.

## Constraints

- Do not create a second Fast/Legacy user path. Internal implementation names
  may be migrated to `full_rebuild_v1`, but existing evidence identities must
  not be relabeled without an explicit schema/migration boundary.
- Do not use Forensic Dataset capture as a prerequisite, fallback or product
  performance evidence.
- Do not parse large YAML in v1. Do not silently discard it; preserve the
  explicit deferred coverage and query-completeness contract.
- Do not weaken `.meta` validation, ordinary YAML semantics, source epoch,
  cancellation, ownership, capacity, atomic publication or old-generation
  continuity.
- A failed, cancelled, drifted, incomplete or cleanup-uncertain run must not
  publish a valid generation. A first-build failure leaves the project
  `not_ready`; a replacement failure preserves the prior generation.
- The `<=600s` target is an independent product-performance gate. It must be
  measured with phase-level inclusive/exclusive timing and resource telemetry;
  it must not be achieved by reducing coverage or extending scope silently.
- Coder and Verifier do not launch or create Unity projects, start background
  Unity validation, or control Unity/MCP processes. If required Unity MCP is
  unavailable, notify User and stop at that gate.
- Representative resources, Unity/MCP operations, Runtime deployment and the
  one operational Full Rebuild require a distinct User authorization gate.
- Do not query AIServer Memory or Wiki unless User explicitly requests it.
- Do not treat Git or staging state as a product acceptance gate. Preserve
  unrelated local changes and protected FixtureProject/Library/ResDB state.
- Do not run full regression by default, retry a failed operational run, or
  expand the task into large-YAML implementation.

## Non-goals

- Implementing the large-YAML parser or v4 production activation.
- Building or retaining a second legacy/fast user-facing command.
- Full Forensic Dataset capture, Dataset route-evidence backfill or private
  resource archival.
- Unity importer parity, AssetDatabase dependency parity or Lua dynamic/config
  reference parsing.
- Runtime/Unity MCP version upgrades unrelated to the Full Rebuild route.

## Acceptance criteria

- [ ] One versioned `full_rebuild_v1` command/profile/result and coverage policy
      are bound end to end; no user-facing Fast/Legacy split remains.
- [ ] The v1 coverage matrix and deferred large-YAML state/reason are emitted
      in canonical, query-visible generation evidence.
- [ ] Generated fixtures prove ordinary YAML, `.meta`, code-target,
      opaque/meta-only, deferred-large-YAML, missing-meta, unsupported,
      source drift, cancellation and publication failure behavior.
- [ ] Production route evidence is produced by the actual route owner, not by
      fixture-only manufactured facts or sanitized substitute decisions.
- [ ] Source epoch converges with bounded Watcher rounds and zero-content
      initial/final inventories; drift or non-convergence fails closed.
- [ ] Candidate, coverage, SQLite integrity, receipt, generation manifest and
      active pointer close atomically; old-generation continuity and cleanup are
      proven for replacement failure.
- [ ] Search, Dependencies and References accuracy is compared against a fixed
      golden corpus. Deferred large-YAML queries expose incompleteness rather
      than returning a false complete result.
- [ ] Query latency and Full Rebuild phase timings are recorded separately;
      the representative 100k+ resource product target is `<=600s` without
      coverage reduction.
- [ ] After the synthetic and FixtureProject gates pass, one separately
      authorized representative-project run is completed or recorded as an
      explicit bounded failure; no automatic retry follows.

## Verification

- Exact focused contract entry: repository locked runner with the new
  `focused-full-rebuild-v1` selector, or the exact equivalent frozen by Coder
  before the first run.
- Adjacent checks: Source Epoch, identity-only, ordinary-YAML, projection and
  integrated route-evidence focused suites.
- Expected duration: each generated attempt `<=600s`; stop on the first build,
  selector, ownership, evidence, cleanup or source-drift failure. The
  representative operational run uses its separately authorized bounded
  budget and is never retried automatically.
- No Unity/MCP, Runtime deployment or representative-resource read occurs in
  the generated implementation attempt. Those are later gates with explicit
  User authorization.
- Verifier reviews only a stable Coder snapshot and the declared evidence,
  remains read-only, and returns one consolidated frozen verdict.

## Gate classification

- Functional hard gates: coverage semantics, route identity, source epoch,
  graph/query correctness, fail-closed behavior, publication atomicity,
  cleanup/ownership and old-generation continuity.
- Product-performance gate: representative Full Rebuild target `<=600s`, with
  phase and resource evidence; exceeding it is not masked by partial output.
- External prerequisites: supported Runtime identity, Project Service route,
  required Unity/MCP connection when the operational gate is reached, and
  explicit User authorization for representative resources.
- Evidence warnings: Forensic Capture remains diagnostic, large YAML is
  deferred in v1, and full regression is reserved for release convergence.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Result

Coder appends an immutable Result naming changed files, contract identities,
focused commands, fixture counts, performance/phase evidence, original
errors, cleanup and remaining risks. Verifier appends one read-only frozen
Verdict without modifying source, evidence or task history. Preserve every
attempt and do not replace an earlier result.

## Next

- Actor: `User/Planner`
- Action: review this continuous scope and authorize dispatch to
  `resdb.coder.deep`; after a stable Coder Result, hand off serially to
  `resdb.verifier.deep`. Representative Unity/resource execution still needs
  its own explicit authorization.
- Gate: no implementation, Unity/MCP operation, Runtime deployment or
  representative Full Rebuild is authorized by task creation alone.
- Dispatch status: `awaiting_user_authorization`

## Coder Result: attempt-1 / run-20260924-full-rebuild-v1

- status: `PARTIAL`
- source_base_sha: `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`
- branch: `codex/resdb-development`
- changed_files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`
  - `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/IdentityOnlyAssetReader.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProductionRoutes.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/GlobalCapacityGovernor.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildV1ContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlProtocol.cs`
  - `docs/contracts/fast-full-rebuild-v1.md`
- implementation_summary: added the canonical Full Rebuild command alias and a deferred-large-YAML policy boundary while retaining internal Fast receipt identities for compatibility; added a focused deferred coverage fixture and selector.
- validation:
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-v1 -HardTimeoutSeconds 600` -> `1` (restore passed; Release/win-x64 build failed; selector NOT RUN).
  - original_error: `CS0103` in `IndexWorkerProductionRoutes.cs(83,13)`: `ownerHint` was referenced before being declared in the newly added deferred route branch.
- not_run: focused-full-rebuild-v1 selector, adjacent Source Epoch/identity-only/ordinary-YAML/projection/integrated route suites, Unity/MCP, Runtime deployment, representative resources, Full Rebuild operational run, full regression, Git staging/commit/push.
- protected_state: preserved; no Git staging, commit, push, Unity/MCP operation, or FixtureProject/Library/ResDB cleanup was performed.
- next_handoff:
  - owner: `User/Planner`
  - action: inspect and authorize a new bounded attempt after correcting the compile error; do not treat this snapshot as Verifier-ready.
  - gate: `build_failed_first_attempt`
  - dispatch_status: `blocked_pending_planner_decision`

## Coder Result: attempt-2 / run-20260924-full-rebuild-v1-151649613Z

- status: `PARTIAL`
- source_base_sha: `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`
- branch: `codex/resdb-development`
- source_snapshot:
  - task_card_sha256: `ead5e69c07d637b334c2507f23ac066caa33a29f51875b98a6fd1cb58196c51f`
  - `IndexWorkerProductionRoutes.cs` sha256: `04bf0a7f38d7ef773c58fb963578c10aec46d10f86863621c85ad55a1066664`
  - `SourceEpochProductionWorkerSession.cs` sha256: `36ff8ef79eb762cb4689409a5465935902fcf9613b06e1f3c1aa12382a20a0b`
- attempt_delta: corrected the Attempt 1 `ownerHint` declaration-order compile defect in `IndexWorkerProductionRoutes.cs`; no new policy or route scope was added.
- validation:
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-v1 -HardTimeoutSeconds 600` -> restore `0`, Release/win-x64 build `0`, focused selector `1`.
  - selector count: `Focused Full Rebuild v1 fixtures: 0/1`.
  - original_error: `full_rebuild_v1_defers_large_yaml_with_query_incompleteness` failed because the observed large YAML route was `index_worker/large_yaml_v4`, not `index_worker/deferred_large_yaml`.
  - `git diff --check` -> `0` (only existing line-ending warnings).
- cleanup: generated validation run remained under the repository-owned `.codex-artifacts` tree; no FixtureProject/Library/ResDB evidence or protected local state was removed or staged.
- not_run: adjacent Source Epoch/identity-only/ordinary-YAML/projection/integrated route suites, Unity/MCP, Runtime deployment, representative resources, operational Full Rebuild, full regression, Git staging/commit/push.
- next_handoff:
  - owner: `User/Planner`
  - action: investigate and explicitly authorize the deferred-route admission mismatch; do not treat this attempt as Verifier-ready.
  - gate: `focused_full_rebuild_v1_failed`
  - dispatch_status: `blocked_pending_planner_decision`

## Coder Result: attempt-3 / run-20260925T100029493Z

- status: `PARTIAL`
- source_base_sha: `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`
- branch: `codex/resdb-development`; staging remained empty.
- source_snapshot_sha256: `85609ff0cac8b0cd9bb56a43d4af8dc0fd314db303ae7b71c2bf3e6e6e6804ef` before and after the completed focused selector; locked-file digests did not drift.
- changed_files_this_attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildV1ContractTests.cs` (sha256 `2e9e54986d1843a0c0bd47a843f9feef6b2d285f1e3e7f65575af15e1ebb5159`)
  - `docs/tasks/TASK-058-full-rebuild-v1-closure.md` (append-only Result)
- correction: pass the route observer to the production coordinator and require exactly one identity-only, ordinary-YAML and deferred-large-YAML completed route, with no v4 route. Attempt 2 had passed the observer only to the session factory; its failing route assertion inspected an empty observer list. The production deferred row and `valid_degraded`/`large_yaml_policy_disabled` assertions were already passing before that assertion.
- validation, one owned run and one restore/build:
  - `Invoke-ProjectServiceLockedRestore` (pinned SDK, locked mode) -> `0`.
  - `dotnet build UnityResDB.ProjectService.Poc.csproj --configuration Release --runtime win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBValidationHarness=true` with owned artifacts root -> `0`; 0 warnings, 0 errors.
  - `dotnet UnityResDB.ProjectService.Poc.dll focused-full-rebuild-v1 --project-root <owned-synthetic-root> --run-id <owned-run-id>` -> `0`, `1/1`.
  - `dotnet UnityResDB.ProjectService.Poc.dll focused-source-epoch-worker-gate --project-root <owned-synthetic-root> --run-id <owned-run-id>` -> `1`, `8/9`; first adjacent failure stopped the chain.
  - overall bounded chain -> `1`, elapsed `23360` ms.
- original_error: `fast_handoff_is_strict_canonical_and_v3_remains_distinct: System.InvalidOperationException: Required Fast handoff member was not found.` The adjacent fixture removes `,"require_complete_candidate":true}` by exact text replacement; the added deferred-policy field means that suffix is no longer present. No repair was attempted under this authorization.
- evidence_path: `.codex-artifacts/unityresdb-validation/evidence/project-service/20260925T100029493Z/result.json`; cleanup_outcome: `removed`; cleanup_error: `none`. The owned run directory was removed through the validation workspace finalizer. Pre-existing generated evidence and protected local state were preserved.
- not_run: focused identity-only, ordinary-YAML, projection and integrated route-evidence checks after the first adjacent failure; Unity/MCP, Runtime deployment, representative/private resources, operational Full Rebuild, full regression, AIServer Memory/Wiki, Git stage/commit/push.
- next_handoff:
  - owner: `User/Planner`
  - action: review the adjacent handoff fixture mismatch and decide whether to authorize a separate narrow repair attempt; do not dispatch Verifier from this partial snapshot.
  - gate: `adjacent_focused_check_failed`
  - dispatch_status: `blocked_pending_planner_decision`

## Coder Result: attempt-4 / run-20260925T100658084Z

- status: `COMPLETE` for the authorized focused repair; the wider product gates remain separate.
- source_base_sha: `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`
- branch: `codex/resdb-development`; staging remained empty.
- source_snapshot_sha256: `332d282cd4d60fb9f2890a1233d8b6daa0d7b2cf69ac267ae4ce73177fc35353` before and after validation.
- changed_files_this_attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGateContractTests.cs` (sha256 `cb5e9c7975eb0cf52d98fa15d202f6d80b09723bdd6e1a377975beed4830d561`)
  - `docs/tasks/TASK-058-full-rebuild-v1-closure.md` (this append-only Result)
- correction: the strict handoff fixture parses canonical JSON, verifies `require_complete_candidate` is present and true, then removes that named property without relying on its position. It still requires `index_worker_control_json_invalid` and zero Worker setup for the missing-member case. No production route, schema, policy or other fixture changed in this attempt.
- validation, one owned run:
  - pinned `Invoke-ProjectServiceLockedRestore` with existing lock files -> exit `0`; lock digests unchanged.
  - serial `dotnet build UnityResDB.ProjectService.Poc.csproj --configuration Release --runtime win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBValidationHarness=true` with owned artifacts root -> exit `0`, 0 warnings, 0 errors.
  - `dotnet UnityResDB.ProjectService.Poc.dll focused-full-rebuild-v1 --project-root <owned-synthetic-root> --run-id <owned-run-id>` -> exit `0`, `1/1`.
  - `dotnet UnityResDB.ProjectService.Poc.dll focused-source-epoch-worker-gate --project-root <owned-synthetic-root> --run-id <owned-run-id>` -> exit `0`, `9/9`.
  - `git diff --check` for the changed fixture -> exit `0` (line-ending warning only).
- original_error: `none`; total validation elapsed `22159` ms.
- evidence_path: `.codex-artifacts/unityresdb-validation/evidence/project-service/20260925T100658084Z/result.json`; evidence status `success`, cleanup_outcome `removed`, cleanup_error `none`; owned run directory absent after finalization.
- not_run: other adjacent suites, Unity/MCP, Runtime deployment, representative/private resources, operational Full Rebuild, full regression, AIServer Memory/Wiki, Git stage/commit/push.
- remaining_risk: this focused repair does not establish representative performance or the separately authorized operational product gates.
- next_handoff:
  - owner: `User/Planner`
  - action: serially dispatch `resdb.verifier.deep` for read-only frozen-scope review of the stable Coder snapshot and declared focused evidence.
  - gate: `focused_repair_passed`
  - dispatch_status: `ready_for_verifier`

## Coder Result: attempt-5 / run-20260925T141956981Z

- status: `COMPLETE` for the authorized canonical pre-claim identity repair; wider product gates remain separate.
- source_base_sha: `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`
- branch: `codex/resdb-development`; staging remained empty; no commit or push.
- source_snapshot_sha256: `55ec06713666df8d2398c12817a571b40fd6d50a02211523645b7d8b348fead8` before and after the focused chain; nine locked-file digests did not drift.
- changed_files_this_attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs` (sha256 `2924ecc0af625b91cb72aa00ff53a2aecdd0e61259a95adf709911419dffd379`)
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs` (sha256 `dcfd77e3fefcc0ef315e057c8d287532cd240e53856a74d38ecdf82a98c2ff3d`)
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs` (sha256 `009c711bb6969491a15aabe859d7ecb979819f918fc055a3b91572995c77763e`)
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildV1ContractTests.cs` (sha256 `a99836f8da8dfc9b8b55e945837d0b9fe628fae95864cfd1154d570f08fcdb02`)
  - `docs/tasks/TASK-058-full-rebuild-v1-closure.md` (append-only Result)
- correction: strict lifecycle and Service timing receipts accept canonical `full_rebuild_v1` alongside existing identities. Blocked terminal still requires the Fast result schema; invalid command/job-kind combinations remain rejected. A protocol-shaped canonical command now drives the actual Service pre-claim path through claim, blocked terminal acknowledgement, and Service timing, with request/claim/result hashes and claim retirement asserted.
- validation, one owned run and one restore/build chain:
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-v1 -HardTimeoutSeconds 600` -> exit `0`; pinned locked restore `0`; serial Release/win-x64 build `0` with 0 warnings and 0 errors; focused selector `2/2`.
  - `git diff --check` over the four implementation/fixture paths -> exit `0` (line-ending warnings only).
- original_error: `none`; validation elapsed `32636` ms.
- evidence_path: `.codex-artifacts/unityresdb-validation/evidence/project-service/20260925T141956981Z/result.json`; evidence status `success`, cleanup_outcome `removed`, cleanup_error `none`; owned run directory absent after finalization.
- not_run: a second restore/build chain, other adjacent suites, Unity/MCP, Runtime deployment, representative/private resources, operational Full Rebuild, full regression, AIServer Memory/Wiki, Git stage/commit/push.
- remaining_risk: the focused command fixture uses protocol-compatible canonical control bytes; Unity Editor runtime emission and the wider product gates were not exercised in this attempt. Legacy command behavior remains covered by prior focused evidence, not re-run here.
- next_handoff:
  - owner: `User/Planner`
  - action: review the stable Attempt 5 snapshot and serially dispatch `resdb.verifier.deep` for finding-only pre-claim identity and adjacent receipt review.
  - gate: `focused_canonical_identity_passed`
  - dispatch_status: `ready_for_verifier`

## Coder Result: attempt-6 / run-20260925T144003599Z

- status: `COMPLETE` for the authorized Service timing identity repair; the wider Full Rebuild product gates remain separate.
- source_base_sha: `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`; branch: `codex/resdb-development`; staging empty, no commit or push.
- baseline_source_snapshot_sha256: `55ec06713666df8d2398c12817a571b40fd6d50a02211523645b7d8b348fead8` (Attempt 5 stable snapshot).
- validated_source_snapshot_sha256: `4a27072aa31c9a82b9e3e5f6fd5d492134097e21a8dba57c11aa963aec91f2a9` before and after the sole validation chain; nine locked-file digests did not drift.
- changed_files_this_attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs` (sha256 `24391bf40b1c3abc19fd4df4599d75af88a9a9602cbc65648d1e349db117945d`)
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs` (sha256 `530101e629637376a5969171fc7a606ec0b71dc0e2d7bcc161fe5364cf96988a`)
  - `docs/tasks/TASK-058-full-rebuild-v1-closure.md` (this append-only Result)
- correction: external Service timing now maps `full_rebuild_v1`, compatible `fast_full_rebuild_v1`, and `full_index` to `FirstFull` or `ManualFull`, and `incremental_index` only to `Incremental`. Internal timing still requires canonical absence of all external command fields. The existing pre-claim fixture now checks the production `FirstFull` receipt, legal full/legacy and incremental combinations, both mismatch directions, internal absence, and unchanged terminal lifecycle/ack/claim after diagnostic validation failures. Lifecycle pre-claim behavior and existing assertions were preserved.
- validation:
  - `git diff --check` for the two code/fixture paths -> exit `0` (line-ending warnings only).
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-v1 -HardTimeoutSeconds 600` -> exit `0`; pinned locked restore `0`; serial Release/win-x64 build `0` with 0 warnings and 0 errors; focused selector `2/2`. The timing mapping matrix is included in this selector, so no second focused selector was run.
- original_error: `none`; validation elapsed `17687` ms.
- evidence_path: `.codex-artifacts/unityresdb-validation/evidence/project-service/20260925T144003599Z/result.json`; status `success`, cleanup_outcome `removed`, cleanup_error `none`; owned run directory absent after finalization.
- not_run: second restore/build or adjacent selector, Unity/MCP, Runtime deployment, representative/private resources, operational Full Rebuild, full regression, AIServer Memory/Wiki, Git stage/commit/push.
- remaining_risk: the focused fixture exercises protocol-shaped control bytes and Service receipts, not Unity Editor runtime emission or representative product performance.
- next_handoff:
  - owner: `User/Planner`
  - action: review the stable Attempt 6 snapshot and serially dispatch `resdb.verifier.deep` for finding-only timing identity and adjacent receipt review.
  - gate: `focused_timing_identity_passed`
  - dispatch_status: `ready_for_verifier`

## Verifier Result: attempt-6 finding-only review - 2026-09-25

- Verdict: `PASS` for the Attempt 5 Service timing identity finding and its immediate receipt regression only. The original pre-claim finding remains closed; this is not a Full Rebuild product or performance PASS.
- Evidence binding: branch `codex/resdb-development`, HEAD `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`; read-only source snapshot `4a27072aa31c9a82b9e3e5f6fd5d492134097e21a8dba57c11aa963aec91f2a9` matches the Coder Result and `20260925T144003599Z/result.json`. Both Attempt 6 file hashes match the Coder Result; staging is empty.
- Finding closure: external Service timing accepts `FirstFull`/`ManualFull` only for `full_rebuild_v1`, compatible `fast_full_rebuild_v1`, and `full_index`; `incremental_index` accepts only `Incremental`. Internal timing still requires empty external command fields. The fixture covers legal combinations, both mismatch directions, pre-claim binding, and unchanged persisted lifecycle/ack/claim after diagnostic validation failure. Lifecycle command binding and blocked-result schema checks remain intact.
- Coder evidence: one locked restore and serial Release/win-x64 build exited `0` with 0 warnings/errors; `focused-full-rebuild-v1` passed `2/2`; result status `success`, original error `none`, owned cleanup `removed`. Verifier did not rerun these checks.
- NOT RUN: other adjacent suites, Unity Editor runtime emission, Unity/MCP, Runtime deployment, representative/private resources, operational Full Rebuild, full regression, and performance measurement. The `<=600s` product target remains `DEFERRED`.
- Completed: Attempt 6 finding-only review; no new blocking finding in that scope.
- Next actor: `User/Planner`.
- Next action: decide the next separately authorized product/operational acceptance gate. Do not treat focused evidence as full TASK-058 closure.

## Planner decision: scoped coverage semantics - 2026-09-25

- The generated v1 fixture currently publishes deferred large YAML as `valid_degraded`, while the production Full Rebuild result accepts only a published `valid_complete` candidate and query readiness derives global analysis completeness from that same status. This is a product-semantics conflict, not a request to weaken a test.
- User confirmed that Full Rebuild v1 `valid_complete` means complete for its explicit versioned enabled coverage policy. Large YAML remains individually deferred and queries affected by its missing outgoing relations remain incomplete.
- Compatibility work requires a separate versioned policy/schema boundary. `TASK-059-scoped-coverage-semantics` is the focused child task for the generated production-to-query closure and old-generation compatibility. TASK-058 stays `DOING`; FixtureProject, Runtime deployment, representative resources and performance gates remain unauthorized and `NOT RUN`.
- Next actor: `resdb.coder.deep`. Next action: execute TASK-059's generated implementation and focused verification; after a stable Coder Result, hand off serially to `resdb.verifier.deep` for read-only frozen review.

## Planner progress: scoped coverage closure - 2026-09-26

- TASK-059 is `DONE / PASS_WITH_FOLLOW_UP`: missing required meta now fails
  the scoped production candidate without publication, and the old active
  generation is preserved. The Editor v1/v2 query reader was exercised through
  TASK-060's exact FixtureProject EditMode fixture (`1/1 Passed`, Console Error
  `0/0`), which also closed `PASS_WITH_FOLLOW_UP`.
- The only evidence follow-up is the absence of a standalone fresh Editor
  compile receipt; the loaded assembly was newer than the source changes and
  the exact test passed. No immediate compile-only task is required.
- This is a generated/Editor contract milestone, not Full Rebuild product
  acceptance. Runtime activation, the bounded FixtureProject operational
  gate, representative resources and the `<=600s` performance target remain
  separately gated and `NOT RUN` under this decision.
- Next actor: `User/Planner`. Next action: align and authorize the next
  operational admission stage before any Runtime or Full Rebuild action.
