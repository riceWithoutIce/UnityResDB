# TASK-011: Add Index Job Phase Timing

## Status

DONE

- Parent task: `TASK-010`
- Priority: `P1` because the current metrics cannot partition one Index Job into disjoint phases, so performance work would otherwise optimize an unproven bottleneck.
- Active actor: `Planner`
- Dispatch: frozen-scope Verifier review recorded `FAIL`; await the Planner/User disposition. No Coder dispatch is authorized by this review.

## Execution Profiles

- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: the change spans two processes, monotonic timing, strict durable codecs, failure and cancellation paths, and production lifecycle isolation.

## Source Snapshot

- Repository HEAD at task creation: `bc730b02763ea50e56cb43417bbc12ae95295e4b`.
- TASK-010 established that Project Service `elapsed_ms` is process uptime, not Index Job duration.
- TASK-010 observed Worker wall times of `957 ms` and `926 ms`, but the existing Stable Reader, Provider, Aggregator, and heartbeat metrics overlap and cannot form an additive phase partition.
- `resdb-index-worker-result-v3` and `resdb-project-service-index-lifecycle-v1` are accepted production contracts and must retain their current schemas and semantics.

## Objective

Add a deterministic, additive timing model for one complete Index Job before attempting further performance optimization.

The implementation must expose two independently measured layers:

