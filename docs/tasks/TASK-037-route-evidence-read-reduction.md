# TASK-037: Reduce projection evidence reads

## Status

BLOCKED

- Parent task: `TASK-036`
- Depends on: `TASK-020`, `TASK-033`, `TASK-034`, `TASK-036 Stage A PASS`
- Roadmap capability: `Rebuild Projection Gate`, bounded route-evidence preparation
- Active actor: `User/Planner` (B1 runtime invocation disposition)
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this task changes the trust boundary between an immutable
  Dataset snapshot and live source reads. It must reduce I/O without weakening
  route equivalence, prefix admission, evidence publication, or fail-closed
  behavior.

## Decision and baseline

TASK-036 Stage B1 proved that the current materializer would re-read up to
`77,355,109,699` bytes and conservatively require about `4,187s`, far beyond
the `600s` preparation bound. The amplification comes from reopening and fully
hashing every indexed identity-only and YAML source even when its production
route is already deterministic from the accepted Dataset record and pinned
settings.

The projection represents the accepted immutable Dataset snapshot, not an
unqualified claim that the live project is still byte-for-byte current.
Dataset records already bind canonical logical classification, source/meta byte
lengths, and SHA-256 content locks. Those locks are sufficient to determine
routes that do not depend on source content. They are not sufficient to invent
or validate a YAML prefix result.

Therefore:

- identity-only records and YAML records whose route is deterministic from
  pinned mode, production provider capability, and activation threshold are
  classified from the immutable Dataset snapshot without reopening source or
  `.meta`;
- only automatic-mode, provider-capable YAML records at or above the effective
  activation threshold are prefix-dependent candidates;
- each prefix-dependent candidate must still revalidate its complete source
  and meta locks, strong identities and GUID, take at most 4096 prefix bytes
  from the same stable source session, invoke the production v4 admission
  owner, and perform terminal identity/settings checks;
- inventory metadata, timestamps, file length, or strong file identity alone
  must never be presented as content equality;
- `off`, `manual_only`, and source-bound non-admitted large-YAML outcomes keep
  the existing fail-closed acceptance semantics. This task does not broaden
  them into eligible projection inputs.

## Objective

Replace all-record source revalidation in the TASK-036 materializer with a
two-tier route-evidence path that reads live source/meta content only for true
prefix-dependent candidates. Add one production-shaped, source-free planning
entry that streams a Dataset once under pinned settings and reports the exact
candidate count and locked byte budget before any live resource read.

The implementation must preserve the existing evidence-pair schema and
publication protocol. A later private planning run and materialization remain
separately authorized operational stages.

## Scope

- Refactor `ProjectionRouteEvidenceMaterializer` so deterministic records emit
  canonical route evidence from their accepted Dataset record binding and
  pinned production settings without resolving or opening their physical path.
- Keep the existing Stable Reader, meta adapter, locked source text session and
  production `IndexWorkerDocumentRangeV4Executor.SelectRoute` path for
  prefix-dependent candidates only.
- Add a bounded planner and internal command that validate the accepted
  Dataset/settings bindings, stream the canonical records once, and emit only a
  source-free sanitized plan: indexed count, deterministic-route counts,
  prefix-dependent count, source/meta locked bytes, JSONL bytes, and the
  conservative duration inputs. It must not resolve physical resource paths or
  publish route evidence.
- Add read-observation telemetry sufficient for generated fixtures to prove
  which record classes opened source/meta and how many bytes were logically
  scheduled. Do not persist raw paths, prefixes, GUIDs, records, identities, or
  private digests.
- Update generated contract fixtures and the focused selector. Update the
  projection contract only where necessary to distinguish Dataset-snapshot
  binding from live prefix-candidate content binding.
- Allowed implementation surface is limited to the materializer/planner,
  directly shared Dataset/route helpers or codecs, their focused tests,
  `Program.cs`, the focused test wrapper, and
  `docs/contracts/rebuild-projection-gate-v1.md`.

## Stage A: implementation and generated verification

Stage A is the only stage covered by task creation. It uses positively owned
generated fixtures only and must prove:

1. Identity-only records do not resolve or open live source/meta and still
   produce the exact `identity_only` record binding from the accepted Dataset.
