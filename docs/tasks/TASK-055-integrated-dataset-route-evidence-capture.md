# TASK-055: Integrated Dataset route-evidence capture

## Status

PASS_WITH_FOLLOW_UP

- Parent: `TASK-054`, `TASK-033 Stage B`
- Roadmap capability: integrated representative Dataset capture
- Active actor: `User/Planner`
- Active writer: `none`
- Execution mode: formal session, serial Coder -> Verifier

## Objective

Extend the production representative Dataset capture so that one stable,
read-only source/meta pass establishes both the complete Dataset content locks
and the sanitized production route-admission evidence required by TASK-033
Stage B. This removes the need to reopen the same prefix-dependent sources
after capture while preserving exact route equivalence and fail-closed safety.

This task covers the implementation and generated focused verification only.
It does not authorize a new capture against the representative project.

## Frozen scope

- Preserve the existing `representative-prepare-manifest` command as the
  supported capture entry; do not add a second competing producer.
- Preserve the caller-provided logical roots and production excludes. The
  later operational capture will use the already reviewed `Assets` root and
  `**/AIWork/**` exclude, but this task does not read that project.
- During the same stable source session that establishes each complete source
  lock, evaluate the production YAML prefix admission for true candidates and
  emit a capture-level sanitized receipt.
- Reuse the existing production route owner and the existing
  `resdb-rebuild-projection-route-evidence-v1` record decision shape wherever
  it is sufficient. Any new capture binding must be canonical, versioned and
  explicitly bound to the Dataset receipt, records digest, settings/profile
  digest and effective mode.
- Identity-only and deterministic ordinary-YAML records must not open live
  source content solely for this evidence. Prefix-dependent candidates must
  use the same stable source session as the complete content lock.
- Do not overwrite or reinterpret the existing published Dataset. A later
  capture creates a new owned output directory.

## Required evidence boundary

The capture result must make it possible for TASK-033 Stage B to verify, from
sanitized artifacts only:

- every indexed record is covered exactly once in canonical Dataset order;
- each record decision is `identity_only`, `ordinary_yaml`, or
  `large_yaml_v4` with the correct `not_applicable`, `admitted`, or
  `not_admitted` prefix state;
- the record decision digest is derived from the exact locked Dataset record;
- complete source/meta locks, capture receipt, settings, active profile and
  effective mode all refer to the same capture;
- no raw path, GUID, prefix bytes, private identity, private digest or source
  content is written to tracked files, task text or console output.

## Focused implementation acceptance

Coder must add or update generated fixtures and the focused selector to prove:

1. identity-only and deterministic ordinary-YAML records do not resolve or
   open live source/meta for route evidence;
2. a provider-capable, above-threshold YAML record is admitted only through
   the production v4 route using one stable source session, with the complete
   source digest and final identity checks retained;
3. prefix rejection, `off`/`manual_only`, provider denial, threshold drift,
   source/meta digest drift, GUID mismatch, settings/profile drift and record
   order/coverage errors fail closed;
4. cancellation, timeout, ownership conflict, partial publication and cleanup
   failure do not publish a Dataset/evidence pair or mask the initiating reason;
5. the capture receipt, Dataset manifest/records and route evidence are
   canonical UTF-8 LF JSON with bounded sizes and mutually consistent hashes;
6. existing Dataset manifest fixtures, ordinary single-stream behavior,
   Source Epoch and projection input fixtures retain their original assertions.

## Verification boundary

- One pinned locked restore at most, followed by one serial Release/win-x64
  `--no-restore` build.
- Run only the focused integrated-capture selector if the build succeeds.
- Verifier reviews one stable Coder result read-only and checks the producer,
  binding, publication, cleanup and nearest regressions only.
- Do not run Unity, Unity MCP, Runtime deployment, Index, Full Rebuild,
  representative resources, private Dataset reads or full regression.
- Do not query AIServer Memory/Wiki.
- Stop on the first build, selector, ownership, evidence, cleanup, drift or
  timeout failure. Preserve an immutable `PARTIAL`/`FAIL` result and use a new
  attempt rather than silently retrying.

## Operational handoff after PASS

Only after this task reaches Verifier PASS may Planner create a separate,
explicitly authorized operational capture task. That later task will:

