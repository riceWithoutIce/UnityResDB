# TASK-063: Fixture Full Reacceptance

## Status

DONE

- Parent task: `TASK-061-fixture-rebuild-gate`
- Related source closure: `TASK-062-coverage-timing-closure`
- Active actor: `User/Planner`
- Active writer: `none`

## Execution Profiles

- Execution mode: `session`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: one operational closure spans a supported Runtime publish,
  a user-controlled Unity restart, one manual Full Rebuild, bounded follow-up
  maintenance and read-only query/SQLite evidence. Sustained manual waits and
  durable history justify the existing deep sessions.
- Creation does not authorize Runtime publish, Unity process control, MCP
  reconnect, Full Rebuild, query execution or repository publication.

## Objective

Reaccept the corrected TASK-062 source through the real FixtureProject user
path. Prove that the newly published Runtime is live, the Project Control
`Full Rebuild` publishes the scoped v2 generation, and subsequent automatic
maintenance preserves that coverage policy while timing, query and storage
evidence remain internally consistent.

This is a bounded small-project correctness and integration gate. It is not
the representative-project performance acceptance and does not claim the
`<=600s` product target for a large project.

## Frozen Context

- TASK-061's previous manual run published a valid scoped generation, but it
  was performed before TASK-062's timing/maintenance closure and was followed
  by an old-policy automatic successor. Its evidence is not reused as current
  Runtime acceptance.
- TASK-062 source/generated verification is `PASS` at the corrected snapshot;
  its focused evidence does not prove live Runtime deployment or Unity
  behavior.
- The v2 policy is `full_rebuild_coverage_v1`; deferred large YAML remains
  explicit and must not be relabeled as fully expanded graph coverage.

## Scope And Stages

### Stage A: corrected Runtime publication

- Bind the exact current checkout and FixtureProject.
- Run the supported project-local side-by-side `Publish.ps1 -ProjectRoot`
  flow once using current source, only after separate User authorization.
- Verify active pointer, immutable manifest and launcher identity. Retain old
  releases; do not clean them up or overwrite them.

### Stage B: live transition and admission

- User normally closes FixtureProject when requested; no bulk process kill.
- After the old Service exits, User reopens the exact FixtureProject and waits
  for normal Editor readiness.
- Verify live Unity parent, Project Service, bridge executable paths and owner
  identity all resolve to the new Runtime. Verify idle single-Worker
  admission, no pending request/claim and no conflicting staging.

### Stage C: one manual Full Rebuild

- After a separate User authorization, User clicks Project Control
  `Full Rebuild` exactly once. Do not invoke a command/API substitute, legacy
  Snapshot Build, Incremental command or second click.
- Observe the bounded operation without polling. A user-confirmed completion
  or one bounded evidence read is sufficient; an uncertain/over-budget run
  stops and awaits direction rather than killing Unity or the Service.

### Stage D: bounded post-run and successor review

- Bind the one command, request/claim, lifecycle, Worker launch/timing,
  Source Epoch receipt, result, generation manifest, active pointer and ack.
- Verify any directly chained automatic successor, if present, retains the
  same v2/full-rebuild coverage policy and does not activate old v5 coverage.
  Do not search an unbounded history or infer lineage from timestamps alone.
- Open the published SQLite database read-only with the compatible Runtime
  SQLite and run `PRAGMA integrity_check` (and `quick_check` when supported).
- Exercise bounded Search/Get/Dependencies/References responses through the
  live query path. Confirm v2 policy/completeness semantics and the explicit
  deferred-large-YAML reason where applicable.
- Confirm Console Error baseline/post-run and request/claim/staging cleanup;
  record unavailable tooling as evidence limitation rather than silently
  substituting a source-only result.

## Acceptance Criteria

- [ ] One supported side-by-side Runtime publish contains the TASK-062 source;
      manifest, active pointer, launcher and live processes agree.
- [ ] Project Service is bound to the exact project/instance, idle before the
      run, and admits no duplicate Worker or foreign request/claim.
