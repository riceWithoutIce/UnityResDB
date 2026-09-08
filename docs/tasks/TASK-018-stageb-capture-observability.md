# TASK-018: Stage B capture observability

## Status

DONE

- Active actor: `Planner`
- Active writer: `none`
- Dispatch: Coder implementation, finding-only repair, and authorized Verifier
  runtime closure are complete. No production deployment or representative
  resource access was authorized.

- Parent task: `TASK-017`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this slice joins monotonic phase accounting, strict durable
  evidence, cooperative cancellation, atomic publication, and cleanup failure
  behavior. A timing or outcome error could make a later representative result
  untrustworthy even when the Dataset itself is valid.

## Objective

Implement the Stage B measurement and control foundation accepted by TASK-017
without running Stage B. One Dataset Manifest capture must expose exact,
non-overlapping phase timing, bounded coalesced progress, one strict terminal
receipt, and an internal 60-minute cooperative cancellation wall.

The implementation must keep correctness and performance independent. A valid
Dataset completed after the performance target remains valid and is classified
as `performance_target_missed`; invalid or unproven evidence never becomes a
performance result.

## Frozen Design

### Timing phases

Use one monotonic clock and the exact ordered top-level phases below:

| Phase | Initial target |
| --- | ---: |
| `pre_inventory` | `<= 60 seconds` |
| `stable_capture` | `<= 420 seconds` |
| `post_inventory` | `<= 60 seconds` |
| `identity_revalidation` | `<= 30 seconds` |
| `manifest_finalize` | `<= 25 seconds` |
| `atomic_publish` | `<= 5 seconds` |
| `owned_cleanup` | `0` on success; `<= 120 seconds` after cancellation/failure |

The six successful-path targets sum to the `<= 600 second` capture target.
Intervals are half-open, adjacent phases share one boundary tick, unentered
phases are zero, and checked phase ticks sum exactly to `capture_wall_ticks`.
Nested byte, record, hash, stream, CPU, memory, or I/O diagnostics are never
added to top-level wall time.

A phase target miss is diagnostic detail. The top-level outcome is
`performance_target_missed` only when a technically valid capture exceeds the
600-second total target. The 3,600-second wall requests cancellation exactly
once; it is not a performance target and does not authorize force-kill, retry,
scope reduction, fallback, or automatic tuning.

### Acceptance-only versus production-equivalent cost

The receipt must label phase roles so later analysis does not treat every Stage
B cost as a required production-build cost:

- `stable_capture`, `manifest_finalize`, `atomic_publish`, and owned failure
  cleanup are production-equivalent candidates;
- the complete `post_inventory` and complete `identity_revalidation` passes are
  acceptance-strengthening candidates whose production necessity remains a
  later evidence-based decision; and
- `pre_inventory` contains both necessary scope discovery and any
  acceptance-only canonical sealing cost, which must remain separately
  diagnosable where practical.

This task does not remove, weaken, or reclassify any current safety check.

### Local evidence

Add strict, versioned local schemas for:

- `resdb-representative-capture-status-v1`, an atomically replaced live status;
  and
- `resdb-representative-capture-result-v1`, one create-new terminal receipt.

The canonical local layout is:

```text
<capture>/
  capture-status.json
  capture-result.json
  dataset/
    manifest.json
    records-by-path.jsonl
```

The Dataset directory remains exactly the existing two-file atomic publication.
Status or result publication never makes an incomplete Dataset trustworthy.
Stage C must require a valid terminal receipt bound to the published Dataset
Manifest when the outcome is technically valid.

Both schemas use strict canonical JSON, UTF-8 without BOM, one trailing LF,
safe-integer arithmetic, a 64 KiB cap, duplicate/unknown-field rejection, and
project-local containment. They contain aggregate counters and stable reasons,
not source paths, content hashes, machine/user identity, or console disclosure.
Private binding digests needed for local integrity remain local and bounded.

The final receipt records:

- exactly one of `technical_pass`, `performance_target_missed`, `cancelled`,
  `blocked`, or `deferred`;
- monotonic frequency, each phase entered/completed flag and duration ticks,
  exact `capture_wall_ticks`, and per-phase target comparisons;
- monotonic records, source/meta bytes, stable-hash passes, final identity
  checks, and maximum open streams;