2. Provider-incapable or below-threshold YAML records do not resolve or open
   live source/meta and produce the exact `ordinary_yaml / not_applicable`
   binding under pinned automatic settings.
3. Only provider-capable, at-or-above-threshold automatic YAML records enter
   the existing stable source/meta and prefix-admission path. The prefix comes
   from the same session whose complete source digest matches the Dataset lock.
4. Candidate source/meta drift, weak identity, GUID mismatch, prefix rejection,
   settings drift, cancellation, timeout, containment, ownership, partial pair
   publication, and cleanup failure remain fail closed with no committed pair.
5. `off` and `manual_only` remain unsupported for eligible evidence and fail
   before any live resource read or committed pair.
6. The source-free planner and materializer use one shared candidate predicate;
   generated plan counts/bytes exactly match materializer read observations.
   Prefix bytes are part of the full candidate source stream and must not be
   double-counted in the read budget.
7. The existing settings/route/commit schemas, canonical ordering, record
   coverage, create-new pair publication, final settings check, privacy output,
   and TASK-033 adapter behavior remain compatible.

Stage A does not inspect the private Dataset or representative project and does
not authorize either operational stage below.

## Stage B1: private candidate plan (separate User gate)

Only after a reviewed Stage A PASS may the User authorize exactly one private
plan. It may read the accepted small capture receipt/Manifest, load the small
effective settings/profile, and stream `records-by-path.jsonl` once. It must
not enumerate or open live source/meta or publish route evidence.

The plan reports sanitized aggregates only. Its conservative elapsed estimate
must include the JSONL pass and use the larger of byte-scaled and record-scaled
TASK-020 baselines for the exact prefix-dependent candidates, plus a `1.25`
contingency. It must state assumptions rather than treating a prediction as a
runtime measurement.

Target duration is `<=5 minutes`; hard workflow stop is `10 minutes`. Stop on
the first malformed input, settings/dataset drift, ownership error, I/O error,
or timeout. No retry or alternate Dataset is allowed. An estimate above `600s`
keeps materialization blocked.

## Stage B2: targeted materialization (second User gate)

Only after B1 returns an estimate at or below `600s` and the User authorizes
that exact proposal may one targeted materialization run start. It may stream
the Dataset once and open only the B1-planned prefix-dependent source/meta
records. Candidate count and byte totals must match the plan; any mismatch
fails closed before pair publication.

The run retains the TASK-036 `600s` hard cancellation bound, create-new
three-file pair publication, complete candidate source/meta digest and identity
checks, cleanup verification, and no-retry rule. A successful pair returns to
Planner for a fresh TASK-035 admission only. It never starts projection, Index,
Full Rebuild, or another operation.

## Constraints

- Coder is the sole writer. Verifier remains read-only and returns one focused
  Verdict to User/Planner; it does not dispatch fixes.
- Do not change the accepted Representative Dataset, recapture it, add missing
  identities retroactively, or claim current-project freshness from inventory
  metadata. Preserve its immutable records and Manifest.
- Do not remove or weaken full source/meta SHA-256, strong identity, GUID,
  same-session prefix, terminal recheck, or settings binding for any
  prefix-dependent candidate.
- Do not change production route owners, provider capability tables, activation
  thresholds, v4 Parser behavior, calibration, decision bands, Source Epoch,
  generation publication, or SQLite behavior.
- Preserve current fail-closed semantics for missing/stale/inconsistent route
  evidence, `off`, `manual_only`, non-admitted prefix, cancellation, timeout,
  drift, partial publication, ownership, and cleanup failure.
- Do not persist or print private paths, record paths, GUIDs, Dataset/capture
  IDs, content digests, raw prefixes/content, machine identity, endpoints,
  usernames, PIDs, or raw errors in tracked output or sanitized results.
- Coder and Verifier must not launch, create, close, reconnect, or reconfigure
  Unity or Unity MCP. Do not query AIServer Memory/Wiki unless explicitly
  requested.
- Do not run a private Dataset, real project scan, B1/B2, projection, Index,
  Full Rebuild, external project, full regression, performance matrix, Git
  stage/commit/push, or protected-state cleanup during Stage A.