- [ ] The sole manual action is canonical `full_rebuild_v1` with Unity Window
      authority, one Worker launch, terminal `published`, and no error ack.
- [ ] Handoff/result/receipt/lifecycle/generation/ack identities and SHA-256
      bindings agree; Worker phase timing is valid and successful `worker_wait`
      is marked complete.
- [ ] Published generation is v2/full-rebuild coverage, valid_complete for its
      enabled policy, atomically active, and SQLite integrity is `ok`.
- [ ] Any observed direct automatic successor retains v2/full-rebuild policy;
      no old-policy downgrade is accepted as a harmless successor.
- [ ] Query responses use the correct v2 reader semantics, including explicit
      deferred-large-YAML incompleteness and complete identity-only results.
- [ ] Console Error delta is zero when the approved Editor/MCP surface exposes
      the check; otherwise the result records the missing evidence and cannot
      claim a complete operational PASS.
- [ ] Owned request/claim/Worker/publication staging converges to zero and no
      prior active generation is lost on any failure.

## Constraints And Non-goals

- Preserve unrelated dirty source, FixtureProject Library evidence and old
  Runtime releases. No reset, destructive cleanup, stage, commit or push.
- Do not modify source, contracts, package settings or Runtime files during
  this acceptance task. A product finding returns to User/Planner as a new
  repair decision.
- Do not query AIServer Memory/Wiki.
- No representative/private resource reads, Dataset capture, Forensic Capture,
  large-project run, performance matrix or full regression.
- No automatic retry, second Full Rebuild, legacy route, bulk process control
  or alternate MCP endpoint. User controls Unity close/reopen and the manual
  click.
- Unity/MCP version is advisory; only actual project binding and required live
  capability are gates.

## Gate Classification

- Functional hard gates: wrong Runtime/route, policy downgrade, identity or
  digest mismatch, unsafe publication, invalid timing, SQLite corruption,
  query semantic mismatch, duplicate Worker, lost prior active or uncleared
  owned state.
- External prerequisites: User-provided open FixtureProject and connected
  project MCP/Editor surface for the manual operation.
- Evidence warnings: no representative scale/performance claim; version
  metadata and omitted full regression are not product gates.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification And Budget

- Stage A command: `Publish.ps1 -ProjectRoot <FixtureProject>` exactly once
  under the supported PowerShell/.NET toolchain, after User authorization.
- Stage C entry: Unity Project Control `Full Rebuild`, one manual click.
- Stage D: one bounded read-only evidence pass through the live project/MCP
  surface and project-local Runtime evidence. No repeated polling.
- Operational hard bound: 600 seconds for the manual run; if exceeded or
  uncertain, stop and preserve evidence. Do not terminate external processes.
- Verifier reviews one stable operational result only. It does not rerun the
  rebuild, modify files, or dispatch Coder. Any repair requires a new User
  decision and immutable attempt history.

## Result

Record exact Runtime/source identity, user action, command/job/generation
bindings, elapsed and phase timing, query/SQLite results, Console delta,
cleanup, original errors, and NOT RUN scope. Keep all local paths and machine
identifiers out of durable summaries unless the contract requires a redacted
binding.

## Next

- Actor: `Planner`
- Action: carry the accepted Fixture result into roadmap planning; scope
  representative-project performance and deferred-large-YAML behavior
  separately. No further TASK-063 operational run is authorized.
- Gate: bounded Fixture functional `PASS` with User-accepted evidence `WARNING`.
- Dispatch status: `closed`.

## Stage A Coder Result - 2026-09-27

- Status: `COMPLETE` for the separately authorized Stage A Runtime
  publication only. Stage B and later stages remain unstarted and require
  separate direction.
- Source binding: branch `codex/resdb-development`, HEAD
  `265490f58bf5db929230fdbf4efe5bd7f2083bb0`, staging count `0` before and
  after publication. The publish entry script SHA-256 was
  `6089a127ae66447c8dd1af4dfbda5bd24775f9cbeb865ad6a9063e1825035d4e`.
  Existing protected local package/settings/bootstrap state remained
  unstaged and was not restored or cleaned.