- cancellation source and request tick when applicable;
- stable terminal reason/detail, including `failed_preserved` only as detail
  beneath `blocked`; and
- successful Dataset Manifest binding or canonical absence when no trustworthy
  Dataset was published.

Final receipt persistence happens after the capture timing snapshot is sealed
and therefore cannot recursively include its own write duration. A later real
run must measure outer command wall time independently and report the bounded
difference from `capture_wall_ticks` as control/reporting overhead. That
overhead cannot be hidden inside a content phase or added twice.

### Progress and cancellation

- Progress exposes current phase, elapsed ticks, monotonic processed-record and
  byte counters, completed phase snapshots, cancellation observation, and
  terminal state.
- Per-record activity updates memory only. Durable status publication occurs on
  startup, phase transition, first cancellation observation, terminal state,
  and at most once per two-second interval.
- Durable status writes are serialized and coalesced. A slow write cannot queue
  timer ticks or allow more than one outstanding publication.
- Existing Ctrl+C cancellation and the internal 3,600-second wall join one
  cancellation token while retaining distinct stable cancellation sources.
- After cancellation observation, no new source or `.meta` stream opens, no
  Manifest finalization starts, and no atomic Dataset publication begins.
- If Dataset publication committed before cancellation was observed, retain the
  valid Dataset. Otherwise cleanup only positively owned staging.
- A completed cleanup may end `cancelled`; cleanup failure or unconfirmed
  termination is `blocked`. A cleanup target miss remains visible detail and
  grants no force-kill authority.

## Scope

- The representative Dataset preparer and command dispatcher.
- New focused timing/status/result primitives and strict codecs.
- Representative Dataset contract fixtures using synthetic temporary inputs.
- A validation-only focused entry if required; the installed production
  command surface must remain exactly the three accepted Stage 4A commands.
- The specific Dataset Manifest/observability contracts, contract index, and
  this task card.

## Constraints

- Do not enumerate, open, or hash any representative project resource or
  `.meta`. Do not invoke a real `representative-prepare-manifest` capture.
- Do not start, connect, restart, or configure Unity or Unity MCP.
- Do not run compose, preflight, Service, Worker, Parser/Provider workloads,
  index, Full Rebuild, runtime deployment, or full regression.
- Tests must be deterministic: use an injected monotonic clock, manual deadline
  signal, captured writers, and event synchronization. Do not use long sleeps or
  wait for real 10/60/120-minute boundaries.
- Preserve source immutability, create-new output, same-volume atomic Dataset
  publication, strong identity, inventory equality, and owned-staging cleanup.
- Do not change roots/excludes, Provider coverage, Parser/Worker counts,
  capacity, SQLite, query semantics, or the five top-level outcomes.
- Keep instrumentation off per-byte and per-reference hot paths. It must not
  introduce one durable write per file or reference.
- Preserve unrelated local and protected state. Do not create a Unity validation
  project or write generated evidence outside the existing project-local test
  ownership boundary.
- Use generic library wording. Do not record a consumer name, physical project
  path, resource path/content, endpoint, PID, user/machine identity, or
  run-specific private identity in tracked files.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not commit, push, create a branch/worktree, or require a commit to continue.

## Non-goals

- Running or authorizing TASK-016 Stage B or Stage C.
- Implementing the Unity Window Estimate/Admission, Diagnostics, Coverage, or
  Repair/Rebuild UI.
- Deciding which acceptance-strengthening scans may later be removed from the
  production build path.
- Optimizing a phase, changing concurrency, or tuning a target from synthetic
  results.
- Deploying the modified Runtime into another project.

## Acceptance Criteria

- [ ] One strict phase timer proves exact order, half-open boundaries, checked
  arithmetic, zero unentered phases, interruption semantics, and exact sum.
- [ ] Success below/above target, user cancellation, 60-minute deadline
  cancellation, ordinary failure, publication race, cleanup success/failure,
  and receipt-write failure have deterministic outcome fixtures.
- [ ] Status counters are monotonic; durable updates are serialized, coalesced,
  bounded to the frozen events/interval, and cannot accumulate timer work.
- [ ] A valid terminal receipt is create-new, strict, bounded, source-bound, and
  required before Stage C may trust a successful Dataset.