- Task creation and handoff do not require a Git commit. Preserve all unrelated
  dirty and historical evidence state.

## Non-goals

- No private candidate plan or materialization in Stage A.
- No TASK-035 projection, real Full Rebuild, Dataset recapture, Runtime deploy,
  Unity UI, SQLite work, or release-wide verification.
- No relaxation of route correctness in exchange for speed. If the targeted
  candidates still exceed `600s`, stop and return to architecture planning.
- No claim that a historical Dataset projection proves live-project freshness;
  any later freshness/admission requirement remains a separate user gate.

## Acceptance Criteria

- [ ] Generated fixtures prove zero live source/meta opens for identity-only
      and deterministic ordinary-YAML records.
- [ ] Generated fixtures prove complete stable content/identity/GUID/prefix
      binding remains mandatory for every prefix-dependent candidate.
- [ ] Planner and materializer share one candidate predicate and produce equal
      candidate count/byte telemetry without double-counting prefix bytes.
- [ ] Existing `off`, `manual_only`, non-admitted prefix, drift, cancellation,
      ownership, pair publication and cleanup failures remain fail closed.
- [ ] Existing route/settings/commit schemas and TASK-033 input behavior remain
      compatible, canonical, complete and source-free.
- [ ] One focused Stage A validation passes before any private operational gate
      may be proposed.

## Verification

- One pinned locked restore, one serial Release/win-x64 `--no-restore` build,
  then one
  `Run-Contract-Tests.ps1 -Selector focused-projection-route-evidence -HardTimeoutSeconds 600`.
- Adjacent regression: one `focused-rebuild-projection-input` run only when the
  shared Dataset adapter/composer/codec path changes; otherwise `NOT RUN`.
- Expected Stage A duration: `<=10 minutes`. Stop at the first restore, build,
  selector, ownership, evidence, cleanup, source-drift, or timeout failure. Do
  not retry or automatically start another attempt.
- No full regression, private Dataset, Unity/MCP, Runtime, deployment,
  projection, Index, Full Rebuild, or performance run.

## Result

Coder appends an immutable Stage A Result with exact changed files, source
snapshot, restore/build/selector commands and exits, fixture counts, read
observations, original errors, cleanup/evidence outcome, `NOT RUN`, and
`next_handoff`. Verifier reviews only that stable snapshot and its adjacent
contract behavior. Planner records any later B1/B2 authorization and sanitized
operational result without copying private identities into the repository.

## Next

- Actor: `User/Planner`
- Action: record Stage A PASS and decide whether to authorize one private B1
  candidate plan; do not start B2.
- Gate: `Stage A=REPAIR ATTEMPT 2`; `B1=NOT AUTHORIZED`;
  `B2=BLOCKED/NOT AUTHORIZED`; `TASK-035=BLOCKED`.
- Dispatch status: `stage_a_pass_awaiting_b1`
- Completion condition: reviewed Stage A PASS and, only after separate User
  gates, one private candidate plan at or below `600s` plus one source-bound
  targeted evidence pair accepted by a fresh TASK-035 admission.

### Coder Result - Stage A Attempt 1 - 2026-09-17

- Result: `PARTIAL / BLOCKED`. The one authorized Stage A validation chain
  stopped at its first selector failure. No repair, retry, alternate selector,
  or Attempt 2 followed the failure.
- Source binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  source snapshot
  `8a7a49338d4f23e3facac28a8d4a631e65468e8afa0e08ef6411d8ddf7685259`,
  and empty Git staging before and after validation. The pre-validation narrow
  `git diff --check` passed.
- `changed_files`:
  `ProjectionRouteEvidencePlanning.cs`,
  `ProjectionRouteEvidenceMaterializer.cs`,
  `ProjectionRouteEvidenceMaterializerContractTests.cs`,
  `RepresentativeProjectEntryComposer.cs`, `Program.cs`,
  `docs/contracts/rebuild-projection-gate-v1.md`, and this immutable task
  result. No wrapper, schema owner, production route owner, threshold, parser,
  calibration, or decision-band file changed for TASK-037.
