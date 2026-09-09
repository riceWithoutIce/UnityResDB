# TASK-022: Build the rebuild measurement foundation

## Status

DONE

- Parent task: `none`
- Depends on: `TASK-021`

## Execution Profiles

- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: the task joins cross-process timing, concurrent metric
  aggregation, strict durable identity, and production-outcome isolation.

## Objective

Implement the bounded, source-bound measurement foundation required before any
Fast Full Rebuild optimization or projection work.

The foundation must preserve the existing Service and Worker phase receipts as
the only additive wall-time authorities, while exposing detailed operation
metrics as explicitly non-additive observations. It must make measurements
comparable and diagnostically invalidatable without changing a correct rebuild
or publication outcome.

## Frozen Design

- Keep `resdb-index-worker-phase-timing-v1` and
  `resdb-index-job-timing-v1` unchanged. Their fixed phase arrays remain the two
  independent additive wall-time layers; their clocks are never combined.
- Add one separate diagnostic schema, `resdb-rebuild-measurement-v1`, with a
  strict canonical codec and one immutable per-job artifact.
- Source-bind the new receipt to the canonical job/request, Worker launch,
  terminal result, lifecycle receipt, published generation when applicable,
  and the exact Worker and Service timing artifacts through their identities
  and SHA-256 digests.
- Record fixed aggregate operation groups for `manifest_metadata`,
  `source_evidence`, `ordinary_yaml`, `large_yaml`, `fact_promotion`,
  `sqlite_publication`, `capacity_wait`, `epoch_convergence`, and
  `cleanup_recovery`.
- Every operation group states `observed`, `not_applicable`, or `unavailable`.
  Zero is a measured value only when the group is `observed`; it must not stand
  in for missing evidence.
- Operation metrics may include bounded counts, logical bytes, actual read
  bytes, wait counts, and accumulated operation duration. They are overlapping
  work observations and must never be summed with each other or with either
  wall-time layer to derive total elapsed time.
- Reuse current result-v3 Stable Reader, ordinary Provider, Aggregator,
  heartbeat, queue, Parser-concurrency, and large-YAML observations where they
  have exact ownership. Do not guess, duplicate, or relabel an observation
  whose boundary cannot be proven.
- Collection is in memory and thread-safe. Publish at most one durable
  measurement receipt after terminal production evidence is available; do not
  add periodic or per-record measurement I/O.
- Missing, malformed, oversized, conflicting, noncanonical, regressing, or
  identity-mismatched measurement evidence makes only the performance
  conclusion invalid with a stable reason. It must not change the Worker
  result, lifecycle, active generation, publication, acknowledgement, claim
  retirement, cancellation, rollback, cleanup, retry, or recovery decision.

## Scope

- Add `docs/contracts/rebuild-measurement-foundation-v1.md` as the normative
  schema and interpretation contract.