- [ ] Cancellation opens no new content stream and cannot finalize or publish a
  not-yet-committed Dataset; owned staging and stream resources reach zero.
- [ ] Phase roles and target misses remain diagnostic and do not weaken any
  correctness, publication, cancellation, or rollback gate.
- [ ] The production distribution still exposes exactly the three accepted
  representative commands and contains no validation Harness dependency.

## Verification

- Build only the affected Project Service validation target in Release using
  the existing locked toolchain; use `--no-restore` when current assets permit.
- Run one focused representative observability/Manifest fixture entry containing
  only the new and immediately adjacent Dataset tests.
- Run the existing production distribution isolation check only if the focused
  change touches command dispatch or production assembly composition.
- Run scoped `git diff --check` and a targeted disclosure scan over changed
  files.
- Expected total verification duration: `<= 10 minutes`. Stop and notify the
  User before expanding or restoring missing dependencies.
- Adjacent regression: existing Representative Dataset Manifest fixtures only.
  Do not run the full representative composition/preflight suite or full
  contract matrix by default.

## Result

Coder and Verifier append concise changed-file, focused-test, timing-contract,
and remaining-risk results. No result from this task authorizes a real Stage B
capture.

### Coder Result - 2026-09-07

- Status: `COMPLETE` for the frozen implementation and focused deterministic
  validation. Source identity is branch `codex/resdb-development`,
  `HEAD=620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`, with the current dirty source
  snapshot. No staging, commit, push, branch, or worktree operation occurred.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeCaptureObservability.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeCaptureObservabilityContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeDatasetManifest.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectCommandDispatcher.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectEntryComposer.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectEntryCompositionContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `docs/contracts/representative-capture-observability-v1.md`
  - `docs/contracts/representative-capture-status-v1.schema.json`
  - `docs/contracts/representative-capture-result-v1.schema.json`
  - `docs/contracts/representative-dataset-manifest-v1.md`
  - `docs/contracts/README.md`, preserving its pre-existing unrelated dirty content.
  - this task card, for this append-only Coder Result.
- Implementation: one injected monotonic clock now covers the seven ordered,
  adjacent top-level phases, including pre-inventory scope sealing and root
  validation. Checked phase ticks sum exactly to capture wall ticks; unentered
  phases stay zero; interrupted work and owned cleanup remain distinct. The
  existing Dataset Manifest schema and two-file atomic Dataset publication are
  unchanged.
- Evidence and control: strict 64 KiB canonical status/result v1 codecs use
  project-local containment, atomic status replacement, create-new terminal
  result publication, duplicate/unknown rejection, and safe-integer validation.
  Per-record counters update memory only. Startup, phase, first cancellation,
  terminal, and at-most-two-second periodic status writes are serialized and
  coalesced. Result persistence starts after timing is sealed.
- Cancellation and trust: Ctrl+C, external cancellation, and one 3,600-second
  cooperative deadline retain the first stable source. Cancellation is checked
  immediately before Stable Reader source/meta work, inventory source-prefix and
  meta streams, Manifest finalization, and Dataset publication. Cleanup proceeds
  even when status persistence fails. Composition now rejects a missing,
  malformed, non-successful, or scope/Dataset/Manifest-mismatched terminal
  receipt before reading Dataset records.
- Final focused validation:
  - pinned SDK `10.0.300`, Project Service `Release`, `win-x64`, serialized
    `dotnet build --no-restore`, validation-only command included, all nested
    artifact roots under the existing isolated test project: exit `0`, warnings
    `0`, errors `0`;
  - `focused-representative-observability --project-root <isolated-project-root> --run-id <synthetic-run-id>`:
    exit `0`, fixtures `19/19` (`9/9` new observability, `9/9` adjacent Dataset
    Manifest, `1/1` focused Stage C receipt binding);
  - source-bound Sidecar `Release win-x64` isolated `dotnet publish --no-restore`
    with production runtime properties: exit `0`;
  - existing `Verify-Distribution.ps1` against that non-activated isolated
    output: exit `0`; the production distribution retained exactly the three
    representative commands and no focused/Harness dependency;
  - both JSON schemas parsed successfully; final scoped `git diff --check`
    exited `0`; new-file trailing-whitespace findings `0`; internal-link targets
    `4/4`; generic disclosure findings `0`.