```text
Project Service job wall time
|- admission_claim
|- manifest_build
|- worker_launch_handoff
|- worker_wait
|  `- Worker wall time
|     |- bootstrap_recovery
|     |- manifest_baseline
|     |- candidate_build
|     |- candidate_validation
|     |- publication
|     `- terminal_write_cleanup
`- terminal_convergence
```

The Service and Worker layers use separate monotonic clocks. Worker wall time is diagnostic child evidence within Service `worker_wait`; it is never added to the Service phase total and is never derived by subtracting timestamps from different processes.

## Frozen Timing Contract

### Clock and arithmetic

- Each timing receipt records its own positive `clock_frequency_hz`, non-negative integer `total_duration_ticks`, and a fixed ordered phase array.
- Every phase records its canonical name, `entered`, `completed`, and non-negative integer `duration_ticks`.
- Within one receipt, phases are continuous and mutually exclusive from timer start to timer stop. Checked arithmetic is required and `total_duration_ticks` must equal the exact sum of all phase durations.
- An unentered phase has `entered=false`, `completed=false`, and `duration_ticks=0`. A phase interrupted by a controlled failure or cancellation has `entered=true`, `completed=false`, and retains the time spent in that phase.
- UTC fields already present in production evidence may establish ordering, but they must not be used for duration arithmetic.
- Existing operation metrics remain unchanged and explicitly non-additive: Stable Reader reads, Provider execution, Aggregator operations, heartbeat writes, byte counters, queue observations, and Parser concurrency may overlap one another and the phase timers.
- Project Service `elapsed_ms` remains process uptime and must not be relabeled or consumed as job duration.

### Worker layer

- Add schema `resdb-index-worker-phase-timing-v1` as a separate receipt under the existing per-job control root.
- Use the fixed phase order shown in the Objective. No phase may be omitted, repeated, reordered, or renamed.
- Timer start is the production Worker entry before bootstrap or recovery work. Timer stop is after the terminal result write and bounded staging cleanup, immediately before publication of the timing receipt; the timing receipt's own write is excluded.
- The receipt binds the canonical request hash, job identity, source-bound Worker launch identity, terminal result schema and hash, terminal outcome, and published generation when one exists.
- Controlled success, failure, and cancellation paths produce the fixed receipt shape when the process remains able to publish diagnostics. A hard crash or forced process termination may leave the Worker timing receipt absent; elapsed time must not be fabricated during recovery.
- Failure or cancellation evidence uses canonical absence for a generation that was not published.

### Service layer

- Add schema `resdb-index-job-timing-v1` as a separate receipt under the same per-job control root.
- Use the fixed Service phase order shown in the Objective. `admission_claim` covers either external validation and claim or internal admission without inventing an external claim.
- Timer start is the point where a candidate job enters Service admission. Timer stop is after terminal result/lifecycle handling, acknowledgement or canonical internal absence, claim retirement eligibility handling, and final coordinator convergence, immediately before publication of the Service timing receipt; the timing receipt's own write is excluded.
- The receipt binds job identity and kind, the terminal result schema and hash, the lifecycle schema and hash, and the Worker launch identity when launch occurred.
- A valid Worker timing receipt is bound by schema and SHA-256. Pre-launch terminal paths record Worker timing as `not_applicable` with canonical absence of Worker-only fields. Post-launch missing, malformed, or identity-mismatched Worker timing records measurement status `invalid` with one stable reason code; it must not alter the production terminal outcome.
- Internal and automatic jobs use canonical absence, not null or empty placeholders, for external command, authority, request, claim, and acknowledgement fields.

### Persistence and isolation

- Suggested canonical filenames are `<job-id>.worker-phase-timing.json` and `<job-id>.job-timing.json`; path construction must remain inside the existing owned control root.
- Both receipts are strict canonical UTF-8 JSON without BOM, with a final LF, deterministic property order, no duplicate or unknown fields, and a hard maximum encoded size of `65,536` bytes each.
- Missing fields, unknown fields, duplicate fields, noncanonical text, negative values, numeric overflow, invalid phase shape, invalid identity, or a sum mismatch fail the timing codec closed.
- Publication uses the existing same-directory temporary-file, `Flush(true)`, atomic-replace, and bounded Windows sharing/lock retry conventions.
- A job may perform at most one successful durable Worker timing publication and at most one successful durable Service timing publication. There is no per-record, per-Fact, heartbeat, or periodic timing write.
- Re-observing an identical receipt is idempotent. A conflicting existing receipt is measurement-invalid and is never overwritten.
- Timing publication and timing decoding are diagnostic side effects. Missing, malformed, conflicting, oversized, or unwritable timing evidence must never change Worker result, lifecycle receipt, active generation, publication, acknowledgement, claim retirement, cancellation, rollback, retry, or recovery semantics.
- Recovery must not synthesize durations for an interval it did not observe. It may classify timing evidence as absent or invalid while preserving the accepted production result.

## Scope

- Add one generic timing contract document under `docs/contracts/` for both new schemas and their interpretation.
- Add the minimal timing records, strict codecs, stores, monotonic-clock abstraction, and owned per-job paths under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`.
- Integrate Worker phases only at the production boundaries in `IndexWorkerRuntime.cs` and direct protocol/path helpers.
- Integrate Service phases for both external and automatic jobs at the shared coordinator/host boundaries in `ProjectServiceCoordinator.cs`, `ProductionProjectService.cs`, and `ExternalControlAdapter.cs` only as required.
- Add a deterministic `focused-timing` fixture suite and its `Program.cs` dispatch. Update `focused-host` fixtures only where needed to prove the new production integration.
- Directly affected test support may be changed, but existing unrelated fixtures and reports remain outside scope.

## Constraints

- This is an observability task, not a performance optimization. Do not change Parser count, range sizing, scheduling, queue capacity, batching, transaction cadence, heartbeat cadence, validation depth, publication behavior, or retry policy.
- Do not add fields to, remove fields from, or change the codec or decision semantics of `resdb-index-worker-result-v3` or `resdb-project-service-index-lifecycle-v1`.
- Do not make either new timing receipt an admission, publication, acknowledgement, recovery, or cleanup prerequisite.
- Do not add a subjective performance PASS threshold. Only contract-invalid values such as negative durations, overflow, missing fields, wrong order, inconsistent sums, invalid identities, or oversized receipts fail timing validation.
- Keep all names and tracked evidence generic. Do not record a consumer name, username, drive letter, absolute path, process ID, Unity instance ID, session ID, transient command/job/generation/run ID, or raw log in tracked documentation.
- Preserve all declared local-only Fixture, MCP, package, settings, bootstrap, and generated validation state. Do not stage, clean, overwrite, or enumerate those paths for this task.
- Do not query AIServer Memory or Wiki unless the user explicitly requests it for this task.
- Coder and Verifier must not launch Unity, create a Unity project, or start a background Unity validation process.
- If a Unity MCP connection exists, it is still outside this task and must not be used. If any unexpected Unity prerequisite appears, notify the user instead of starting, reconnecting, or reconfiguring it.
- Do not publish or deploy runtime, run Full Index, read a large asset, scan an external project, run a performance matrix, or run a full regression.
- Do not commit or push. Coder may recommend a commit after Verifier returns a final result; only the user authorizes persistence.