- perform Stage A quiescence/ownership admission;
- invoke `representative-prepare-manifest` exactly once for a new output;
- enforce the reviewed 10-minute target and 60-minute cooperative hard stop;
- preserve the old Dataset and stop on cancellation, drift, I/O or cleanup
  failure; and
- leave TASK-033 Stage B blocked until the new Dataset and evidence pair pass
  independent verification.

## Next

- Owner: `User/Planner`
- Action: decide whether to authorize one narrow repair for post-publication
  Dataset/evidence atomicity and its deterministic failure fixture.
- Gate: do not dispatch Coder, enter Stage B or run operational capture until
  the publication-ordering finding is closed on a new stable snapshot.
- Dispatch status: `awaiting_user_repair_authorization`

## Coder Result - Attempt 1 - 2026-09-24

- Status: `PARTIAL`. The only authorized validation chain stopped after its
  focused selector returned failure. This snapshot is not ready for Verifier
  acceptance and no retry was started.
- Source identity: branch `codex/resdb-development`, HEAD
  `1013562bf98caf2c69c5ae19fb392ded4319f37d`, validation source snapshot
  SHA-256 `c0723b54561fbc15386fbfe6c3e03138242a33dad7be7c155eda10bd30d8bdba`.
- Run ID: `20260924T072225792Z`.
- Changed files in this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeDatasetManifest.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IntegratedDatasetRouteEvidence.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IntegratedDatasetRouteEvidenceContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `docs/contracts/rebuild-projection-gate-v1.md`
  - `docs/contracts/representative-dataset-manifest-v1.md`
  - this append-only task Result.
- Implementation snapshot: stable source/meta reads now retain a bounded YAML
  prefix and candidate meta content in the existing lock pass; indexed route
  decisions are bound to locked records. A versioned capture marker attempts to
  bind the terminal receipt, Dataset, settings, profile, route pair and mode.
  These changes are unaccepted because the focused fixtures failed.
- Validation command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-integrated-dataset-route-capture -HardTimeoutSeconds 600`.
  One pinned locked restore passed with exit `0`; one serial
  `Release`/`win-x64 --no-restore` build passed with exit `0`, warnings/errors
  `0/0`; one focused selector failed with exit `1`. New integrated fixtures:
  `3/6`; adjacent Dataset, ordinary YAML, Source Epoch and projection-input
  fixtures: `39/39`. Wrapper exit code: `1`.
- Original focused errors:
  - `integrated_capture_binds_one_stable_pass_and_canonical_evidence`:
    `The integrated route decisions do not cover the locked Dataset.`
  - `prefix_rejection_and_mode_denial_do_not_publish_a_pair`:
    `The production prefix classifier did not reject generated non-YAML input.`
  - `guid_source_and_settings_drift_fail_closed`:
    `A changed stable meta GUID did not fail closed.`
- Canonical validation evidence: status `failure`, elapsed `43070 ms`, cleanup
  outcome `removed`, cleanup error `none`; bounded evidence file:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260924T072225792Z/result.json`.
- Static checks: `git diff --check` passed; changed PowerShell runner parsed
  without AST errors. No staging, commit or push occurred; the pre-existing
  protected local state and unrelated generated evidence were not modified or
  cleaned by Coder.
- NOT RUN: second restore/build/selector attempt; Unity/MCP; Runtime
  deployment; Index; Full Rebuild; representative resources; private Dataset;
  full regression; AIServer Memory/Wiki; operational capture.
- Remaining risk: the integrated binding and two negative route fixtures do not
  yet satisfy the frozen contract. The successful build and adjacent checks do
  not establish publication safety or Stage B readiness.
- Next handoff: owner `User/Planner`; action review these three focused failures
  and authorize a separate bounded repair attempt if appropriate; gate a stable
  passing source snapshot before `resdb.verifier.deep` performs read-only
  verification; dispatch status `not_dispatched`.

## Coder Result - Attempt 2 - 2026-09-24

- Status: `COMPLETE` for the authorized three-finding repair. One bounded
  validation chain passed; this is a Coder snapshot, not Verifier acceptance.
- Source identity: branch `codex/resdb-development`, HEAD
  `1013562bf98caf2c69c5ae19fb392ded4319f37d`, validation source snapshot
  SHA-256 `ac9cfa61f280d494a1f6ad93b75e71bd9fe72df5eb1314438a70d76ea7577892`.
  The digest was independently recomputed after the run and matched.