- Exact publication command: supported PowerShell Core `7.6.5` with .NET SDK
  `10.0.300`, invoking `Publish.ps1 -ProjectRoot <FixtureProject>` once.
  Exit code: `0`. No second publication or retry was performed.
- Runtime identity: server version `0.3.0-preview.1`, RID `win-x64`, immutable
  release id `20260927T104110072Z-9646a4130319`. Active pointer SHA-256:
  `a4d56c7c444abf3a5a0dafd61203ba5dc308a9b279059926f44eee4b4a794cfd`.
  Runtime manifest v1 SHA-256:
  `7fd0e325b438c69f7438e4997e2d2641c6e1d7757125ee96101b309e44bee939`.
  Pointer and actual manifest digests matched exactly.
- Manifest validation: `245` entries; all resolved beneath the immutable
  release and passed existence/hash checks (`invalid_manifest_entries=0`).
  Selected runtime identities: Sidecar executable
  `7621368cc76a570100b2cc9e21859f5ef6bd31d1b00c2a95cfb703b54e56d80d`,
  Sidecar assembly
  `0cd27ec377e041436fe01890f9bc9b9bf6b9a869f3985347e070d4c9a0dcdb49`,
  Project Service assembly
  `6b56a11dc7cca0f60bb933469dff02d51538f599b03ccc67fd92f0cfd310cb64`.
- Launcher validation: the project-local launcher was invoked once with
  `-ValidateOnly`; exit code `0`, resolving the Sidecar executable inside the
  new immutable release. It did not start the Service or Unity.
- Preservation/cleanup: the previously active release
  `20260926T152438911Z-32dd85d080f7` remains present. No old or failed release
  was removed, overwritten, enumerated for cleanup, or otherwise modified.
  Publication created/activated only the new side-by-side release. No cleanup
  action was requested or performed.
- Original error: `none`.
- NOT RUN: Unity start/close/reopen, Unity MCP reconnect, live process or owner
  admission, Service/Worker operation, manual Full Rebuild, Index, query or
  SQLite acceptance, Console review, Stage B/C/D evidence, process
  termination, second publication, release cleanup, full regression,
  representative resources, Git stage/commit/push, and AIServer Memory/Wiki.
- Next handoff: `Planner/User`; action: review this stable Stage A publication
  and decide whether to authorize the user-controlled Stage B live transition
  and admission checks. Gate: `stage_a_runtime_identity_pass`; dispatch
  status: `awaiting_stage_b_decision`.

## Stage B Read-Only Observation - 2026-09-27

- User reported FixtureProject reopened and supplied a Project Control Setup
  screenshot. The screenshot shows the expected project, initialized state,
  Assets scope, AIWork exclude and package version; the package version alone
  is not proof of the loaded Sidecar release.
- One bounded process check found the Fixture Unity Editor and its child
  Project Service executing from the new immutable release
  `20260927T104110072Z-9646a4130319`. Active Runtime pointer still names that
  release and manifest digest
  `7fd0e325b438c69f7438e4997e2d2641c6e1d7757125ee96101b309e44bee939`.
  The Service owner descriptor binds the live Service PID and matching project/
  instance IDs with `leaseState=active`.
- Service status was `idle`, Worker phase `complete`, paused=false,
  dirty=false, last_error empty. No Fixture Worker, external request/claim, or
  immediate fast/ordinary/publication staging entry was observed.
- Three existing Fixture-bound `mcp-bridge` processes still execute from the
  prior release `20260926T152438911Z-32dd85d080f7`. Thus Stage B live
  bridge identity is not accepted. No MCP reconnect, process control or
  alternative endpoint was attempted.
- Evidence status: `PARTIAL`; this is not a Full Rebuild failure and does not
  authorize Stage C. Unity Console was not checked in this observation.