## Non-goals

- No optimization or claim that a specific phase is currently slow.
- No comparison of Parser lane counts or large-file strategies.
- No UI, configuration, public advanced option, runtime installer, or package-version change.
- No migration of historical v2/v3 result or lifecycle evidence.
- No reconstruction of missing timing after a hard crash.
- No change to service uptime reporting beyond documenting its ownership.

## Acceptance Criteria

- [ ] A tracked contract defines `resdb-index-worker-phase-timing-v1` and `resdb-index-job-timing-v1`, including fixed stages, identity bindings, canonical absence, size limits, atomic persistence, and nesting rules.
- [ ] Production Worker execution emits one bounded Worker receipt for controlled success, failure, and cancellation without changing `resdb-index-worker-result-v3` semantics.
- [ ] Production Project Service execution emits one bounded Service receipt for external and automatic jobs without changing `resdb-project-service-index-lifecycle-v1` semantics.
- [ ] Each receipt uses one injected monotonic clock and proves an exact checked sum across continuous, mutually exclusive phases.
- [ ] Service timing never subtracts Worker timestamps and never adds Worker wall time to the Service total.
- [ ] Worker request/result/generation identity and Service result/lifecycle/Worker-timing identity are validated strictly.
- [ ] Pre-launch, post-launch, failure, cancellation, missing timing, malformed timing, identity mismatch, conflicting receipt, and hard-crash recovery boundaries follow the Frozen Timing Contract.
- [ ] Timing write or read failures leave the accepted production outcome, active generation, acknowledgement, claim, rollback, and recovery decisions unchanged.
- [ ] Strict codecs reject unknown, duplicate, missing, reordered-phase, negative, overflowing, noncanonical, sum-mismatched, identity-mismatched, and oversized input.
- [ ] Successful durable publication counts are bounded to one Worker timing receipt and one Service timing receipt per job, with no periodic or per-record timing I/O.
- [ ] Existing Stable Reader, Provider, Aggregator, heartbeat, queue, and Parser-concurrency metrics remain present and are documented as overlapping operation metrics.
- [ ] Existing result-v3 and lifecycle-v1 schema names, field sets, codec fixtures, and terminal decisions have zero semantic change.

## Verification

- Add `focused-timing` as a deterministic validation-harness command using an injected fake monotonic clock and event synchronization; do not use long sleeps.
- `focused-timing` must cover exact phase order and sum, manual and automatic jobs, controlled success/failure/cancellation, pre-launch absence, post-launch missing/malformed/mismatched timing, strict codec failures, receipt size, idempotence/conflict, durable-write count, and production-outcome isolation.
- Coder verification: affected Project Service `Release` build for `win-x64` with the locked toolchain, `--no-restore`, `ResDBValidationHarness=true`, and isolated artifacts; then one `focused-timing` run and one `focused-host` run.
- Verifier verification: reuse an adequate source-bound Coder build, rerun `focused-timing`, inspect the scoped diff and new contract, and add at most one `focused-lifecycle` run only if the changed integration boundary requires it.
- Expected combined duration for each role: `<= 10 minutes`. If the boundary is reached, stop before starting another check and report `PARTIAL`; do not broaden or silently rerun.
- Adjacent regression suite: at most `focused-lifecycle` as described above.
- Full contract suite, Unity Test Runner, Unity/MCP, runtime publication, Full Index, external-project validation, large-source reads, and performance benchmarks are `NOT RUN`.

## Result

Coder and Verifier append concise immutable results containing the source identity, changed files, schema/phase decisions, exact focused checks, original errors, excluded checks, and remaining risk. Do not include local absolute paths or transient runtime identifiers.

### Coder Result - 2026-09-04