- Implemented snapshot: one shared production-capability/threshold candidate
  predicate; Dataset-bound deterministic `identity_only` and `ordinary_yaml`
  decisions; candidate-only stable meta, complete locked source, GUID,
  same-session prefix and terminal checks; source-free single-stream planning;
  sanitized duration inputs; and generated logical read observations. Existing
  settings, route, and pair schemas remain unchanged.
- Exact command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-projection-route-evidence -HardTimeoutSeconds 600`.
  Command exit code: `1`; canonical wrapper elapsed time: `33,139 ms`.
- Locked restore: `PASS`. Serial Release/win-x64 `--no-restore` build: `PASS`,
  `0` warnings and `0` errors. Focused TASK-037 route-evidence fixtures: `5/6`.
  The selector's required adjacent TASK-033 projection-input fixtures: `6/6`.
- Generated read proof from the passing two-tier fixture: `4` indexed records
  classified as `1` identity-only, `2` deterministic ordinary YAML (`1`
  provider-incapable at threshold and `1` provider-capable below threshold),
  and `1` prefix-dependent YAML. The planner passed while all generated source
  and meta files were hidden. Materialization then passed with all deterministic
  source/meta files deleted: their live opens were `0`; the sole candidate
  scheduled one source read of `268,435,456` bytes, one meta read of `104`
  bytes, one `4,096`-byte prefix already included in the source stream, one
  terminal source identity check, and one terminal meta identity open. Planner
  volume and materializer read observations were exactly equal, and no plan
  evidence pair was published.
- Original focused error: fixture
  `source_meta_drift_and_settings_drift_fail_closed` expected terminal source
  drift code `projection_route_evidence_source_drift`, but the locked source
  completion correctly failed closed earlier with code
  `projection_route_evidence_source_failed` and message
  `The source identity or digest changed during the production route read.`
  The fixture therefore failed its exact-code assertion before completion; no
  committed pair was reached. The wrapper's canonical `original_error` is a
  truncated stderr tail, while `retained_log_tail` preserves this generated
  exception and stack.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260917T145127360Z/result.json`;
  status `failure`, command identity
  `project-service-focused-projection-route-evidence`, cleanup `removed`,
  cleanup error `none`, and the exact owned run root is absent.
- `NOT RUN`: any retry, repair, second restore/build/selector, standalone
  adjacent selector, private Dataset/Manifest/JSONL, representative
  Assets/Packages/source/`.meta`, B1, B2, projection, Index, Full Rebuild,
  Unity/MCP, Runtime/deploy, other suites, full regression, performance or
  race-stress matrices, AIServer Memory/Wiki, staging, commit, push, or
  protected-state cleanup/change.
- Next actor: `User/Planner`. Next action: decide whether to authorize a new,
  narrow repair attempt for the recorded generated exact-code assertion. Stage
  A remains `BLOCKED`; `B1=NOT AUTHORIZED`; `B2=NOT AUTHORIZED`;
  `next_handoff=blocked_before_verifier`.

### Repair Authorization - Stage A Attempt 2 - 2026-09-18

- User authorized exactly one narrow repair attempt. The only permitted source
  change is the generated fixture expectation in
  `ProjectionRouteEvidenceMaterializerContractTests.cs`: replace the stale
  `projection_route_evidence_source_drift` expectation with the existing
  fail-closed `projection_route_evidence_source_failed` code.
- Do not change `ProjectionRouteEvidenceMaterializer.cs`, route ownership,
  schemas, source locks, cancellation, cleanup, or any production behavior.
- Verification is bounded to at most one pinned locked restore, one serial
  Release/win-x64 `--no-restore` build, and (only after build success) one
  `focused-projection-route-evidence` selector. The adjacent TASK-033 selector
  is not required unless shared adapter/composer/codec code is touched. No
  retry or automatic Attempt 3.
- `B1=NOT AUTHORIZED`; `B2=NOT AUTHORIZED`; private Dataset and representative
  resource reads remain prohibited.
- Next actor: `resdb.coder.deep`; next action: apply the single fixture
  correction, run the bounded chain, and append an immutable Result.

### Verifier Result - Stage A Attempt 2 - 2026-09-18

- Verdict: `PASS`. No finding was identified within the frozen Attempt 2 scope;
  Stage A may close.