- Add the minimal measurement records, strict codec/store, validity
  classification, and thread-safe aggregate collector under
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`.
- Integrate composition only at the existing terminal Service/Worker diagnostic
  boundary. Direct changes to `IndexJobPhaseTiming.cs`,
  `IndexWorkerRuntime.cs`, `IndexWorkerProtocol.cs`,
  `ExternalControlAdapter.cs`, and their immediate helpers are allowed only as
  required by that integration.
- Add a deterministic `focused-rebuild-measurement` fixture command and its
  `Program.cs` dispatch. Directly affected focused test support may change.
- Append a concise Coder result to this task card.

## Constraints

- This is measurement infrastructure, not an optimization. Do not change file
  classification, Evidence policy, source reads, Parser behavior, lane count,
  range sizing, scheduling, queue capacity, batching, transaction cadence,
  heartbeat cadence, validation depth, publication, or retry policy.
- Do not change the schema, field set, codec, or decision semantics of
  `resdb-index-worker-result-v3`,
  `resdb-project-service-index-lifecycle-v1`,
  `resdb-index-worker-phase-timing-v1`, or `resdb-index-job-timing-v1`.
- Keep the new artifact at or below `65,536` bytes. Reject unknown, missing,
  duplicate, reordered, unsafe numeric, and noncanonical fields fail closed for
  measurement use.
- Telemetry is aggregate and bounded. It must not contain source paths, source
  content, consumer identity, machine/user identity, process identifiers, or
  unbounded logs.
- Checked arithmetic is required for counters, bytes, ticks, and duration
  accumulation. Concurrent observations must be monotonic and deterministic.
- Do not query AIServer Memory or Wiki for this task.
- Do not launch Unity, create a Unity project, start a background Unity process,
  or use/reconnect/reconfigure Unity MCP. Notify the user if an unexpected Unity
  prerequisite appears.
- Do not publish or deploy runtime, execute Full Rebuild or Forensic Capture,
  read representative or large resources, run a performance matrix, or scan an
  external project.
- Do not commit, stage, or push. Preserve all existing local-only, Fixture,
  package/settings/bootstrap, generated-evidence, and unrelated dirty state.

## Non-goals

- No Fast Full Rebuild implementation or performance claim.
- No implementation of the TASK-023 Evidence schema or generation migration.
- No identity-only, ordinary-YAML, large-YAML, Source Epoch, capacity-governor,
  projection, UI, or user-setting change owned by TASK-024 through TASK-028.
- No historical receipt migration, reconstructed hard-crash timing, or
  cross-process clock subtraction.
- No full regression, Unity validation, runtime deployment, or real-project run.

## Acceptance Criteria

- [ ] The new contract defines the schema, fixed operation groups, status
  semantics, identity/digest bindings, size bound, persistence behavior, and
  additive versus non-additive interpretation without weakening TASK-021.
- [ ] One valid synthetic production job yields exactly one canonical
  `resdb-rebuild-measurement-v1` artifact bound to its real canonical request,
  result, lifecycle, generation, Worker timing, and Service timing evidence.
- [ ] Existing Service and Worker phase arrays remain exact additive partitions
  of their own clocks; the new receipt neither creates a combined total nor
  presents operation durations as an additive partition.
- [ ] Every fixed operation group has an explicit observation status, and only
  proven current metrics are populated; unavailable future-lane data is not
  represented by guessed zero values.
- [ ] Concurrent aggregate updates preserve monotonic checked totals and a
  deterministic canonical terminal snapshot without per-record durable writes.
- [ ] Success, failure, and cancellation can publish diagnostic measurement
  when evidence is available, while missing or invalid measurement leaves the
  accepted production outcome unchanged.
- [ ] Missing, malformed, oversized, duplicate-field, unknown-field,
  noncanonical, digest-mismatched, and conflicting receipts are rejected for
  performance use with stable bounded reasons.
- [ ] Existing result-v3, lifecycle-v1, Worker timing, and Service timing schema
  fixtures retain their names, field sets, and terminal semantics.
- [ ] The focused build and tests pass without Unity, runtime deployment,
  representative resources, or a performance run.

## Verification

- Build the affected Project Service validation harness in `Release` for
  `win-x64`, using the locked toolchain, `--no-restore`, isolated artifacts, one
  MSBuild node, and shared compilation disabled.
- Run exactly one deterministic `focused-rebuild-measurement` suite. Use an
  injected monotonic clock and event synchronization; do not use long sleeps.
- The focused suite covers canonical success, failure, cancellation, concurrent
  accumulation, exact identity binding, operation-status semantics, checked
  overflow, codec/size failures, idempotent re-observation, conflict refusal,
  one-write ownership, and production-outcome isolation.
- Adjacent regression suite: one `focused-timing` run.
- Coder and Verifier each stop before starting another check when their focused
  verification reaches 10 minutes and report `PARTIAL`; do not retry silently.
- Full contracts, `focused-host`, Unity tests, Unity/MCP, runtime publication,
  Full Rebuild, Forensic Capture, performance matrices, representative-resource
  work, and external-project validation are `NOT RUN`.

## Result

Coder and Verifier append concise changed-file, focused-verification, original
error, and remaining-risk results here. Existing entries are not overwritten.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: Implement the frozen scope, run only the listed focused verification,
  append the Coder result, then hand the stable snapshot directly to
  `resdb.verifier.deep`.

### Coder Result - 2026-09-08

- Status: `COMPLETE` for the frozen measurement-foundation scope. Source HEAD
  remained `9e471e784754b4adece0c9c0a0f9efbe49ef9820` on
  `codex/resdb-development`; changes are an unstaged, uncommitted dirty
  snapshot. No commit, staging, push, Unity, or MCP operation was performed.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildMeasurement.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildMeasurementContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `docs/contracts/rebuild-measurement-foundation-v1.md`
  - this task card, append-only
- Implementation: added schema `resdb-rebuild-measurement-v1`, fixed ordered
  operation groups, explicit observed/not_applicable/unavailable statuses,
  measurement valid/invalid classification, strict canonical immutable store,
  checked thread-safe terminal collector, and best-effort terminal publication
  after Service timing. Existing result-v3, lifecycle-v1, Worker timing, and
  Service timing schemas remain unchanged. The receipt contains no source path,
  content, consumer, machine, user, process, or log identity.
- Validation commands and results:
  - Project Service Harness Release `win-x64`, `--no-restore`, one MSBuild
    node, shared compilation disabled, isolated temporary artifacts:
    exit `0`, warnings `0`, errors `0`.
  - `focused-rebuild-measurement`: exit `0`, `12/12` fixtures.
  - adjacent `focused-timing`: exit `0`, `9/9` fixtures.
  - scoped `git diff --check`: exit `0` (only pre-existing line-ending notices).
- Original errors retained: locked restore attempts were blocked by the existing
  project-reference lock graph's runtime-identifier mismatch (`NU1004`, Provider
  and validation Harness lock files disagree on `win-x64`). No lock file or
  package version was changed. The final source-bound build reused pre-existing
  isolated validation assets copied into a temporary artifacts root and passed
  with `--no-restore`; no repository Fixture evidence was intentionally used as
  an output target.
- Protected state: `.codex`, Fixture package/settings/bootstrap changes,
  `FixtureProject/Library/ResDB/**`, unrelated task documents, and existing
  generated evidence were not staged, cleaned, reset, or pushed. An initial
  diagnostic build did write dependency outputs through their default project
  graph before the isolated rerun; no tracked protected file changed, and the
  final validation commands used only temporary output roots.
- `NOT RUN`: full contracts, `focused-host`, Unity tests, Unity/MCP, runtime
  publication/deployment, Full Rebuild, Forensic Capture, performance matrices,
  representative or large resources, external-project validation, and full
  regression.
- Remaining risk: the existing locked restore graph still needs a separately
  scoped dependency/lock alignment; parallel validation graph contention was not
  investigated. Measurement groups without exact ownership remain explicitly
  `unavailable`, and this receipt authorizes no performance claim or optimization.
- Completed: measurement contract, collector/store/classification, terminal
  diagnostic integration, focused command, focused tests, and contract document.
- Next actor: `resdb.verifier.deep`.
- Next action: perform a read-only frozen-scope review of the new receipt schema,
  identity/digest bindings, collector monotonicity, terminal publication
  isolation, and the recorded source-bound Harness evidence; do not expand into
  full regression or lock-graph repair.

### Coder Result Addendum - 2026-09-08

- Follow-up source adjustment: invalid measurement reasons are now restricted to
  the documented stable bounded set; Service/Worker timing identity checks also
  include project/configuration binding before a receipt is marked valid.
- Final source-bound Harness Release `win-x64` build with `--no-restore`, one
  MSBuild node, shared compilation disabled: exit `0`, warnings `0`, errors `0`.
- Final focused evidence: `focused-rebuild-measurement` exit `0` (`12/12`),
  adjacent `focused-timing` exit `0` (`9/9`). No additional validation class was
  started after these runs.
- Source remains HEAD
  `9e471e784754b4adece0c9c0a0f9efbe49ef9820`, dirty/unstaged/uncommitted; no
  protected state was staged or pushed. The original locked-restore `NU1004`
  runtime-identifier mismatch and all excluded checks remain as recorded above.
- Next actor: `resdb.verifier.deep`.
- Next action: review this final dirty snapshot and the original Result together;
  keep the review limited to TASK-022 measurement schema, publication isolation,
  and focused evidence.

### Coder Result Addendum 2 - 2026-09-08

- Large-route semantics tightened: `large_yaml` is `not_applicable` when the
  existing v4 summary is unpinned, and is populated only from a pinned v4
  summary. No result or routing behavior changed.
- Final isolated Harness Release build remained exit `0` with `0` warnings and
  `0` errors; `focused-rebuild-measurement` remained `12/12`, and adjacent
  `focused-timing` remained `9/9`.
- Source and task card remain the same dirty, unstaged, uncommitted snapshot;
  no commit, push, Unity, MCP, or excluded validation was performed.

### Verifier Result - 2026-09-09

- Verdict: `FAIL` (not `BLOCKED`). This was a frozen-scope, read-only review of
  the measurement schema, terminal publication boundary, identity bindings,
  collector, and recorded focused evidence. No files were modified, no Coder
  work was interrupted, and no new build or test was run.
- Reviewed source snapshot: `9e471e784754b4adece0c9c0a0f9efbe49ef9820`;
  staging remained empty. The recorded Harness Release build (`0` warnings,
  `0` errors), `focused-rebuild-measurement` (`12/12`), and adjacent
  `focused-timing` (`9/9`) were accepted as existing evidence, not rerun.
- `[P1-1]` Request identity owner mismatch: the measurement factory labels the
  external request as `resdb-index-worker-request-v3`, while the lifecycle
  request digest belongs to the canonical external editor command. An external
  measurement can therefore carry a schema label that does not own the digest
  it claims to bind.
- `[P1-2]` Artifact digest binding is incomplete: durable validity checks digest
  syntax but do not recompute and compare the actual result, lifecycle, Worker
  timing, and Service timing artifact bytes. A well-formed but unrelated digest
  can therefore be accepted as `measurement_status=valid`. Existing focused
  fixtures construct hashes manually and do not exercise the factory or the
  terminal integration path.
- Other frozen checks were satisfactory: fixed operation groups and statuses,
  checked collector/store, unpinned large-YAML `not_applicable` behavior,
  best-effort publication isolation, and focused command dispatch. The original
  locked-restore `NU1004` remains diagnostic evidence; excluded Unity, runtime,
  representative-resource, performance, and full-regression checks remain
  `NOT RUN`.

### Planner Disposition Pending User - 2026-09-09

- TASK-022 remains open as `FAIL` until the User chooses one disposition for
  P1-1 and P1-2: authorize a bounded repair, explicitly defer them, or accept
  the measurement-integrity risk. No Coder dispatch is authorized by this
  record.
- If repair is authorized, it must be a new focused attempt preserving the
  earlier Result, with source-bound request ownership, recomputed artifact
  digests, and terminal-integration fixtures. It must not expand into
  optimization, real-resource reads, Unity/MCP, or a full regression.
- Next actor: `User`.
- Next action: decide repair, defer, or risk acceptance for P1-1/P1-2.

### Planner Repair Authorization - 2026-09-09

- User decision: authorize a bounded repair of the two P1 findings. The prior
  `FAIL` Result remains immutable; this is a new focused attempt within
  TASK-022, not a replacement review or a new performance task.
- P1-1 repair: make the measurement factory's request schema and request digest
  identify the same canonical request bytes. The external editor-command path
  and the internal Worker-request path must each retain their own true schema
  owner; no field may label one artifact while hashing another.
- P1-2 repair: before a measurement is classified `valid`, recompute the actual
  SHA-256 from each accepted canonical result, lifecycle, Worker-timing, and
  Service-timing artifact and compare it with the receipt fields. Missing,
  unreadable, malformed, or mismatched artifacts invalidate measurement only,
  with a documented stable reason; they must not alter production result,
  lifecycle, generation, publication, acknowledgement, claim, cancellation,
  rollback, cleanup, retry, or recovery behavior.
- Fixture repair: add source-bound terminal-integration cases for one nominal
  valid external measurement and each relevant well-formed digest mismatch.
  The cases must exercise the factory/store/integration path rather than only
  hand-constructing a receipt and arbitrary hashes. Assert that production
  outcome remains unchanged on every diagnostic rejection.
- Repair scope is limited to the measurement implementation, its directly
  affected strict codecs/stores, focused fixtures, and this append-only task
  record. Do not redesign operation groups, timing phases, source-read policy,
  Parser/range/concurrency behavior, or any production result/lifecycle schema.
- Focused evidence: one locked-toolchain isolated Harness Release build with
  `--no-restore`, one MSBuild node, and shared compilation disabled; one
  `focused-rebuild-measurement` run; and one adjacent `focused-timing` run.
  Stop at the 10-minute role budget and report `PARTIAL` rather than silently
  retrying. Unity/MCP, runtime deployment, Full Rebuild, representative or
  large-resource reads, performance matrices, and full regression remain
  `NOT RUN`.
- Git boundary: no commit, staging, or push. Preserve all protected and
  unrelated dirty state. Coder must append a new Repair Result without
  rewriting prior entries, then hand the stable snapshot directly to
  `resdb.verifier.deep` for a finding-only recheck.
- Next actor: `resdb.coder.deep`.
- Next action: implement only this authorized P1 repair and run the listed
  focused evidence.

### Coder Repair Result - 2026-09-09

- Result: `COMPLETE` for the bounded P1 repair. Source identity is HEAD
  `9e471e784754b4adece0c9c0a0f9efbe49ef9820` with the TASK-022 implementation
  retained as a dirty, unstaged, uncommitted snapshot. No protected state was
  staged, cleaned, reset, or modified by this repair.
- Changed repair files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildMeasurement.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildMeasurementContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `docs/contracts/rebuild-measurement-foundation-v1.md`
  - `docs/tasks/TASK-022-rebuild-measurement-foundation.md`
- P1-1 closure: external measurements identify the canonical accepted editor
  command with `resdb-editor-command-v1` and its actual canonical SHA-256.
  Internal launched jobs identify the actual canonical per-job
  `resdb-index-worker-request-v3` file and SHA-256. The external terminal path
  passes its completed command into the diagnostic integration; Worker timing
  remains independently bound to the durable Worker request.
- P1-2 closure: a measurement is valid only after the factory re-reads the
  actual result, lifecycle, Worker timing, and Service timing artifacts,
  computes their SHA-256 values, and cross-checks job, request, launch,
  terminal, generation, and adjacent-artifact identities. Valid receipt
  publication and reading repeat the durable source checks. Stable invalid
  reasons now distinguish missing, malformed, and identity-mismatched request,
  result, lifecycle, Worker timing, and Service timing evidence.
- Deterministic fixtures: one external nominal-valid terminal path verifies the
  editor-command owner and all four actual artifact hashes; one internal
  nominal-valid path verifies the durable Worker request owner; one mismatch
  matrix covers result, lifecycle, Worker timing, and Service timing with
  separate jobs. Every diagnostic rejection retains the accepted
  `published` production result.
- Isolated locked Harness Release `win-x64`, `--no-restore`, one MSBuild node,
  disabled build servers/shared compilation, and temporary controlled artifact
  roots: the first compile exited `1` with `CS1503` because an optional-parameter
  method group could not bind to `Func<SourceBoundFixture, bool>`. The fixture
  was changed to an explicit lambda; the correction build exited `0` with
  `0` warnings and `0` errors. No restore or lock-file change occurred.
- Final focused evidence: `focused-rebuild-measurement` exited `0` with
  `15/15`; the one adjacent `focused-timing` run exited `0` with `9/9`.
- NOT RUN: Unity/Unity MCP, runtime publication or deployment, Full Rebuild,
  representative or large-resource reads, performance matrices,
  `focused-host`, lifecycle/full contract suites, and full regression.
- Scope deviation: one correction build followed the recorded compile-only
  failure; no additional test suite or broader validation was run. The focused
  test commands themselves were each run once.
- Residual risk: after an external claim is retired, a later receipt read can
  revalidate the request/claim digest through the durable lifecycle but cannot
  re-read the retired command file. The terminal factory therefore performs
  the canonical editor-command byte check before measurement publication; the
  internal Worker request and all four result/timing artifacts remain directly
  re-readable.
- Next actor: `resdb.verifier.deep`.
- Next action: perform a finding-only, read-only recheck of P1-1/P1-2 and their
  immediately adjacent focused fixtures on this stable dirty snapshot. Do not
  expand into a new audit or any excluded validation.

### Verifier Repair Recheck - 2026-09-09

- Verdict: `PASS`; no new findings were opened. This was a finding-only,
  read-only recheck of P1-1, P1-2, and their immediately adjacent fixtures.
  Verifier did not modify files or rerun the build or focused suites.
- P1-1: `CLOSED`. External measurements bind the canonical
  `resdb-editor-command-v1` bytes and true SHA-256 to lifecycle request/claim
  identity. Internal launched jobs bind the actual durable
  `resdb-index-worker-request-v3` file and SHA-256. Worker timing retains its
  independent durable Worker-request binding.
- P1-2: `CLOSED`. The factory rereads result, lifecycle, Worker timing, and
  Service timing artifacts, recomputes their durable byte digests, and checks
  job, request, launch, terminal, generation, and adjacent identities before a
  measurement is valid. Store publication/read repeats source binding for a
  valid receipt; diagnostic errors remain isolated from production outcomes.
- Adjacent fixtures: `PASS` by the accepted source-bound Coder evidence.
  External and internal nominal-valid paths plus four well-formed artifact
  mismatch paths exercise factory/store/integration. Each diagnostic rejection
  preserves the accepted published production outcome.
- Accepted Coder evidence: isolated Harness Release `--no-restore` build exit
  `0` with `0` warnings and `0` errors after the retained correction-build
  `CS1503`; `focused-rebuild-measurement` `15/15`; `focused-timing` `9/9`;
  scoped diff check exit `0`.
- `NOT RUN`: Unity/MCP, runtime deployment, Full Rebuild, real or large
  resources, performance matrices, full contracts, `focused-host`, and full
  regression. HEAD remained
  `9e471e784754b4adece0c9c0a0f9efbe49ef9820`; staging remained empty.

### Planner Final Disposition - 2026-09-09

- Final verdict: `PASS`; TASK-022 is `DONE`.
- Both measurement-integrity P1 findings are closed. The bounded measurement
  foundation is accepted as the comparison substrate for later Fast Full
  Rebuild work; this does not itself claim a performance improvement or
  authorize a real Full Rebuild.
- The retained locked-restore `NU1004`, correction-build `CS1503`, and external
  command retirement caveat are diagnostic history or bounded residual risk;
  none invalidates the final source-bound focused evidence.
- No further Coder or Verifier work is required for TASK-022. Source and task
  changes remain dirty, unstaged, and uncommitted pending an explicit User Git
  decision.
- Next actor: `Planner` and `User`.
- Next action: align TASK-023 source Evidence schema and generation migration
  boundary before creating or dispatching its task card.