- Run ID: `20260924T074425825Z`.
- Changed files in this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IntegratedDatasetRouteEvidence.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IntegratedDatasetRouteEvidenceContractTests.cs`
  - this append-only task Result.
- Repair: compare the projection's semantic route-evidence digest with the
  canonical route object's digest while retaining the separate persisted-file
  digest binding; keep generated Scene prefixes textual throughout the scanner
  probe so production v4 admission or rejection is exercised; preserve the
  pre-scan meta fingerprint while changing only the generated GUID, and require
  the specific GUID mismatch failure.
- Validation command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-integrated-dataset-route-capture -HardTimeoutSeconds 600`.
  One pinned locked restore passed with exit `0`; one serial `Release`/`win-x64
  --no-restore` build passed with exit `0`, warnings/errors `0/0`; one focused
  selector passed with exit `0`: integrated fixtures `6/6`, adjacent Dataset,
  ordinary YAML, Source Epoch and projection-input fixtures `39/39`.
  Wrapper exit code: `0`.
- Canonical validation evidence: status `success`, elapsed `33889 ms`, original
  error `none`, cleanup outcome `removed`, cleanup error `none`; bounded evidence
  file: `.codex-artifacts/unityresdb-validation/evidence/project-service/20260924T074425825Z/result.json`.
- Static checks: `git diff --check` passed; the staged index remained empty.
  Existing protected local changes and generated evidence were not staged,
  cleaned or modified by Coder. No commit or push occurred.
- NOT RUN: second restore/build/selector attempt; Unity/MCP; Runtime
  deployment; Index; Full Rebuild; representative resources; private Dataset;
  full regression; AIServer Memory/Wiki; operational capture.
- Remaining risk: generated focused fixtures and adjacent checks do not prove a
  representative-project capture or operational performance. The producer,
  publication and cleanup boundary still require independent read-only review.
- Next handoff: owner `resdb.verifier.deep`; action review this stable source
  snapshot against the frozen TASK-055 producer, binding, publication and
  cleanup requirements plus nearest regressions; gate Verifier PASS before any
  separate operational capture authorization; dispatch status `ready_for_review`.

## Coder Result - Attempt 3 - 2026-09-24

- Status: `PARTIAL`. The single authorized validation chain stopped at the
  Release build's first failure; no focused selector was started and no retry
  was attempted.
- Source identity: branch `codex/resdb-development`, HEAD
  `1013562bf98caf2c69c5ae19fb392ded4319f37d`, validation source snapshot
  SHA-256 `9e7a62da8212871a0bec909e842a17efbd4d698377aacf5e68087cbff49b5264`.
- Run ID: `20260924T083720558Z`.
- Changed files in this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeCaptureObservability.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeDatasetManifest.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IntegratedDatasetRouteEvidence.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IntegratedDatasetRouteEvidenceContractTests.cs`
  - this append-only task Result.
- Implementation intent: defer terminal success receipt publication until the
  route pair and binding are complete using the canonical pending receipt;
  rollback owned Dataset and route artifacts on post-publication failure; add
  one deterministic post-publication failure fixture. No route/schema/settings
  semantics or prior Result history were changed.
- Validation command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-integrated-dataset-route-capture -HardTimeoutSeconds 600`.
  Locked restore completed before the build attempt. The serial Release/
  `win-x64 --no-restore` build failed with exit `1` and one compiler error;
  focused selector was `NOT RUN`.