- Attempt 2 changed only one assertion in
  `ProjectionRouteEvidenceMaterializerContractTests.cs`:
  `projection_route_evidence_source_drift` to
  `projection_route_evidence_source_failed`.
- Binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`, and
  empty staging match the Coder Result. The 265-entry validation-source
  aggregate is `c46f62ca...690166`; reverting the one expected-code change
  restores Attempt 1's aggregate, confirming no other validation-source drift.
- Canonical evidence run `20260918T015437728Z` is self-consistent: command
  identity and source snapshot match, status is `success`, elapsed is
  `38897 ms`, cleanup is `removed`, and the owned run root is absent. The
  wrapper's locked-restore -> Release build -> selector sequence is fail-fast;
  retained output records TASK-037 `6/6` and wrapper-adjacent TASK-033 `6/6`.
- Read-reduction proof remains intact: generated source-free planning passed;
  materialization passed after deterministic source/meta files were removed;
  `1` identity-only, `2` deterministic ordinary-YAML, and `1` prefix candidate
  were classified. Deterministic source/meta content opens were `0`; the sole
  candidate opened source/meta once each, with one terminal check each. The
  `4096` prefix came from the same locked stream and was not double-counted.
  Planner and materializer read volumes matched.
- Contract review found no weakening of `off`/`manual_only`, source/meta/GUID/
  settings drift, weak identity, prefix rejection, cancellation, timeout,
  containment, duplicate/partial/ownership publication, or cleanup fail-closed
  behavior. Production materializer, route owner, schema, adapter/composer/
  codec, publication, and cleanup code were untouched by Attempt 2.
- Historical Attempt 1 error remains immutable: the fixture expected
  `projection_route_evidence_source_drift`, while the correct earlier
  fail-closed path returned `projection_route_evidence_source_failed` with
  `The source identity or digest changed during the production route read.`
- `NOT RUN`: Verifier did not rerun restore/build/selector; standalone adjacent
  selector, Attempt 3, private Dataset/Manifest/JSONL, real
  Assets/Packages/source/`.meta`, B1, B2, projection, Index, Full Rebuild,
  Unity/MCP, Runtime/deploy, other suites, full regression,
  performance/race-stress, AIServer, staging, commit, or push.
- Residual risk: Stage A covers generated fixtures and the static production
  path only. Private candidate volume, real source-read duration, and the
  `<=600s` bound remain unverified. Full restore/build console output was not
  retained after cleanup; success is bound by wrapper control flow and
  canonical evidence.
- Completed: TASK-037 Stage A Attempt 2 focused review.
- Next actor: `User/Planner`.
- Next action: record Stage A PASS and decide whether to authorize one private
  B1 candidate plan. Keep `B1=NOT AUTHORIZED`,
  `B2=BLOCKED/NOT AUTHORIZED`, and `TASK-035=BLOCKED`; no automatic private
  run is allowed.
- `next_handoff`: owner `User/Planner`; action decide B1 authorization; gate
  `Stage A PASS / B1 NOT AUTHORIZED / B2 BLOCKED`; dispatch_status
  `stage_a_pass_awaiting_b1`.

### Coder Result - Stage A Attempt 2 - 2026-09-18

- Result: `COMPLETE / PASS`. Applied exactly the authorized generated-fixture
  expectation correction in
  `ProjectionRouteEvidenceMaterializerContractTests.cs`, replacing the stale
  `projection_route_evidence_source_drift` expectation with the existing
  fail-closed `projection_route_evidence_source_failed` code. No production
  code, route owner, schema, source lock, cancellation, cleanup, or adapter/
  composer/codec behavior changed.
- Source binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  canonical validation source snapshot
  `c46f62ca5986fb2beb911d9c79ec0447efd9102642e3f8ec1b403912fc690166`,
  and empty Git staging before and after validation. No unrelated dirty or
  protected state was staged, reverted, cleaned, or changed by this attempt.
- `changed_files`:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProjectionRouteEvidenceMaterializerContractTests.cs`
  (the single authorized source line) and this append-only task-card result.
  No other file was modified by Attempt 2.