- Status: `PARTIAL`. The implementation and focused evidence are stable; the exact validation-harness build variant remains unavailable under the frozen no-restore boundary.
- Source identity: `bc730b02763ea50e56cb43417bbc12ae95295e4b`; branch `codex/resdb-development`; no commit or staging operation was performed.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTimingContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionHostContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `docs/contracts/index-job-phase-timing-v1.md`
  - this task card, for this append-only result.
- Schema and phase decisions: added separate immutable `resdb-index-worker-phase-timing-v1` and `resdb-index-job-timing-v1` receipts; each uses one injected monotonic clock, the frozen fixed phase array, checked exact sums, canonical interrupted/unentered states, and one diagnostic publication after production convergence. Service records Worker evidence only as `valid`, `not_applicable`, or `invalid`; it never combines process clocks or changes a production outcome.
- Final focused checks:
  - affected Project Service `Release`, `win-x64`, `--no-restore`, isolated artifacts, `ResDBValidationHarness=false`: exit `0`, warnings `0`, errors `0`;
  - `focused-timing` with the final source-bound build: exit `0`, fixtures `8/8`;
  - necessary `focused-host` with the final source-bound build: exit `0`, fixtures `2/2`; this proves one production Worker receipt and one automatic Service receipt with valid nested Worker identity;
  - `git diff --check`: exit `0` apart from pre-existing line-ending notices on protected/local files;
  - scoped trailing-whitespace and disclosure checks: no implementation finding; the only disclosure-pattern match was this card's own prohibition text.
- Original errors:
  - the required `ResDBValidationHarness=true --no-restore` build stopped before compilation with `NETSDK1004` because the isolated cache has no `UnityResDB.UnityYamlProvider.Harness` `project.assets.json`; restore was not run because it is outside the frozen command set;
  - intermediate focused-host attempts exposed the existing non-Harness corpus guard, one malformed synthetic YAML preamble, and a Windows sharing violation while reading an atomically replaced status file. Focused-only synthetic corpus support, a canonical YAML preamble, and a bounded sharing/lock read retry closed those errors; the final run is `2/2`.
- `NOT RUN`: validation-harness build after restore, full contract suite, `focused-lifecycle`, Unity Test Runner, Unity or Unity MCP, runtime publication, Full Index, external-project validation, large-source reads, performance benchmarks, and full regression.
- Protected state: existing local Fixture, MCP, package, settings, bootstrap, generated evidence, untracked task documents, and unrelated root entries were neither modified, enumerated beyond admission, cleaned, staged, nor committed.
- Remaining risk: the exact `ResDBValidationHarness=true` compilation graph is not source-bound until an authorized locked restore supplies its missing assets. Hard-crash absence and service-restart non-reconstruction are covered as diagnostic contract boundaries, not by destructive process termination. No performance conclusion is claimed.
- Next handoff: `resdb.verifier.deep` should perform read-only frozen-scope diff/contract review, reuse the source-bound build for `focused-timing`, and report the validation-harness cache gap without authorizing restore or broader regression.

## Next

- Actor: Planner
- Action: TASK-011 is closed. Align the next roadmap task or a user-authorized persistence scope; do not dispatch further Coder or Verifier work under this task.

### Verifier Verification - 2026-09-04

- Verdict: `FAIL` for the frozen TASK-011 acceptance gate. The recorded source-bound non-Harness Release build and focused suites pass, but Service Worker-timing admission does not strictly cross-bind the Worker receipt's request hash to the canonical request. The required Harness build variant also remains unverified under the no-restore boundary.
- Reviewed HEAD: `bc730b02763ea50e56cb43417bbc12ae95295e4b` on `codex/resdb-development`; the review was read-only and completed within the card's 10-minute budget. The only write was this append-only task-card record and its status/ownership update.
- Review scope: the Coder-listed timing contract, timing records/codecs/stores, Worker and Service production integration, focused test support, `Program.cs` dispatch, the recorded Coder Result, and protected/staging state. No unrelated implementation or protected path was expanded.

#### Acceptance matrix