- Intermediate errors retained:
  - the first compile found two `CS0411` generic inference errors and one
    `CS1061` name-shadowing error in the new codec; all were corrected;
  - one intentionally over-narrow `--no-dependencies` build reached copy and
    returned two `MSB3030` missing ProjectReference-output errors; the normal
    locked ProjectReference graph then built successfully without restore;
  - the first focused run returned `8/18` because the evidence writer reused the
    unrelated External Control ownership root; the writer was corrected to use
    the existing representative report-root containment and the final run is
    `19/19`;
  - one intermediate compile exposed malformed escaped path separator literals
    in the new containment method; the literals were corrected before final
    validation.
- `NOT RUN`: real Stage B or any representative resource read, Stage C execution,
  Unity or Unity MCP, Runtime installation/activation/deployment, Service,
  Worker, Parser/Provider workload, index or Full Rebuild, performance testing,
  external-project validation, restore, and full regression.
- Protected state: existing Fixture, MCP, package, settings, bootstrap,
  generated evidence, roadmap, unrelated contracts/tasks, and unrelated root
  entries were not staged, reverted, cleaned, or enumerated. Build, focused
  fixture, and non-activated distribution outputs stayed in the existing
  project-local isolated test ownership root.
- Remaining risk: no synthetic fixture can establish real representative
  duration or phase distribution; that remains a separately authorized Stage B
  measurement. Production timer scheduling is covered with a deterministic slow
  writer and non-queuing concurrency fixture, not a real two-second wait.
  Pre-observability Datasets intentionally lack the new terminal trust receipt
  and cannot enter Stage C without a new capture.
- Completed: frozen implementation, focused deterministic evidence, adjacent
  Dataset regression, strict contract documentation, and production distribution
  isolation.
- Next actor: `resdb.verifier.deep`.
- Next action: perform read-only frozen-scope diff and contract review, rerun the
  focused selector from a source-bound build if needed, and report findings to
  the User/Planner. Do not run or authorize real Stage B.

## Next

- Actor: `User` and `Planner`
- Action: review and authorize dispatch of this implementation card. After a
  focused PASS, align a separate Estimate/Admission and Diagnostics user-tool
  task before any runtime deployment or TASK-016 Stage B authorization.

### Verifier Result - 2026-09-07

- Verdict: `FAIL`; frozen-scope read-only review completed with one `P1`
  observability finding and no `BLOCKER`. No real capture or runtime action was
  performed.
- Finding `[P1]`: inventory byte counters do not always describe actual content
  bytes read. `ProductionProjectService.cs:910-960` opens and reads a bounded
  prefix for every structured-extension source before the prefix may classify
  that source as `opaque`, while
  `RepresentativeDatasetManifest.cs:715-722` charges the prefix only when the
  final class remains `yaml_candidate`. A legitimate binary `.asset`,
  `.prefab`, or other structured-extension input therefore omits both its pre-
  and post-inventory prefix reads from `source_content_bytes_read`. Conversely,
  the pre/post inventory accumulation charges the complete fingerprint length
  of an oversized `.meta`, although `ProductionProjectService.cs:964-972`
  returns `meta_input_too_large` before opening its content stream. The durable
  receipt can therefore undercount source reads or overcount meta reads, so its
  frozen byte evidence is not trustworthy even though Dataset correctness and
  publication remain fail-closed. The adjacent fixture already includes a
  binary missing-meta structured-extension input, but asserts only legacy
  Manifest telemetry and never the preparer's terminal receipt counters.
- Static checks accepted: the seven ordered phase timer uses one monotonic
  clock, shared transition ticks, zero unentered phases, checked arithmetic,
  exact phase-sum validation, frozen roles, and success-only zero-duration
  cleanup. Strict status/result v1 readers reject duplicate, unknown,
  oversized, and noncanonical documents; status replacement is atomic and the
  result is create-new. The five outcomes, successful Dataset binding, result
  write failure, cancellation source, cooperative deadline, no-new-content-
  stream guards, no-finalize/no-publish guards, owned cleanup, and post-publish
  preservation paths are present and internally consistent apart from the
  counter finding above.