- Exact command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-projection-route-evidence -HardTimeoutSeconds 600`.
  Command exit code: `0`; validation run id
  `20260918T015437728Z`; canonical wrapper elapsed time: `38,897 ms`.
- Locked restore: `PASS`. Serial Release/win-x64 `--no-restore` build:
  `PASS`, `0` warnings and `0` errors. Focused TASK-037 route-evidence
  fixtures: `6/6`. The wrapper-reported adjacent TASK-033 projection-input
  fixtures were `6/6`; no standalone adjacent selector was invoked because
  no shared adapter/composer/codec code changed.
- Generated fixture/read observations: the two-tier fixture passed with `4`
  indexed records (`1` identity-only, `2` deterministic ordinary YAML, `1`
  prefix-dependent YAML). Its source-free plan ran with generated sources
  hidden; materialization then deleted the deterministic resources and opened
  exactly one candidate source and one candidate meta. Scheduled source/meta
  bytes were `268,435,456` and `104`; the `4,096`-byte prefix was within the
  source stream; terminal source/meta checks were `1` each; planner volume and
  materializer observations matched, and privacy/pair-boundary assertions
  passed. The remaining generated groups covering large-YAML admission,
  `off`/`manual_only`, source/meta/settings drift, partial/duplicate/
  ownership publication, cancellation, and containment all passed fail closed.
- `original_error`: `none`. Attempt 1's stale exact-code failure remains
  immutable historical evidence and is not rewritten.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260918T015437728Z/result.json`;
  status `success`, command identity
  `project-service-focused-projection-route-evidence`, cleanup `removed`,
  cleanup error `none`, and the exact owned run root is absent.
- `NOT RUN`: any retry, second restore/build/selector, Attempt 3, standalone
  adjacent selector, private Dataset/Manifest/JSONL, representative
  Assets/Packages/source/`.meta`, B1, B2, projection, Index, Full Rebuild,
  Unity/MCP, Runtime/deploy, other suites, full regression, performance or
  race-stress matrices, AIServer Memory/Wiki, staging, commit, push, or
  protected-state cleanup/change.
- Next actor: `resdb.verifier.deep`. Next action: perform the authorized
  focused read-only review against this stable Attempt 2 snapshot and
  canonical evidence. `B1=NOT AUTHORIZED`; `B2=NOT AUTHORIZED`;
  `TASK-035=BLOCKED`; `next_handoff=resdb.verifier.deep`.

### Planner Closure Addendum - Stage A Attempt 2 - 2026-09-18

- The Coder Result and Verifier Verdict bind the same Attempt 2 source
  snapshot, validation run, and canonical evidence. The Coder's append arrived
  after the Verifier message because of asynchronous handoff timing; no new
  source change or validation run occurred between them.
- Planner disposition: `Stage A=PASS`; no repair or re-review is required.
  `TASK-035` remains `BLOCKED`; `B1=NOT AUTHORIZED`; `B2=BLOCKED/NOT
  AUTHORIZED`.
- Next actor: `User/Planner`.
- Next action: decide whether to authorize a new bounded private B1 candidate
  plan under the TASK-037 two-tier design. Do not authorize the old all-record
  source-bound materializer and do not start B2, projection, Index, or Full
  Rebuild.
 - `next_handoff`: owner `User/Planner`; action decide B1 authorization; gate
  `Stage A PASS / B1 NOT AUTHORIZED / B2 BLOCKED`;
  dispatch_status `stage_a_pass_awaiting_b1`.

### B1 Authorization - private candidate plan - 2026-09-18

- User authorization: `APPROVED` for exactly one bounded Stage B1 plan. This
  authorization does not authorize B2, route-evidence materialization,
  projection, Index, Full Rebuild, Unity/MCP, builds, tests, or Git operations.
- Allowed input: the accepted small Dataset capture only: its receipt/Manifest,
  effective settings/profile, and one sequential streaming pass over
  `records-by-path.jsonl`. The representative project is bound out-of-band and
  must not be written to this card, any Result, or a public summary.
- Command shape: `projection-route-evidence-plan --project-root
  <project-root> --dataset <accepted-dataset-directory>
  --expected-manifest-sha256 <manifest-sha256>`.