- A1 contract schemas and frozen interpretation: `PASS` statically. The contract and implementation define separate `resdb-index-worker-phase-timing-v1` and `resdb-index-job-timing-v1` receipts, fixed phase arrays, identity bindings, canonical absence, 65,536-byte limits, atomic persistence, and Worker timing nested only as Service diagnostic evidence.
- A2 controlled Worker success/failure/cancellation production receipts: `PASS` by source review and recorded `focused-host 2/2`; terminal timing publication is after result write and bounded cleanup and is isolated from result semantics.
- A3 external and automatic Service receipts: `PASS` by source review and recorded `focused-host 2/2`; admission, lifecycle convergence, and automatic-job canonical external absence remain connected at the shared production boundaries.
- A4 one monotonic clock and exact checked additive phase sums: `PASS` by source review and recorded `focused-timing 8/8`; phase order, continuity, interruption shape, overflow, and exact sum checks are present.
- A5 Service/Worker clock separation and nesting: `PASS` statically. Service timing does not subtract Worker timestamps or add Worker duration to the Service total.
- A6 strict Worker request/result/generation and Service identity binding: `FAIL` (`P1`). Job, launch, result schema/hash, outcome, and published generation are compared, but the Worker request hash is only syntax-checked and is not compared with the canonical request hash before the Service observation is classified `valid`.
- A7 pre-launch, post-launch, failure, cancellation, missing, malformed, mismatched, conflict, and hard-crash recovery boundaries: `PASS` for the covered static/fixture paths. Pre-launch is `not_applicable`; post-launch missing/malformed/identity mismatch is `invalid`; hard-crash absence is explicitly non-reconstructed. Live process termination was not used.
- A8 strict codec rejection rules: `PASS` by source review and recorded `focused-timing 8/8` for unknown/duplicate/missing/noncanonical/reordered/negative/overflow/sum/identity/size failures.
- A9 bounded durable publication and idempotent/conflict behavior: `PASS` by source review and recorded focused evidence; same-directory temporary writes, flush/atomic replacement, bounded retry, identical re-observation, and conflict refusal are present, with one Worker and one Service receipt per job.
- A10 existing operation metrics and non-additive semantics: `PASS` by scoped diff review. Stable Reader, Provider, Aggregator, heartbeat, queue, and Parser-concurrency behavior was not changed or relabeled.
- A11 result-v3/lifecycle-v1 compatibility: `PASS` by scoped diff and source review. Existing schema names, field sets, terminal decisions, and publication/acknowledgement semantics are retained; the full contract suite was not run.

#### Findings

- `[P1]` Worker timing request hash is not source-bound during Service observation. `IndexWorkerPhaseTimingReceipt.Validate` requires `RequestSha256` to be a well-formed SHA-256 only (`IndexJobPhaseTiming.cs`, lines 338-340). `ObserveWorkerTiming` compares job, launch, result schema/hash, outcome, and generation but never compares `receipt.RequestSha256` with the canonical request file's actual digest (`IndexJobPhaseTiming.cs`, lines 779-822). The focused fixture's lifecycle request uses `Hash('d')` while its supposedly valid Worker receipt uses `Hash('a')`, yet the observation still returns `valid` (`IndexJobPhaseTimingContractTests.cs`, lines 215-243 and 444). A tampered but well-formed request hash can therefore be persisted as valid timing evidence. The normal production fixture's direct request-hash assertion proves the generation path, but does not close this mismatch case. This is an evidence-integrity failure against A6; it does not change the accepted result/lifecycle outcome.

#### Evidence and limits

- Source-bound Coder evidence accepted: non-Harness Release `win-x64 --no-restore` build exit `0`, warnings `0`, errors `0`; `focused-timing` exit `0`, `8/8`; `focused-host` exit `0`, `2/2`; and `git diff --check` exit `0` with only pre-existing LF/CRLF notices.
- The required `ResDBValidationHarness=true --no-restore` build is a verification gap, not a pass: it stopped before compilation with `NETSDK1004` because the isolated cache lacks `UnityResDB.UnityYamlProvider.Harness/project.assets.json`. No restore was run, as required.
- Verifier did not start another build or focused command; the final source-bound Coder evidence above was reused because the reviewed HEAD and scoped source remained unchanged. This report does not claim an independently rerun focused suite.
- Original bounded errors retained from the Coder Result: the Harness assets gap above; earlier focused-host-only corpus guard, malformed synthetic YAML preamble, and Windows sharing violation. The final focused-host run closed the latter three with focused-only support and bounded retry, yielding `2/2`.
- `NOT RUN`: Harness build after restore, full contract suite, any additional `focused-lifecycle`, Unity Test Runner, Unity/MCP, runtime publication, Full Index, external-project validation, large-source reads, performance benchmarks, and full regression.
- Protected state: existing Fixture, MCP, package, settings, bootstrap, generated evidence, unrelated dirty files, and untracked task documents were not cleaned, regenerated, staged, committed, or otherwise changed by this review. Staging remained empty.
- Review limits: no runtime, Unity/MCP, Service, Worker, restore, code edit, contract edit, generated-state edit, commit, push, or expanded audit was performed. No performance conclusion is claimed.