- Original error: `RepresentativeDatasetManifest.cs(488,21): error CS0103:
  The name 'routeSettings' does not exist in the current context.` The new
  catch cleanup branch references a try-local value. Canonical evidence status
  is `failure`, cleanup outcome `removed`, cleanup error `none`; evidence file:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260924T083720558Z/result.json`.
- Static `git diff --check` was not rerun after the failed chain. No staging,
  commit or push occurred. Existing protected local state and generated
  evidence were not cleaned or modified by Coder.
- NOT RUN: focused integrated selector; second restore/build/selector;
  Unity/MCP; Runtime deployment; Index; Full Rebuild; representative or
  private Dataset; full regression; AIServer Memory/Wiki; operational capture.
- Remaining risk: Attempt 3 publication lifecycle changes are unvalidated and
  currently do not compile. The original P1 remains open pending a new,
  explicitly authorized repair attempt.
- Next handoff: owner `User/Planner`; action review the original build error
  and authorize a separate bounded continuation if desired; gate any Verifier
  finding-only review on a new stable focused PASS; dispatch status
  `awaiting_repair_authorization`.

## Coder Result - Attempt 4 - 2026-09-24

- Status: `COMPLETE` for the authorized CS0103 repair. The publication
  lifecycle changes from Attempt 3 now have a stable focused PASS.
- Source identity: branch `codex/resdb-development`, HEAD
  `1013562bf98caf2c69c5ae19fb392ded4319f37d`, validation source snapshot
  SHA-256 `fd3afa64cbf15753358fe01c6d1a7c2eed2aec1826aa6c3745f96e0167bb9517`;
  the digest was independently recomputed after validation and matched.
- Run ID: `20260924T084401275Z`.
- Changed files in this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeDatasetManifest.cs`
  - this append-only task Result.
- Repair: moved the route-settings binding declaration outside the `try` block
  so the existing fail-closed cleanup branch can inspect it. Attempt 3's
  two-phase Dataset/route publication, owned rollback and post-publication
  fixture remain unchanged.
- Validation command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-integrated-dataset-route-capture -HardTimeoutSeconds 600`.
  One pinned locked restore passed with exit `0`; one serial Release/
  `win-x64 --no-restore` build passed with exit `0`, warnings/errors `0/0`; one
  focused selector passed with exit `0`: integrated fixtures `6/6`, adjacent
  Dataset, ordinary YAML, Source Epoch and projection-input fixtures `39/39`.
- Canonical evidence: status `success`, elapsed `40942 ms`, original error
  `none`, cleanup outcome `removed`, cleanup error `none`; evidence file:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260924T084401275Z/result.json`.
- Static checks: `git diff --check` passed; staged index remained empty. No
  commit or push occurred. Protected local state and generated evidence were
  not staged, cleaned or otherwise modified.
- NOT RUN: another restore/build/selector; Unity/MCP; Runtime deployment;
  Index; Full Rebuild; representative or private Dataset; full regression;
  AIServer Memory/Wiki; operational capture.
- Remaining risk: this is focused generated evidence only; Verifier must still
  review post-publication cancellation/I/O behavior and nearest publication
  regressions before operational capture is considered.
- Next handoff: owner `resdb.verifier.deep`; action perform finding-only review
  of Attempt 3's publication-ordering finding and nearest regression on this
  stable snapshot; gate operational capture on Verifier PASS; dispatch status
  `ready_for_finding_review`.

## Verifier Result - Attempt 2 frozen-scope review - 2026-09-24

- Verdict: `FAIL` with one P1. Attempt 1's three focused findings are closed by
  the integrated selector `6/6`, with adjacent checks `39/39`.
- Evidence binding: branch `codex/resdb-development`, HEAD
  `1013562bf98caf2c69c5ae19fb392ded4319f37d`, source snapshot
  `ac9cfa61f280d494a1f6ad93b75e71bd9fe72df5eb1314438a70d76ea7577892`, run
  `20260924T074425825Z`, evidence status `success`, cleanup `removed`, staging
  empty, locked restore/build `0/0` warnings/errors.
- P1: `RepresentativeDatasetManifest` publishes the Dataset and completes the
  successful terminal receipt before `IntegratedDatasetRouteEvidence.Publish`.
  A cancellation, timeout, ownership, I/O or publication failure in that last
  step can leave a published Dataset/receipt without a complete
  route-evidence/settings/binding pair; the terminal catch path skips cleanup
  once the capture is marked terminal and published.
- Existing fixtures do not cover the post-`paths.Publish()` failure window;
  source, schema, route-decision, digest-binding and nearest-regression checks
  otherwise remain passing. Verifier changed no source, task card, evidence or
  Git state; Unity/MCP, real Dataset, Runtime, Index and Full Rebuild remain
  `NOT RUN`.
- Next handoff: owner `User/Planner`; action decide whether to authorize one
  narrow repair covering publication ordering, post-publication failure/
  cancellation cleanup and its deterministic fixture; dispatch status
  `awaiting_user_repair_authorization`.