- Required output is sanitized aggregates only: indexed count, deterministic
  route counts, prefix-dependent count, locked source/meta bytes, JSONL bytes,
  conservative duration inputs, estimated duration, and whether the estimate
  is within `600s`. Do not persist raw paths, prefixes, GUIDs, identities,
  private digests, or resource contents.
- Operational limits: target `<=5 minutes`, hard stop `10 minutes`; stop on the
  first malformed input, settings/Dataset drift, ownership error, I/O error, or
  timeout. No retry, alternate Dataset, source/meta open, or B2 request is
  permitted. If the estimate exceeds `600s`, keep `B2=BLOCKED/NOT AUTHORIZED`
  and return the architecture/budget decision to User/Planner.
- Next actor: `resdb.verifier.deep`; next action: run the single authorized B1
  plan and append one sanitized immutable Result. `B2=BLOCKED/NOT AUTHORIZED`;
  `TASK-035=BLOCKED`.
- `next_handoff`: owner `resdb.verifier.deep`; action execute one B1 plan;
  gate `Stage A PASS / B1 AUTHORIZED / B2 BLOCKED`;
  dispatch_status `b1_authorized_awaiting_verifier`.

### B1 Attempt 1 - boundary incident - 2026-09-18

- Disposition: `BLOCKED/INVALID ATTEMPT`. During bounded input discovery, the
  verifier's probe opened a disallowed private `records-by-path.jsonl` instead
  of using a pre-bound accepted Dataset path. The probe output transiently
  exposed real record fields; no such fields, paths, identifiers, digests, or
  raw errors are retained in this card, a Result, evidence, or any public
  summary.
- The verifier stopped immediately. The authorized planning command did not
  run; no service, Unity/MCP, source/meta, resource, build, test, projection,
  Index, Full Rebuild, or Git operation occurred. No repository file, task
  evidence, source, lock, staging area, or protected local state was written
  or modified by this attempt.
- No B1 estimate or candidate aggregate is valid. The authorization is
  consumed as an invalid attempt and must not be treated as a partial plan.
  Do not retry or broaden discovery automatically.
- Next actor: `User/Planner`; next action: decide whether to close this B1 as
  blocked or issue a new authorization with an explicit pre-bound dataset
  directory and a no-discovery execution wrapper. `B2=BLOCKED/NOT AUTHORIZED`;
  `TASK-035=BLOCKED`.
 - `next_handoff`: owner `User/Planner`; action boundary-incident disposition;
  gate `Stage A PASS / B1 INVALID ATTEMPT / B2 BLOCKED`;
  dispatch_status `b1_blocked_boundary_incident`.

### Planner Closure Addendum - B1 Attempt 1 - 2026-09-18

- User decision: close the invalid B1 attempt. No estimate, candidate count,
  or read budget from that attempt is accepted as evidence.
- `B1= CLOSED_INVALID_ATTEMPT`; `B2=BLOCKED/NOT AUTHORIZED`. The parent
  `TASK-037` remains `BLOCKED` because no valid private plan has completed and
  no B2 proposal exists.
- No retry, source/resource read, materialization, projection, Index,
  Full Rebuild, Unity/MCP, build/test, or Git action is authorized by this
  closure. A future B1 requires a new explicit authorization and a pre-bound
  Dataset path with discovery disabled.
- Next actor: `User/Planner`; next action: align roadmap and decide whether to
  design a fresh bounded B1 execution wrapper before any representative-project
  or large-project testing.
 - `next_handoff`: owner `User/Planner`; action roadmap alignment;
  gate `TASK-037 B1 closed-invalid / B2 blocked`;
  dispatch_status `b1_closed_awaiting_roadmap_decision`.

### B1 Authorization Attempt 2 - pre-bound input missing - 2026-09-18

- User authorized one fresh B1 attempt, but execution did not start. The
  repository defines only the generic capture shape
  `Library/ResDB/reports/representative-project-entry-v1/<capture>/dataset`;
  it does not contain the accepted capture identifier or Manifest SHA-256.
  The prior Verifier has no retained out-of-band binding for either value.