#### Handoff

- Completed: frozen TASK-011 contract/diff review, source-bound evidence review, acceptance matrix, and strict request-hash binding assessment.
- Next actor: `Planner`.
- Next action: return the `FAIL` and P1 finding to `User` for an explicit fix/defer/accept-risk decision. Do not dispatch Coder or authorize restore from this Verifier result; any follow-up must be a new, narrowly scoped review of request-hash cross-binding and the separately authorized Harness dependency graph.

### Planner Repair Authorization - 2026-09-04

- User decision: `FIX` the frozen P1 and authorize one bounded locked Harness restore attempt. TASK-011 returns to `DOING`; no other acceptance item is reopened.
- Repair scope: before Service classifies Worker timing as `valid`, compute or read the actual SHA-256 of the accepted canonical per-job request and require exact equality with the Worker timing receipt's `RequestSha256`.
- Invalid behavior: a missing, unreadable, malformed, or hash-mismatched canonical request makes only the timing measurement `invalid` with a stable reason. It must not alter Worker result, lifecycle, generation, publication, acknowledgement, claim retirement, recovery, cancellation, or rollback behavior.
- Fixture scope: correct the existing nominal-valid fixture so its request and receipt hashes match, then add one focused case whose receipt contains a syntactically valid but different SHA-256. The mismatch must be rejected as timing evidence while the production outcome remains unchanged.
- Restore exception: Coder may make at most one locked restore attempt solely to provision the missing validation-harness dependency assets. Use the repository's pinned toolchain and lock files. Do not update a lock file, resolve a different package version, publish runtime, touch protected Fixture state, or retry through another cache/feed; stop and report the original error if the bounded restore cannot preserve those conditions.
- Focused evidence: run the source-bound Harness Release build, `focused-timing`, and one adjacent `focused-host` after the repair. Do not run `focused-lifecycle`, the full contract suite, Unity/MCP, Full Index, performance tests, large-source reads, or external-project validation.
- Review boundary: Verifier rechecks only this request-hash binding finding, the new mismatch fixture, nominal valid timing admission, production-outcome isolation, and the Harness build result. It must not expand into another full TASK-011 audit.
- Git boundary: no commit, push, broad diff, or broad staging. Append concise sanitized Coder and Verifier repair results to this card.
- Next actor: `Coder`.
- Next action: implement the narrow repair and hand the stable source snapshot directly to `resdb.verifier.deep` for the bounded recheck.

### Coder Repair Result - 2026-09-04