- NOT RUN: MCP status/query, bridge restart, manual Full Rebuild, Index,
  SQLite/query acceptance, Console delta, Runtime cleanup, second publication,
  stage/commit/push and AIServer Memory/Wiki.
- Next actor: `User/Planner`. Next action: approve a controlled reconnect of
  the existing Fixture-bound `unity_resdb` MCP entry, then verify a newly
  launched bridge uses the active release. Do not click Full Rebuild yet.

## Stage B Reconnect And Admission - 2026-09-27

- Result: `PASS` for Stage B only. A single read-only `resdb_status` call after
  reconnect returned `available=true`, `freshness=fresh`, and no unavailable
  reason. Query Manager was available; this does not prove the pending manual
  rebuild or v2 publication.
- The active Runtime pointer, live Unity-child Project Service, and the sole
  observed Fixture-bound `mcp-bridge` executable all resolve to release
  `20260927T104110072Z-9646a4130319`. Unity was open on the exact
  FixtureProject. No old-release Fixture bridge was observed in the bounded
  process snapshot.
- The live Service owner descriptor was `active` and bound the observed Service
  process and the same project/instance identities reported by Service status
  and `resdb_status`. Service status was `idle`, Worker phase `complete`,
  paused=false, dirty=false, and last_error empty. No active Worker process was
  observed.
- External request and claim directories were empty. Ordinary and fast Worker
  staging, plus index publication staging, were empty. Existing historical
  control/result records and lock files were preserved and are not counted as
  pending work.
- No Unity/MCP configuration, Runtime, source, or protected evidence was
  changed. No process was stopped, no Full Rebuild or other index command was
  invoked, and no query semantic or SQLite acceptance was claimed. Console
  baseline/post-run remains for Stage D.
- Next actor: `User`. Next action: separately authorize Stage C, then click
  Project Control `Full Rebuild` exactly once when directed. Until then, do
  not start the manual run.

## Stage C/D Bounded Operational Result - 2026-09-28

- User reported one manual Project Control `Full Rebuild` click. No command/API
  substitute or second click was performed by Planner. The resulting ack has
  command `full_rebuild_v1`, command id
  `db54b44d-7906-48d6-8c5a-9a7a850ea99d`, disposition `published`, and
  empty error code/message. The matching job is
  `job-db54b44d790648d68c5a9a7a850ea99d`; its lifecycle records
  `ManualFull`/external/`unity_window`, one successful Worker launch,
  maximum concurrency one, terminal `published`, and claim retirement eligible.
- The manual generation is `d490809f-b36d-4d84-9a69-beebf4cdd942`.
  Handoff, result, Source Epoch receipt, lifecycle, Worker timing, Service
  timing, ack, and generation manifest identify that same manual job/launch/
  generation as applicable. Eleven direct SHA-256 checks across these files
  and the actual database all matched. Result schema is
  `full_rebuild_result_v2`; the receipt converged in one round with no watcher
  event or dirty path; result is published/valid_complete with 11/11 records,
  11 identities and 21 facts. Manifest coverage is
  `full_rebuild_coverage_v1`, not legacy v5.
- Worker phase total is 10,798,253 ticks at 10 MHz (1,079.8253 ms); Service
  phase total is 14,829,214 ticks (1,482.9214 ms). Each phase sum equals its
  total exactly; Service `worker_wait` entered and completed. Worker result's
  overlapping elapsed metric is 1,066 ms and must not be added to Service
  duration. This Fixture timing does not establish representative-project
  performance or the large-project 600-second target.
- The directly chained automatic successor and two subsequent direct internal
  `Incremental` successors published generations
  `5957ec9b-95a2-4dec-8d9d-f7de2dc2f88a`,
  `71de2aba-a79f-40ae-9ada-7a5c3dcdf606`, and
  `6f1d7579-f118-40f6-934c-c1d1757ef6f1`. For each bounded link,
  active-before equals the prior generation, terminal is published, lifecycle
  result digest matches the actual result, and coverage remains
  `full_rebuild_coverage_v1`. These are not additional user clicks. The
  observed final active pointer, manifest, and actual database digest/size
  agree at the third successor; the logical-content digest remains the same.