- Stage C trust gate accepted: composition reads and validates the successful
  terminal receipt before Dataset records, and checks successful outcome,
  published state, scope digest, Dataset schema/identity, and Manifest digest.
- Production isolation accepted: the Sidecar dispatcher exposes only the three
  frozen representative commands. The focused selector remains outside that
  dispatcher, and production Project Service composition has no validation
  Harness project reference when the validation property is absent.
- Accepted Coder evidence: source-bound serialized Release `win-x64`
  `--no-restore` build exit `0` with `0` warnings/errors; focused observability
  and adjacent Dataset/receipt fixtures `19/19`; isolated non-activated Sidecar
  publish exit `0`; distribution isolation exit `0` with exactly three
  representative commands and no Harness dependency; schema parse `2/2`, link
  targets `4/4`, scoped diff/disclosure checks clean. These expensive checks
  were not rerun because the stable evidence and static source binding were
  sufficient to decide the finding.
- Verifier checks: both new JSON schemas parsed, all four direct contract link
  targets existed, scoped `git diff --check` exited `0`, targeted generic
  disclosure findings were `0`, HEAD remained
  `620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`, and staging remained empty before
  this append.
- Original errors retained: the Coder's intermediate `CS0411` (two), `CS1061`,
  `MSB3030` (two), initial `8/18` focused result, and malformed escaped path
  separator compile failure remain recorded above; the final accepted evidence
  supersedes them without deleting them. Verifier-local command construction
  also produced one pre-execution `SyntaxError: Invalid or unexpected token`
  and one bounded `rg` probe with Windows `os error 123` plus a missing-path
  diagnostic; explicit read-only paths corrected both, with no product or
  repository effect.
- `NOT RUN`: build/focused selector rerun, restore, full representative or
  contract regression, real Stage B, representative resource or `.meta`
  access, Stage C execution, Unity/MCP, Runtime deployment/activation, Service,
  Worker, Parser/Provider, index, Full Rebuild, performance measurement, commit,
  and push.
- Completed: frozen-scope review and one append-only sanitized Verifier result.
- Next actor: `Planner`.
- Next action: decide whether to fix the `P1` receipt-counter finding now,
  defer it, or explicitly accept the risk. Do not authorize real Stage B from
  this `FAIL` result.

### Coder Result - finding-only fix - 2026-09-07

- Status: `PARTIAL`: the single receipt-counter finding is implemented in the
  current dirty snapshot, but the permitted focused executable validation is
  blocked by pre-existing locked-toolchain assets. No commit, staging, push,
  restore, Unity, MCP, deployment, representative capture, or broad regression
  operation occurred.
- Source identity: branch `codex/resdb-development`,
  `HEAD=620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeDatasetManifest.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeDatasetManifestContractTests.cs`
  - `docs/contracts/representative-capture-observability-v1.md`
  - `docs/contracts/representative-dataset-manifest-v1.md`
  - this task card, for this append-only Result.
- Implementation and semantic boundary:
  - `ProductionManifestScanner` now accepts an internal read observation and
    reports source prefix bytes from the actual bounded stream reads, including
    prefixes whose final class is `opaque`.
  - `.meta` inventory reports the stream position after parser consumption and
    reports zero for the pre-open oversized-input rejection. Pre- and
    post-inventory use the same callback, with no file-length inference.
  - The terminal capture receipt counters include actual inventory plus stable
    capture/revalidation reads. Legacy Dataset telemetry remains unchanged:
    source bytes are stable-capture reads only, while meta bytes include
    inventory fingerprint lengths as well as stable capture and pair
    revalidation. Dataset bytes and digest semantics therefore do not change.
  - Added deterministic terminal receipt fixtures for an opaque structured
    extension with a read prefix and an oversized `.meta`; the latter also
    checks the scanner's inventory observation is zero before the capture's
    legitimate stable hash/revalidation reads.
- Focused validation:
  - `dotnet build Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj --configuration Release --runtime win-x64 --self-contained false --no-restore -p:ResDBProductionRuntime=true -p:ResDBProductionHostExecutable=true -p:ResDBValidationHarness=true` -> exit `1` before compilation. Original errors: missing locked Harness `project.assets.json` (`NETSDK1004`) and Provider lock/runtime identifier mismatch (`NU1004`). No restore was attempted.
  - The same affected-module `--no-restore` build without the validation Harness property also exited `1` on the existing Provider lock/runtime identifier mismatch (`NU1004`); focused representative observability/Dataset fixtures were therefore `NOT RUN`.
  - Scoped `git diff --check` -> exit `0`.
  - Targeted changed-file disclosure scan -> no consumer/project-specific disclosure; generic Unity logical `Assets/...` test paths remain expected fixture vocabulary.