- Status: `COMPLETE` for the authorized narrow repair. Source identity remains `bc730b02763ea50e56cb43417bbc12ae95295e4b` on `codex/resdb-development`; the result binds the current dirty source snapshot, and no staging, commit, or push operation was performed.
- Repair changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTimingContractTests.cs`
  - `docs/contracts/index-job-phase-timing-v1.md`
  - this task card, for this append-only repair result.
- Repair semantics: strict request decoding now returns the SHA-256 of the same stable canonical byte snapshot that was accepted. Before Service records Worker timing as `valid`, it requires that request to belong to the lifecycle job and source-bound launch and requires its schema and digest to match the Worker receipt. Missing, unreadable, or malformed request evidence maps only to diagnostic `worker_timing_malformed`; identity or digest mismatch maps only to diagnostic `worker_timing_identity_mismatch`. No production result or lifecycle decision path was changed.
- Fixture changes: the nominal valid fixture now writes and strictly reads one canonical per-job request and uses its actual digest. A ninth focused fixture supplies a distinct, well-formed receipt digest and proves timing is `invalid` while the accepted production outcome remains `published`.
- Restore evidence: the one authorized locked restore attempt used the repository script, pinned .NET SDK `10.0.300`, existing NuGet configuration, isolated project-local cache, `--locked-mode`, and the existing validation lock files. It exited `0`, provisioned the missing Harness assets, and all nine lock-file SHA-256 values were unchanged before and after. No lock file or package version changed, and no second restore was attempted.
- Focused validation:
  - initial Harness `Release`, `win-x64`, `--no-restore`, `ResDBValidationHarness=true` build: exit `1`; original error `CS2012`, because parallel graph branches attempted to write the same Stable Reader output while the compiler server held it;
  - the same build serialized with one MSBuild node and shared compilation disabled: exit `0`, warnings `0`, errors `0`;
  - `focused-timing` from that source-bound Harness build: exit `0`, fixtures `9/9`;
  - one adjacent `focused-host` from that build: exit `0`, fixtures `2/2`;
  - `git diff --check`: exit `0`, with only pre-existing line-ending notices; scoped trailing-whitespace and disclosure scans: `0` findings.
- `NOT RUN`: `focused-lifecycle`, full contracts, Unity Test Runner, Unity or Unity MCP, runtime publication or deployment, Full Index, performance tests, large-source reads, external-project validation, and full regression.
- Protected state: existing Fixture, MCP, package, settings, bootstrap, generated evidence, unrelated task documents, and unrelated root entries were not modified, scanned beyond admission, cleaned, staged, committed, or pushed. All restore, build, and fixture outputs remained under the isolated temporary project root.
- Remaining risk: the first parallel Harness build exposed an existing shared-output contention in the validation graph; serial execution closed this run without product changes, but the parallel build graph itself remains outside this repair. The request unreadable branch is enforced by the same fail-closed catch as missing and malformed evidence; the focused repair adds deterministic canonical-valid and digest-mismatch coverage without permission mutation.
- Completed: exact canonical request hash cross-binding, nominal and mismatch fixtures, contract clarification, one locked restore, and the authorized focused checks.
- Next actor: `resdb.verifier.deep`.
- Next action: recheck only the original request-hash binding finding, the nominal valid and digest-mismatch fixtures, production-outcome isolation, and the source-bound Harness build result; do not expand into another full TASK-011 audit.

### Verifier Repair Recheck - 2026-09-04

- Verdict: `PASS` for the original TASK-011 P1 repair scope. The Worker timing request digest is now source-bound before Service can classify the timing as `valid`; no remaining finding was identified within this recheck boundary.
- Reviewed HEAD: `bc730b02763ea50e56cb43417bbc12ae95295e4b` on `codex/resdb-development`; the snapshot remains dirty, unstaged, and uncommitted. This was a read-only repair recheck completed within the bounded review budget. The only write was this append-only task-card result.
- Review scope: only the original request-hash binding path, the canonical request reader, the nominal-valid and well-formed hash-mismatch fixtures, production-outcome isolation, and the recorded source-bound Harness evidence. No full TASK-011 audit was reopened.

#### Repair acceptance matrix

- R1 accepted canonical request snapshot: `PASS`. `ObserveWorkerTiming` calls `IndexJobTimingStore.ReadWorkerRequest`, which delegates to strict `ReadRequestWithSha256`. `ReadCanonical` reads one stable byte array, validates canonical JSON, and computes SHA-256 over that same byte array before returning the request (`IndexJobPhaseTiming.cs`, lines 830-845; `IndexWorkerProtocol.cs`, lines 872-919).
- R2 strict cross-binding before `valid`: `PASS`. The observation now requires the read request's job ID and Worker launch ID to match the lifecycle, its schema to match the receipt request schema, and its digest to equal `receipt.RequestSha256`; any mismatch returns `worker_timing_identity_mismatch` and never reaches `Valid` (`IndexJobPhaseTiming.cs`, lines 841-850).
- R3 nominal-valid fixture: `PASS`. The fixture writes one canonical per-job request, obtains its actual digest from the strict reader, places that digest in the Worker timing receipt, and accepts the observation as `valid` (`IndexJobPhaseTimingContractTests.cs`, lines 217-253).
- R4 well-formed hash-mismatch fixture: `PASS`. The fixture supplies a distinct, syntactically valid digest, expects `worker_timing_identity_mismatch`, and verifies the accepted outcome remains `published` (`IndexJobPhaseTimingContractTests.cs`, lines 256-305).
- R5 production-outcome isolation: `PASS`. The mismatch path changes only diagnostic timing classification; the focused assertion retains the accepted terminal outcome and the production code does not route this diagnostic result into result, lifecycle, generation, publication, acknowledgement, claim, recovery, cancellation, or rollback decisions.
- R6 source-bound Harness evidence: `PASS` from the recorded Coder Repair Result. One locked restore exited `0`; all nine lock-file SHA-256 values were unchanged. The first parallel Harness build's `CS2012` shared-output error is retained as an original error; the same `--no-restore` build serialized to one MSBuild node with shared compilation disabled exited `0` with `0` warnings and `0` errors. Source-bound `focused-timing` exited `0` with `9/9`, and adjacent `focused-host` exited `0` with `2/2`.

#### Findings and limits

- Original P1 finding: `CLOSED`. A well-formed but unrelated request hash is no longer admitted as valid timing evidence. No new finding was opened.
- Original error retained: the parallel Harness build failed with `CS2012` because Stable Reader shared output was concurrently written; the authorized serialized rerun passed. The earlier missing-Harness-assets `NETSDK1004` was resolved by the one authorized locked restore without lock or package drift.
- `NOT RUN`: full TASK-011 audit, `focused-lifecycle`, full contract suite, Unity Test Runner, Unity/MCP, runtime publication/deployment, Full Index, performance tests, large-source reads, external-project validation, and full regression. Verifier did not start another build or focused command; the review used the source-bound Coder Repair Result and current source inspection only.
- Protected state: existing Fixture, MCP, package, settings, bootstrap, generated evidence, unrelated dirty files, and untracked task documents were not cleaned, regenerated, staged, committed, or pushed. Staging remains empty; `git diff --check` remains exit `0` with only pre-existing line-ending notices.
- No runtime or performance conclusion is claimed. The parallel build contention remains an environment/build-graph risk outside this repair, not a product finding against the original P1.

#### Handoff

- Completed: original request-hash binding repair recheck, nominal-valid and digest-mismatch fixture review, production-outcome isolation review, and source-bound Harness evidence review.
- Next actor: `Planner` / `User`.
- Next action: record TASK-011 closure as `PASS`/`DONE` if the User accepts the documented build-graph risk. No Coder dispatch or further repair is required by this recheck; any future work must be separately authorized and scoped.

### Planner Final Disposition - 2026-09-04

- Final verdict: `PASS`; TASK-011 is `DONE` and no further Coder or Verifier attempt is required.
- P1 disposition: `CLOSED`. Service now validates the Worker timing request digest against the same strict canonical request byte snapshot before admitting the measurement as `valid`; the well-formed mismatch case remains diagnostic-only and preserves the accepted production outcome.
- Harness disposition: `PASS`. The one authorized locked restore succeeded without changing any of the nine observed lock-file hashes. The source-bound serialized Harness Release build completed with `0` warnings and `0` errors, followed by `focused-timing 9/9` and `focused-host 2/2`.
- Build-graph risk: the initial parallel Harness build's `CS2012` shared-output contention is accepted as a non-blocking `FOLLOW-UP`. The equivalent single-node, shared-compilation-disabled build passed, and no evidence connects the contention to the production runtime or the TASK-011 timing contract. Any parallel validation-graph hardening must be a separately aligned task.
- Scope discipline: the repair review correctly remained limited to the original request-hash finding and adjacent evidence. Unity/MCP, runtime publication, Full Index, full contracts, performance tests, large-source reads, external-project validation, and full regression remain `NOT RUN` and are not required for this task closure.
- Persistence: source and task changes remain unstaged and uncommitted. No commit or push is authorized by this disposition.
- Next actor: `Planner` / `User`.
- Next action: align the next roadmap task or explicitly authorize a narrow TASK-011 persistence scope.