- Using the new Runtime's SQLite 3.53.3 library in read-only mode, both the
  manual and final active databases returned exactly `ok` for
  `PRAGMA integrity_check` and `quick_check`; both have user_version 6.
  Search/Get/Dependencies/References each returned fresh v2 results through
  the live Query Manager. Structured prefab relations and code-target
  identity-only semantics were observed. The Fixture has no deferred large
  YAML sample, so that response reason remains unexercised here.
- Post-run Unity Console Error query returned zero entries. A pre-click
  Console baseline was not captured in Stage B, so an independently measured
  before/after Error delta is unavailable. Current Service is idle with no
  last error; external request/claim and ordinary/fast/publication staging
  counts are zero. No additional build, index command, Runtime publication,
  Unity process control, source/config edit, cleanup, commit, or push occurred.
- Functional hard gates observed in this bounded Fixture pass: `PASS`.
  Evidence status: `WARNING` because the pre-click Console baseline and
  deferred-large-YAML query case were not observed. This is not a complete
  operational PASS under the frozen Console-delta criterion; User/Planner must
  accept the evidence limitation or choose a separately scoped follow-up.
  No rerun is authorized by this result.

## Frozen Verifier Review - 2026-09-28

- Reviewer: `resdb.verifier.deep`; read-only review of the stable TASK-063
  Stage B/C/D evidence. Functional verdict: `PASS` for the observed bounded
  Fixture hard gates. Evidence status: `WARNING`. No P0/P1 functional finding.
  This is neither an unconditional complete operational PASS nor a
  representative-project performance result.
- The Verifier independently recomputed all eleven stated manual-job SHA-256
  bindings and confirmed job/launch/generation identity, one Worker,
  `full_rebuild_result_v2`, `valid_complete`, and
  `full_rebuild_coverage_v1`. It also confirmed the three directly chained
  internal Incremental successors remain single-Worker, published and v2,
  with matching handoff/receipt/result/lifecycle/timing hashes and a coherent
  final active pointer/database. Worker and Service phase sums match totals;
  the overlapping elapsed metric was not double-counted.
- Runtime identity, the read-only Runtime SQLite 3.53.3 integrity evidence,
  fresh v2 Search/Get/Dependencies/References results, zero terminal
  request/claim/staging entries, idle Service and post-run Console Error=0
  were corroborated. Verifier did not rerun the SQLite checks, MCP queries,
  Console query, build, tests, Runtime publication or Full Rebuild.
- Non-blocking evidence limitations: no pre-click Console Error baseline means
  the before/after delta is not independently measured; four successful MCP
  query responses lack standalone hash-bound response receipts; Fixture has
  no deferred-large-YAML sample, so that incompleteness response remains
  unexercised. None is evidence of a current Console error, query failure or
  coverage-policy downgrade. These limitations do not establish large-project
  performance or full regression acceptance.
- Branch/HEAD reviewed: `codex/resdb-development` at
  `265490f58bf5db929230fdbf4efe5bd7f2083bb0`; staging empty. Protected
  dirty/untracked state was preserved. No files or evidence were changed by
  Verifier, and no stage/commit/push occurred.
- Next actor: `User/Planner`. Decide whether to accept this bounded Fixture
  functional PASS with explicit evidence WARNING, or authorize a separately
  scoped follow-up. Do not infer permission for another Full Rebuild.

## User Disposition - 2026-09-28

- User explicitly accepted the bounded Fixture functional `PASS` with the
  Verifier's evidence `WARNING`. TASK-063 is closed as `DONE`; the missing
  pre-click Console baseline, absent standalone query response receipts, and
  unexercised deferred-large-YAML response remain disclosed limitations.
- This decision does not accept representative-project performance, large-YAML
  behavior, full regression or release readiness. It authorizes no second
  Full Rebuild, Runtime operation, cleanup, commit or push.