- Original errors: the two locked-asset build diagnostics above are retained;
  no product runtime exception or focused fixture failure was observed because
  the executable could not be rebuilt under the no-restore constraint.
- `NOT RUN`: focused representative observability/Dataset selector, restore,
  full regression, real Stage B, representative resource or `.meta` access,
  Stage C, Unity/MCP, deployment, Service/Worker/Parser/Provider workload,
  index, Full Rebuild, and production distribution checks.
- Protected state: `.codex`, Fixture package/settings/bootstrap changes,
  `FixtureProject/Library/ResDB/**`, unrelated dirty source, existing reports,
  and task state were not reverted, cleaned, staged, or deleted.
- Remaining risk: the source-level fix and deterministic assertions require a
  source-bound focused rebuild to establish compile and runtime evidence. The
  no-restore environment currently lacks a compatible Provider/Harness asset
  graph; satisfying that prerequisite would require a separately authorized
  locked restore, which was not attempted in this finding-only slice.
- Completed: finding-only source fix, focused fixture additions, and contract
  wording clarification.
- Next actor: `resdb.verifier.deep`.
- Next action: perform read-only review of the finding diff and, only when an
  already-available compatible source-bound build exists, run the focused
  representative observability/Dataset selector. Confirm opaque-prefix receipt
  bytes, zero inventory bytes for the unopened oversized `.meta`, and legacy
  telemetry boundaries. Do not authorize real Stage B.

### Verifier Re-review - finding-only - 2026-09-07

- Verdict: `PARTIAL`; the original `P1` is `STATICALLY RESOLVED`, with no new
  finding in the authorized adjacent scope. Compile and focused runtime closure
  remain unavailable, so this is not a `PASS` and does not authorize Stage B.
- Original finding: closed in source. `ProductionManifestScanner` reports the
  actual source prefix byte count from the stream-read loop even when prefix
  classification later yields `opaque`. It reports the actual `.meta` stream
  position and reports zero on the oversized pre-open rejection. Both pre- and
  post-inventory passes feed the same observation into terminal receipt
  counters; no final resource class or fingerprint length is used for that
  receipt accounting.
- Dataset compatibility boundary: accepted. The new receipt accounting is
  separate from legacy Dataset Manifest telemetry. Legacy source telemetry
  remains stable-read-only, while legacy meta telemetry retains two inventory
  fingerprint-length contributions plus stable hash/revalidation reads. No
  Dataset descriptor or digest semantic was changed by this finding-only fix.
- Adjacent regression source: accepted. The opaque structured-extension fixture
  requires terminal source bytes to equal one stable read plus both actual
  inventory prefixes while preserving legacy source telemetry. The oversized
  `.meta` fixture proves direct inventory observation is zero, terminal receipt
  meta bytes contain only the two legitimate stable reads, and legacy telemetry
  retains four historical length/read contributions. The focused fixture count
  is expected to increase from the pre-fix `19` to `21`.
- Static verification: scoped `git diff --check` exited `0`; contract wording
  explicitly documents the separated accounting; HEAD remained
  `620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`; staging was empty before this
  append.
- Runtime evidence: `BLOCKED`. The source-bound affected build did not compile:
  original diagnostics were missing locked Harness `project.assets.json`
  (`NETSDK1004`) and the existing Provider lock/runtime-identifier mismatch
  (`NU1004`). The non-Harness no-restore attempt remained blocked by `NU1004`.
  No restore was authorized or attempted. The earlier `19/19` result predates
  this fix and was not treated as validation of the changed source; the updated
  focused selector is `NOT RUN`.
- `NOT RUN`: restore, affected build retry, focused selector, broader contract
  or representative regression, real Stage B, representative resource or
  `.meta` access, Stage C, Unity/MCP, deployment, Service/Worker/Parser/Provider
  workload, index, Full Rebuild, performance measurement, commit, and push.