## Planner Authorization - Attempt 3 - 2026-09-24

- User authorized one narrow repair attempt.
- Allowed scope: make Dataset publication and integrated route-evidence
  publication one fail-closed lifecycle; preserve the initiating cancellation,
  timeout, ownership, I/O or publication reason; add only the deterministic
  post-publication failure/cancellation fixture needed to prove the finding.
- Do not redesign route semantics, Dataset schemas, settings/profile binding or
  unrelated fixtures. Preserve Attempt 1, Attempt 2 and Verifier history.
- Validation remains one bounded restore/build/focused chain; first failure
  stops the attempt. No Unity/MCP, real Dataset, Runtime, Index, Full Rebuild,
  operational capture, AIServer Memory/Wiki, Git stage, commit or push.
- Next handoff: owner `resdb.coder.deep`; action implement and validate the
  narrow repair, then append an immutable Coder Result; dispatch status
  `repair_authorized`.

## Planner Handoff - Attempt 3 build stop - 2026-09-24

- Attempt 3 is recorded as immutable `PARTIAL`. The authorized lifecycle
  repair reached the first Release build and stopped on compiler error
  `RepresentativeDatasetManifest.cs(488,21) CS0103`: the catch cleanup branch
  references the try-local `routeSettings` outside its scope.
- Locked restore completed; Release build exited `1`; focused selector was not
  run. The lifecycle changes and post-publication fixture remain unvalidated.
- The original publication-ordering P1 remains open. No Verifier handoff,
  representative-project read, operational capture or Git commit is allowed
  from this snapshot.
- Next actor: `User/Planner`. Next action: decide whether to authorize one
  bounded continuation that fixes only this compile error and reruns the
  prescribed validation chain; dispatch status:
  `awaiting_repair_authorization`.

## Planner Authorization - Attempt 4 - 2026-09-24

- User authorized one bounded continuation.
- Allowed change: fix only the `routeSettings` scope/compiler error reported by
  Attempt 3, then run the prescribed restore/build/focused validation chain.
- Preserve the Attempt 3 publication lifecycle, rollback behavior and fixture;
  do not expand route/schema semantics or touch unrelated code.
- First build/selector failure stops the attempt. No Unity/MCP, real Dataset,
  Runtime, Index, Full Rebuild, operational capture, AIServer Memory/Wiki,
  Git stage, commit or push.
- Next handoff: `resdb.coder.deep`; dispatch status `repair_authorized`.

## Verifier Result - Attempt 4 finding-only review - 2026-09-24

- Verdict: `PASS_WITH_FOLLOW_UP`. The Attempt 3 publication-ordering P1 is
  closed. Dataset publication now defers terminal success receipt completion
  until route pair/binding publication succeeds; callback failure removes owned
  route artifacts and rolls back the Dataset output.
- Evidence binding: branch `codex/resdb-development`, HEAD
  `1013562bf98caf2c69c5ae19fb392ded4319f37d`, source snapshot
  `fd3afa64cbf15753358fe01c6d1a7c2eed2aec1826aa6c3745f96e0167bb9517`, run
  `20260924T084401275Z`, evidence status `success`, cleanup `removed`, staging
  empty, locked restore/build `0/0` warnings/errors, focused integrated `6/6`,
  adjacent Dataset/ordinary YAML/Source Epoch/projection `39/39`.
- Non-blocking P2 follow-up: after `MarkDatasetPublished`, a failure inside the
  route-publication callback rolls back the output but does not clear the
  capture session's Dataset binding before `CompleteBlocked`/`CompleteCancelled`.
  A future narrow fixture should assert that the failure receipt cannot retain
  `Dataset.Published=true` after rollback. The current post-publication fixture
  fails before `MarkDatasetPublished` and does not prove this receipt state.
- Verifier did not modify source, task card, evidence or Git state. Unity/MCP,
  real/private Dataset, Runtime, Index, Full Rebuild, performance and
  operational capture remain `NOT RUN`.
- Next handoff: owner `User/Planner`; action accept the non-blocking P2 or
  authorize a later narrow fixture, then separately authorize operational
  Dataset capture; dispatch status `ready_for_operational_decision`.