- Because the command requires an exact `--dataset` directory and
  `--expected-manifest-sha256`, and discovery is forbidden after the previous
  boundary incident, the attempt stopped before opening any private file.
  No JSONL, Manifest, source, `.meta`, project resource, service, Unity/MCP,
  build, test, projection, Index, Full Rebuild, or Git operation ran.
- Disposition: `BLOCKED/NOT STARTED`; no B1 estimate or run evidence exists.
  This is an external-input prerequisite, not a product or implementation
  failure. Do not retry until the two parameters are supplied through a
  private handoff and passed literally to the existing planning command.
- Next actor: `User/Planner`; next action: provide or manually bind the exact
  accepted Dataset directory and Manifest SHA-256 out-of-band, without writing
  them to tracked task history; then decide whether to authorize the one-shot
  B1 command again. `B2=BLOCKED/NOT AUTHORIZED`; `TASK-035=BLOCKED`.
 - `next_handoff`: owner `User/Planner`; action supply pre-bound B1 inputs;
  gate `Stage A PASS / B1 NOT STARTED / B2 BLOCKED`;
  dispatch_status `b1_waiting_for_private_binding`.

### B1 Authorization Attempt 3 - explicit capture binding - 2026-09-18

- User supplied the exact accepted capture root through a private handoff. The
  verifier may derive only its direct `dataset` child and must not enumerate the
  capture parent or search for alternatives. The private path and capture
  identity remain out of this card, Result, evidence, and public summaries.
- Before the planning command, read only the fixed small documents
  `capture-status.json`, `capture-result.json`, `dataset/manifest.json`, and
  `dataset/records-by-path.jsonl` metadata. Cross-bind the terminal result and
  Manifest digest, then pass that bound digest literally as
  `--expected-manifest-sha256`; do not accept a self-derived unbound value.
- User authorization covers exactly one B1 plan. It may stream the JSONL once
  and emit sanitized aggregates only. It must not open source or `.meta`,
  enumerate resources, publish route evidence, run B2, projection, Index, Full
  Rebuild, Unity/MCP, build/test, or Git operations.
- Operational limits: target `<=5 minutes`, hard stop `10 minutes`; stop on any
  malformed/mismatched receipt, drift, ownership/I/O error, or timeout. No
  retry, alternate capture, or fallback discovery is permitted.
- Next actor: `resdb.verifier.deep`; next action: execute the single bounded B1
  plan with the explicitly bound capture and return one sanitized immutable
  Result. `B2=BLOCKED/NOT AUTHORIZED`; `TASK-035=BLOCKED`.
 - `next_handoff`: owner `resdb.verifier.deep`; action execute one bound B1 plan;
  gate `Stage A PASS / B1 AUTHORIZED / B2 BLOCKED`;
  dispatch_status `b1_authorized_explicit_capture`.

### Verifier Result - B1 Attempt 3 - 2026-09-18

- Verdict: `BLOCKED/NOT RUN`.
- The explicitly bound capture preflight passed without discovery: the fixed
  terminal receipt/Manifest relationship, publication state, Dataset shape,
  scope, and existing technical outcome were consistent. The outcome was
  `performance_target_missed`, which remains a technically valid published
  Dataset and does not itself authorize B2.
- The single `projection-route-evidence-plan` invocation failed at runtime
  startup with sanitized `command_exit=-2147450749` and
  `original_error=runtime_invocation_failure`. Raw stderr and all private
  identities remain suppressed. No plan aggregates, byte budget, or elapsed
  estimate were produced.
- No retry, alternate runtime, fallback discovery, second JSONL stream,
  source/meta read, route-evidence publication, materialization, projection,
  Index, Full Rebuild, Unity/MCP, build/test, Runtime deployment, AIServer, or
  Git operation occurred. `cleanup=not_applicable_no_publication`;
  `evidence=not_written_by_verifier`.
- Next actor: `User/Planner`; next action: decide whether to create a separate
  bounded runtime-invocation diagnosis/repair task. Do not rerun B1 under this
  attempt, and keep `B2=BLOCKED/NOT AUTHORIZED` and `TASK-035=BLOCKED`.
- `next_handoff`: owner `User/Planner`; action runtime invocation disposition;
  gate `B1 BLOCKED / B2 BLOCKED`;
  dispatch_status `b1_blocked_runtime_invocation`.