- Completed: original-finding and immediately adjacent source/contract review.
- Next actor: `Planner` and `User`.
- Next action: provide an already compatible locked source-bound asset graph or
  separately decide whether to authorize the required restore, then run the
  affected Release build and the focused selector with expected `21/21`. Until
  that evidence exists, retain `PARTIAL` and do not authorize real Stage B.

### Verifier Runtime Closure - 2026-09-07

- Verdict: `PASS` for the authorized finding-only runtime closure. The original
  receipt-counter `P1` is closed by a source-bound compile and the updated
  focused `21/21`; this result does not authorize a real Stage B capture.
- Locked restore: the single authorized `Restore.ps1` invocation used its
  default `--locked-mode`, exited `0`, reported the graph already current, and
  passed the project-local package-folder isolation check. No lock, version,
  source, or configuration change was made.
- Affected build: the source-bound Project Service `Release` `win-x64`
  validation build used `--no-restore` and the task-owned artifacts root. The
  final serialized invocation exited `0` with warnings `0` and errors `0` in
  `13.56 seconds`.
- Intermediate build error retained: the initial non-serialized invocation
  exited `1` with `CSC : error CS2012: unable to open <task-owned StableReader
  obj assembly> for writing; the file was being used by another process`.
  Bounded read-only attribution found an MSBuild node/compiler-server collision;
  no process was stopped. After the lock released naturally, the same build was
  serialized with one MSBuild node and shared compilation disabled.
- Focused runtime: exactly one
  `focused-representative-observability` selector invocation exited `0` in
  `2.87 seconds` with `21/21`. Its output also contained
  `Representative dataset capture failed: cancelled.`, emitted by the expected
  cancellation fixture; the terminal aggregate remained successful.
- Receipt fixtures confirmed: the `21/21` registry included and passed
  `representative_capture_receipt_counts_opaque_prefix_reads`, proving both
  actual opaque-prefix inventory reads are included, and
  `representative_capture_receipt_counts_unopened_oversized_meta_as_zero`,
  proving the pre-open oversized `.meta` inventory observation is zero. Their
  adjacent assertions also preserved the documented legacy Dataset telemetry
  semantics.
- Protected state: `HEAD=620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`;
  staging remained empty. Existing Fixture, MCP, package/settings/bootstrap,
  generated evidence, unrelated source/contracts/tasks, and root entries were
  not reverted, cleaned, staged, or deleted. Authorized restore/build/test
  writes remained below the existing task-owned project-local validation,
  artifacts, package-cache, `obj`, and report boundaries; this sanitized append
  is the only task-document change from the verifier.
- `NOT RUN`: production distribution isolation because the finding-only change
  did not alter command dispatch or production assembly composition; broader
  representative/contracts or full regression; real Stage B/C; representative
  resource or `.meta` access; Unity/MCP; Runtime deployment or activation;
  Service, Worker, Parser/Provider workload; index or Full Rebuild; performance
  measurement; commit; and push.
- Completed: the one locked restore, affected source-bound Release build,
  exactly one focused `21/21` run, both receipt-counter regression fixtures,
  and protected-state verification.
- Next actor: `Planner`.
- Next action: accept the closed `P1` runtime evidence and determine TASK-018
  disposition. Do not infer or grant real Stage B authorization from this
  focused result.

### Planner Closure - 2026-09-07

- Decision: `PASS`; TASK-018 is complete. The receipt-counter P1 is closed by
  source-bound build evidence and focused `21/21` runtime coverage.
- Accepted scope: Stage B observability primitives, strict status/result receipts,
  phase timing, coalesced progress, cooperative deadline, cleanup semantics,
  and the two adjacent byte-accounting regressions.
- Explicit boundary: this task does not authorize or imply a real Stage B/C
  capture, representative resource access, Unity/MCP operation, Runtime
  deployment, or Full Rebuild.
- Remaining follow-up: before TASK-016 Stage B, separately align any Estimate/
  Admission and Diagnostics user-tool implementation and obtain a new explicit
  one-time capture authorization with its hard limit.
- Next actor: `User` and `Planner`.
- Next action: align the next bounded user-tool or Stage B authorization task;
  do not reuse this task's test authorization for a real capture.
