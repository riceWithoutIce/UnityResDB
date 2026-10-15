# TASK-075: Representative Full Rebuild v2 acceptance

## Status

DOING

- Parent task: `TASK-058-full-rebuild-v1-closure`
- Prerequisites: TASK-065/066 source acceptance; TASK-067 declared Fixture
  operational DONE; TASK-074 independent source/generated PASS.
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `attempt4_terminal_evidence_ready_readonly_review_pending`
- Current authorization: User authorized one Stage C Attempt 3 Full Rebuild,
  Stage D evidence/review and the separate TASK079 release/install prerequisite
  recorded below. Prerequisite installation and Attempt 3 are complete; the single-run allowance is consumed.
  User owns Start/Cancel; Planner owns bounded admission/evidence/review handoff.
  Product target <=600s; explicit stop budget 750s. No automatic retry, source
  repair, Initialize, queue reset, commit or push is included.
- Latest outcome: Attempt 4 functional INCOMPLETE/CANCELLED, <=600s target not met; automatic stop-budget expiry and terminal cleanup observed. TASK-080 cost diagnostics persisted; independent terminal evidence review pending. Attempt 4 single-run allowance consumed.

## TASK-080 Release / Stage C Attempt 4 Authorization - 2026-10-11

User authorized the coherent local release, ZT installation, prestart identity
check, one real Full Rebuild and subsequent bounded evidence/read-only Verifier
chain. Release ID: `task080-attempt1-r1-20261011`, under workspace-local `dist/`.
Use the accepted TASK-080 source without fixes; stop on first publication,
installation or verification failure without retry. Preserve old releases,
resource data, identities, settings, queues and prior attempt evidence. Switch
only the ResDB UPM reference and supported installed Runtime/launcher; leave
normal UPM lock resolution to the user's reopen. Do not write User/Machine
environment variables or PATH.

Scope remains Assets with `**/AIWork/**` excluded and large YAML deferred.
Product target remains <=600s; stop budget remains 750s. User owns Start/Cancel
and normal Unity close/reopen. No automatic Start, Initialize, Retry, queue
reset, process termination, source repair, second Full Rebuild or Git
stage/commit/push is authorized. The Attempt 4 single-run allowance is unused
until its unique actual Start. Observe finite checkpoints rather than polling.

Next actor: Planner for release/install prerequisites, then User for normal
reopen and readiness confirmation before the unique Start.

## TASK-080 Release / Stage C Attempt 4 Prerequisite Result - 2026-10-11

Publication completed once with exit `0`:
- release: `dist/0.3.0-preview.1-task080-attempt1-r1-20261011`
- release SHA-256: `c1583533ac05bc12e1ffa2d2358774bde330da10f6c154ee63e5727f4abbd015`
- Runtime manifest SHA-256: `c80230864ea6011647f2f2f84521b523d3e912e8571da1a33c4357dec1d04cfb`
- package inventory: `141` files; persistent environment unchanged; source/lock
  unchanged during publication

The packaged installer completed once with exit `0` and activated the new
Runtime, retaining the previous TASK-079 release. The active pointer and
manifest digest now select `task080-attempt1-r1-20261011/win-x64`. No ZT Unity,
Service or Worker process was running and no Full Rebuild was started.

The subsequent Verify stage stopped at its first failure: the target UPM
manifest still references the prior TASK-079 package. The installer explicitly
reported `installed_upm_switch_pending`; it does not edit the consumer manifest.
The verification helper incorrectly expected the switch to already exist and
returned `Unexpected UPM difference`. Persistent environment remained unchanged.

Disposition: `PARTIAL`; release and Runtime installation are valid, but live
Package/Runtime identity is not yet closed. No automatic retry, manifest edit,
Unity reopen, Initialize, Full Rebuild, or other operational action followed
the failure. Prior releases, project data and evidence remain preserved.

Completed: TASK-080 release publication and Runtime activation; UPM adoption
verification stopped at first failure.
Next actor: User/Planner.
Next action: authorize or reject one explicit consumer UPM-reference switch and
its bounded identity verification before any ZT reopen or Full Rebuild.

## TASK-080 UPM Adoption / Prestart Identity Result - 2026-10-11

User authorized the pending consumer switch. Only
`F:/work/ZT/Client/Packages/manifest.json` was changed: the
`com.rice.unity-resdb` dependency now points to
`dist/0.3.0-preview.1-task080-attempt1-r1-20261011/package/com.rice.unity-resdb`.
No other manifest dependency was changed. The active Runtime pointer selects
`releases/task080-attempt1-r1-20261011/win-x64`, and its installed
`runtime-manifest.json` SHA-256 matches the published release digest
`c80230864ea6011647f2f2f84521b523d3e912e8571da1a33c4357dec1d04cfb`.
The previous TASK-079 Runtime remains present. No target Unity, Service or
Worker process is running; Full Rebuild was not run.

`Packages/packages-lock.json` still records TASK-079 because Unity has not been
reopened to resolve the manifest. This is an expected pending adoption step, so
Package/Runtime identity is not yet fully live-proven. Do not manually edit the
lock or start a command. Next actor is User: reopen the exact ZT project
normally, wait for compilation/UPM resolution, and report readiness before the
single Attempt 4 Start/Cancel gate.

## TASK-080 Adoption / Stage C Attempt 4 Prestart Check - 2026-10-11

User reopened the exact target. Unity MCP read-only state identifies project
root `F:/work/ZT/Client`, Unity `2022.3.47f1`, and `ready_for_tools=true`;
compilation, domain reload, asset update and refresh are idle. The package
manifest and packages-lock now both resolve TASK-080, and the active Runtime
pointer/installed manifest remain bound to the TASK-080 release. No target
Service/Worker process, request, claim or staging entry is present.

The bounded Unity Console read returned two existing non-ResDB errors:
`CharacterOverlayRenderer: Update() can not take parameters` and
`Assertion failed on expression: 'type != NULL'`. They are retained as the
target's console baseline and are not attributed to ResDB by this check. No
additional ResDB error was observed in the bounded read.

Prestart identity/readiness is therefore accepted for the authorized single
run. Next actor is User: enter stop budget `750` seconds in Project Control and
click `First Full Index / Full Rebuild` exactly once, then report the click.
User owns Start/Cancel. Do not click Initialize, Retry or a second rebuild.

## Stage D Operational Diagnostic - 2026-10-10

User authorized one read-only operational diagnostic after TASK-079 source /
generated PASS. This stage reused the already frozen Stage C Attempt 2 evidence;
it did not start Unity, enqueue a command, run a Worker, publish a generation,
read resource bodies, or perform another Full Rebuild. No new operational run
allowance was consumed.

Evidence root: `.codex-artifacts/task075-stagec-attempt2-20261010/`.
Primary bindings are `frozen-result.json`, `planner-analysis.md` and the bound
Worker phase timing/result files. The frozen command was cancelled, published
false, with no active generation before or after; request/claim and staging were
empty after terminal cleanup.

### Cost ordering

1. `candidate_build`: `671418.6370 ms` (`94.004%` of Worker phase time),
   interrupted before completion. This is the dominant measured cost, but the
   frozen v3 result has no finer route/read/parser/aggregator breakdown.
2. `manifest_baseline`: `42762.0093 ms` (`5.987%`). Compared with the earlier
   `64955.1246 ms`, this is about `34.17%` lower.
3. `bootstrap_recovery`: `62.8482 ms`.
4. Instrumented `terminal_write_cleanup`: `0.2816 ms`; this is only the named
   boundary and must not be treated as all candidate cleanup.

Service timing is nested: admission `54.3686 ms`, manifest `70.6893 ms`, launch
`25.4258 ms`, Worker wait `714503.8913 ms`, convergence `23.1001 ms`. Worker
and Service intervals must not be added together.

### Throughput and memory interpretation

The observed `19573/133634` are completed manifest records, or `14.6467%` of the
record count. Dividing by the interrupted candidate interval gives about
`29.15 completed records/second`; this is not files/second, bytes/second, or a
complete-resource processing rate. In-progress records and route work are not
represented by the completed counter.

Dedicated Worker peak working set was `518094848 bytes` (`494.09375 MiB`); the
Service terminal snapshot was about `65.918 MiB`; a combined simultaneous peak
was not proven. Compared with the prior Worker peak `490.62109375 MiB`, this is
about `0.71%` higher. No memory-pressure conclusion follows from these isolated
snapshots.

### Diagnostic conclusion and limits

The evidence establishes that candidate build is the first optimization target,
while it does not identify whether I/O, parser/provider, correctness checks,
aggregation, transaction or waits dominate inside that phase. TASK-079 now
provides bounded diagnostic collection for a future completed run, but this
read-only analysis did not produce fresh detailed metrics. The run was cancelled
at about `714.233 s` after admission, before validation/publication; the `<=600 s`
performance target remains unachieved and functional Full Rebuild acceptance is
incomplete. No optimization or correctness-check removal is authorized by this
diagnostic.

Completed: one bounded read-only operational diagnostic of existing Stage C
evidence. Next actor: User/Planner. Next action: decide whether to authorize a
new single Stage C Full Rebuild run using the accepted diagnostic-capable release;
that run remains a separate explicit gate with User-owned Start/Cancel.

## Stage C Attempt 3 / Single Run Authorization - 2026-10-10

User authorized one new real Stage C Full Rebuild run using the accepted
diagnostic-capable release. This is a single canonical `full_rebuild_v2` run
against `F:\work\ZT\Client`, with roots `Assets` and any-depth `**/AIWork/**`
excluded; large-YAML parsing remains deferred. The prior cancelled Attempt 2,
its evidence and diagnostic analysis remain immutable.

User owns the native Project Control Start and Cancel actions. After the exact
target is normally opened and compilation is complete, the user sets the
positive stop budget to `750` seconds, starts one local stopwatch, and clicks
`First Full Index` / `Full Rebuild` exactly once. The product target remains
`<=600` seconds and is judged separately from the finite stop budget. If the run
is not complete at 750 seconds, the user clicks supported Cancel once; if the
control is unavailable, the user reports it and does not retry or process-kill.

Planner performs only bounded identity/readiness checks and finite evidence
observations, then preserves terminal receipts and performs the declared
read-only Stage D binding, timing, memory and query-readiness review. No second
run, automatic retry, queue reset, Initialize, new capture, source repair,
resource-tree/body scan, unrelated suite, Runtime replacement, or Git
stage/commit/push is authorized. Stable terminal evidence goes to one
independent read-only `resdb.verifier.deep` review without another user
confirmation.

Gate: one-run allowance is authorized but not consumed until the actual Start
click. Next actor: User. Next action: open the exact target normally, wait for
compilation, and report readiness before the single Start action.

## Stage C Attempt 3 Prestart Intake - 2026-10-10

User reported the target normally reopened. Read-only intake confirmed its
Editor session PID42844 and matching authoritative project/config identity,
Assets root and any-depth AIWork exclusion. No index/cancel requests or claims
were present; the three checked staging roots were empty. The retained Service
owner is stopped and no target Service/Worker process was observed. Retained
status belongs to the earlier cancelled Attempt2; it is not new progress.

Admission is PENDING for a concrete release prerequisite: both target UPM
manifest/lock and active Runtime still select task077-attempt12-r1-20261009.
No TASK079 local release exists under workspace dist. TASK079 source hash matches
its accepted Attempt7 Result, but accepted source is not an installed release.
The earlier StageC proposal's diagnostic-capable release description was an
intended requirement, not a fact established by deployment evidence. The parent
had requested reopen before resolving this prerequisite; that sequence was
incorrect and must not lead to an old-Runtime measurement run.

The existing Unity MCP call returned HTTP502. ResDB bridge status returned
query_unavailable and was not used to prove target identity. No connection
configuration or fallback process was changed. Live compile/Console readiness
is not independently established by this intake.

Prepared next operation, requiring a separate release/install grant: publish
one immutable workspace-local release task079-attempt7-r1-20261010 using the
existing publisher, validate its distribution, then install/activate the same
Package/Runtime in the exact target through its packaged installer while Unity
is closed. Switch only com.rice.unity-resdb UPM reference, preserving other
dependencies/settings/identities/resources/queues/generations/old releases and
evidence; confirm manifest/pointer/launcher binding after installation and normal
reopen. No source fix, queue reset or automatic Full Rebuild is part of this
prerequisite. Publisher/install failure stops without retry.

No new restore/build/publish/install or command Start was performed by intake.
The authorized single-run allowance remains unused. Next actor: User/Planner;
authorize the concrete release/install prerequisite and close target Unity.

## TASK079 Diagnostic Release Prerequisite Authorization - 2026-10-10

User explicitly authorized publishing one local TASK079 Package/Runtime and
closed ZT for same-release installation/activation, ResDB-only UPM reference
switch and identity verification. This grant covers the existing publisher's
locked restore/Production publish/distribution validation, one packaged installer
invocation and launcher ValidateOnly. Release ID:
`task079-attempt7-r1-20261010`; output:
`dist/0.3.0-preview.1-task079-attempt7-r1-20261010`.
Preserve old releases, unrelated settings/dependencies/resources/queue/active
generations and prior evidence. No source changes, task acceptance reruns,
Initialize/reset, Unity launch, process termination or Git publication.
First failure stops without retry. User normally reopens after installation;
StageC single-run grant remains unused until the later unique Start.

## TASK079 Diagnostic Release Prerequisite Result - 2026-10-10

PASS for authorized local publication, closed-target installation and static
binding verification; live Editor compilation/readiness and StageC are pending.

- Existing publisher ran once, exit0, 85271ms; locked restore, Production
  publish and distribution/native SQLite validation completed without logged
  warnings/errors. Accepted Attempt7 source-file hashes matched before publish;
  package code/config/scripts and lock inventory was unchanged after publish.
- Immutable release: `dist/0.3.0-preview.1-task079-attempt7-r1-20261010`.
  Release SHA256 `9879752a319a85ad98b3b21a22b28d79be9f8a1e6ce1e9affe5cb5a554c9536c`;
  Runtime manifest SHA256
  `647ed677d94f16fd6e3b17309453055e997d8651f7a6eb3ac17bd27e9532d540`.
  Package141 files; Runtime244 payload files.
- User closed the exact target; checked Service/Worker/launch/publisher leases
  available, requests/claims absent and three staging roots empty. Unrelated
  Unity/Fixture bridges were not stopped. Packaged installer ran once, exit0,
  installing/activating the same release and retaining the old TASK077 release.
- Only ResDB's UPM manifest reference changed to that immutable Package.
  Other UPM fields and dependencies unchanged. packages-lock.json deliberately
  stayed unchanged while Unity was closed; normal UPM resolution after reopen
  is still pending, not claimed as complete package-lock binding.
- Installed244 files passed length/hash verification; active pointer and
  actual manifest digests match. Launcher ValidateOnly exit0 resolved the new
  Sidecar. Settings/project identity/config/parallel settings/ack/queue head/
  active-generation existence and digests remained unchanged.
- User/Machine environment digests unchanged across publish, install and
  ValidateOnly. No persistent environment/PATH write, source fix, Unity launch,
  resource read, Initialize/reset, command Start or Git publication.
- Evidence/backups/logs under
  `.codex-artifacts/task079-release-r1-20261010/`; generated publisher work under
  `.codex-artifacts/local-release/task079-attempt7-r1-20261010/`. Existing evidence
  and old releases remain recoverable; no unrelated cleanup performed.

Completed: release/install prerequisite, no Full Rebuild allowance consumed.
Next actor: User. Next action: reopen the exact ZT project normally and wait for
compilation/UPM resolution, then report readiness. Planner checks the actual
loaded Package, Runtime and diagnostics binding before the already-authorized
single Start. Do not click Initialize, Retry or Full Rebuild before that check.

## Stage C Attempt 3 Live Reopen Intake - 2026-10-10

User reported ZT reopened. Bounded filesystem/process intake confirmed Unity
PID12204 is the exact `F:\work\ZT\Client` project. Package manifest and lock both
resolve the TASK079 release Package; active Runtime points to
`releases/task079-attempt7-r1-20261010/win-x64` and its manifest digest matches.
The old TASK077 release remains retained. No index/cancel request or claim is
present, all three checked staging roots are empty, and the retained Service
owner is stopped; the earlier cancelled status is historical.

Current available physical memory is about `3.47 GiB` and F: free space about
`117.17 GiB`; this is a risk observation, not a product failure. The registered
Unity MCP returned HTTP502 during the read-only Editor-state call, so live
compilation completion and Project Control button readiness are not independently
proved by Planner. No fallback launch, endpoint reconfiguration or command was
performed. User must visually confirm compilation is complete and the native
button is enabled before the single authorized Start.

Next actor: User. Next action: confirm Editor compilation is complete and
`First Full Index / Full Rebuild` is available; set stop budget `750` seconds and
click once. Do not click Initialize, Retry or a second Full Rebuild.

## Stage C Attempt 3 Ready-to-Start - 2026-10-10

User confirmed Unity compilation completed without errors. Together with the
filesystem binding, package/lock/runtime identity, empty request/claim/staging
state and retained old release recorded above, this satisfies bounded prestart
admission. Unity MCP remains unavailable (HTTP502), but the user has visually
confirmed the live Editor state and native control availability.

The one-run allowance is now ready but remains unconsumed until the user's
physical click. User owns the exact Start timestamp and the one supported Cancel
at the 750-second boundary; Planner will not click, poll continuously, retry,
reset or terminate processes. Stage D evidence collection begins only after a
bound command is visible and remains read-only.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `none`
- Verifier: `resdb.verifier.deep`
- Operational operator: `Planner`, only for separately authorized named stages.
- Selection reason: reuse the already accepted release; independent deep review
  covers real publication, storage, timing and callback boundaries without a new
  source-development task or repeat audit. Resolve exact registered model/reasoning
  from `docs/contracts/session-profile-routing-v1.md`.
- A named operational authorization may cover a coherent admission/install/run/
  evidence chain and its stable-result Verifier stage; the exact authorized
  stages, start/cancel owners and single-run allowance must be recorded first.
  This card does not itself grant those actions. Parent waits for review completion.

## Objective

Complete one bounded real representative-project Full Rebuild v2 attempt using
the same immutable package/runtime accepted in Fixture (latest accepted release
selection is recorded in the dated continuation below). Establish resource
index correctness, publication/command completion, query readiness and actual
elapsed/peak-memory evidence. Product target is a completed correct run <=600s.
Report functional, performance and evidence verdicts separately. If the target
is missed, identify measured cost before proposing another coherent work slice.

## Frozen product scope

- Roots `Assets`; excludes `**/AIWork/**`. Actual target supplied by User is
  recorded only in ignored local target-binding evidence. No project switch.
- One user-facing Full Rebuild path, canonical `full_rebuild_v2`,
  `full_rebuild_coverage_v2`; no separate legacy/Fast comparison run.
- Code/opaque use identity-only routes without full source-body reads. Ordinary
  Unity YAML parses through accepted production route. Large YAML retains
  identity and explicit parsing/relationship deferral; no v4/full-body strategy.
- Missing .meta silently excluded before source-content routing. Recognizable
  conflicted .meta excluded with bounded count/path diagnostics. Other genuine
  identity/I/O/validation errors retain existing fail-closed behavior.
- One initial inventory and Unity import callback queue. ResDB owns its own
  serialized indexing, not Unity/OS execution; no OS Watcher/global-convergence
  reintroduction. Updates during rebuild wait and process serially afterward.
- Correctness checks remain enabled. Complete means coverage/semantic contract,
  not full-body archival of every resource; deferred relation queries remain
  truthfully incomplete rather than fabricating edges.

## Scope and continuous stages

### A: bounded risk/admission planning

- After authorization, inspect exact target's settings/binding/package/runtime,
  current published-generation/queue continuity, competing live ownership and
  available resource headroom with bounded read-only checks. Do not enumerate
  the resource tree or open source/.meta contents as a planning prerequisite.
- Reuse existing sanitized dataset/calibration evidence only if applicable.
  Record age,distribution assumptions and uncertainty; old v1 capture cannot
  prove current v2 source equality. No new capture or strict projection work.
- Use an evidenced risk judgment, not a pre-run proof of exact <=600s. Uncertain
  or above-target estimate is disclosed; it is neither an automatic refusal nor
  performance PASS. Unrelated CodeDB activity alone is not a refusal; record it
  only when measurable resource contention affects the scoped attempt.
- Inventory available production telemetry and its units. Separate existing
  observability from missing measures; do not fabricate zero values or silently
  dispatch instrumentation development. Notify User of material evidence gaps.

### B: install the accepted release and admit the exact live target

- User normally closes/reopens target Unity; do not kill or launch Unity.
  Install the existing immutable release via its packaged
  `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release>
  -ProjectRoot <authorized-target> -Activate`, once. No new restore/build/publish.
- Switch only ResDB's target UPM reference to that same packaged release; preserve
  other dependencies,settings,resources,old releases/generations and evidence.
  Verify package/runtime manifest/pointer/hash binding and launcher ValidateOnly.
- After normal compilation, prove exact Editor/project,actual Service Runtime,
  formal binding/scope and supported command entry. Use existing Unity MCP/CLI
  only if available and authorized; no connection reconfiguration/fallback launch.
- Git/SVN cleanliness or a particular Unity MCP version is not a product gate.
  First-index unavailability is distinguished from transport/binding failure.
- Matching adoption/Initialize may be used only if included in the named grant.
  Unknown/incompatible old identity or queue stops for disposition: no hidden
  reset/migration/manual queue edit. Prior development reset policy is not a
  real-target reset authorization. No automatic Full Rebuild follows readiness.
- Confirm the normal First Full Index/Full Rebuild and supported Cancel controls,
  their correct command mapping and the named available start/cancel owner.
  Do not claim reliable automated clicks without actual callable capability.

### C: one explicitly authorized real run

- Exactly one native Project Control start action, canonical full_rebuild_v2.
  Freeze start/cancel owners in the authorization entry; if delegated to User,
  use one local stopwatch and explicit completion/deadline reports. If automated
  control is selected, prove that capability and its timing before starting.
- Record UI-click time when reliably available, command admission,job/launch and
  monotonic elapsed anchor. Main product duration is command admission through
  baseline publication,query readiness and command terminal cleanup. Report
  UI click-to-completion separately; no precise claim from an imprecise timestamp.
- Performance PASS requires <=600s for that complete interval. Publication alone
  or process uptime cannot substitute for command completion. Later Unity callback
  catch-up and post-run verification timings are separate and explicitly labelled.
- At 750s from the start action, if completion is not established, named owner
  requests supported Cancel once. Also cancel on scoped integrity/ownership failure
  or observed resource danger. Do not process-kill, forge a control file or claim
  a deadline enforced when the owner/control was unavailable. Record cancellation
  request time and terminal convergence separately; bounded observation, no loop.
- No repeated click when outcome is uncertain, automatic retry,second Full Rebuild,
  alternative index command,new source patch or new dataset capture. Stop on the
  first actual failure,retain original errors and partial telemetry.

### D: evidence, attribution and one independent review

- Bind command/request/job/launch/result/lifecycle/receipt/generation/ack identities,
  v2 coverage and actual database/manifest/pointer hashes. Use installed compatible
  SQLite read-only for the published generation's integrity check. Verify prior
  generation continuity on failure/cancel and truthful live query freshness.
- Review bounded representative query samples through existing APIs. Include exact
  lookup,dependencies/references and applicable coverage diagnostics; label this
  correctness sampling,not full corpus/query benchmark acceptance.
- Record Console error baseline/delta and completion/request/claim/staging state.
  If a later active pointer exists, account for each observed direct callback
  successor with closed bindings; do not demand exactly one successor or mix its
  elapsed time into the manual baseline.
- Report existing initial-inventory/manifest,read/parse,database-write,validation,
  publication and cleanup phase measurements, or precise unavailable status.
  Include route counts,processed/indexed units,bytes,throughput interval/denominator,
  peak Worker memory and Service/combined memory where actually measured. Distinguish
  files,records,attempts and queue messages. Service/Worker nested phases and overlapping
  operation metrics cannot be summed into wall time; sampled peak is not exact peak.
- A target miss gets one consolidated measured-cost analysis: largest exclusive
  phases,I/O/CPU/memory evidence,duplicate enumeration/reading/validation or redundant
  tool work when supported. No assumption that disabling correctness is the remedy.
  Related recurring failures/design contradictions return to requirement/design
  review instead of repeated narrow patches.
- Stable evidence and released operator admit one read-only independent Verifier
  within its named authorization. Reuse accepted source/generated and Fixture evidence;
  no new source audit/tests or another operational run. Review target300/hard600s,
  first failure stops, parent waits and persists consolidated verdict/findings.

## Release binding

- Release: `dist/0.3.0-preview.1-task067-r6-20261009`.
- release.json SHA-256:
  `1d57a0cf7899888b3b1d4397ba114766e9e6e13c573f9631a6ab436c790e2c61`.
- Runtime manifest SHA-256:
  `7444d8a02e5a156c8203b313184bf0f72bc1072cb09f0abb55180000cb60a19f`.
- Accepted TASK-074 source snapshot:
  `bb0b21cd430a8dcff72a8a0b25dfc2b397cbc9d8296d6878b7fb53a3c0f38102`.
- Fixture D1 PASS with limits:
  `.codex-artifacts/task067-r6-20261009/d1-attempt2-verifier.md`.
  This reference is separate-layer evidence,not representative acceptance.

## Constraints and non-goals

- Task preparation does not authorize real source reads,Runtime install/adoption,
  MCP/CLI actions,start/cancel,reset,build/test/commit/push. Record named stage grant.
- No source implementation change,full regression,large-YAML parsing,new capture,
  forensic export,query benchmark,OS watcher,foreign process control or remote release.
- Preserve all unrelated dirty/local state; no Git/SVN prerequisite. Private target
  paths and resource details belong in ignored bounded evidence,not versioned reports.
- No AIServer Memory/Wiki. Keep full evidence handoffs <=64KiB and task results concise.
- Human waits are separate; operational automated preparation/review segments bounded
 600s inclusive report time. The authorized real indexing run has the explicit750s
 cancel boundary above rather than pretending it is a600s passing run.

## Acceptance criteria and gate classification

- [ ] Exact target and immutable Package/Runtime binding admitted with documented risk.
- [ ] One v2 command correctly publishes and completes,or failure/cancel is faithfully
  classified with prior-generation protection and terminal cleanup evidence.
- [ ] Published v2 database integrity/coverage/query samples correct; no partial or
  mixed-identity success. Owned command/staging converge; callbacks remain truthful.
- [ ] Total elapsed and available phases/throughput/memory have explicit units,bounds,
  overlaps and gaps; target verdict is independent of functional verdict.
- [ ] Stable result independently reviewed; errors,limits and deferred work preserved.
- Functional verdict: PASS/FAIL/BLOCKED/INCONCLUSIVE. Cancelled/incomplete run cannot
  satisfy successful Full Rebuild acceptance,even if cancellation behavior is correct.
- Performance verdict: PASS only complete correct run <=600s; FAIL for a known complete
  run above600s or an exceeded target without completion; INCONCLUSIVE when time cannot
  be reliably bound. Cancellation does not turn a missed target into performance PASS.
- Evidence status: COMPLETE/WARNING/PARTIAL/DEFERRED. Missing noncritical telemetry is
  explicit evidence limitation,not fabricated product error or blanket hard gate.
- Unavailable transport/start/cancel control blocks only the named operation. Genuine
  publication/storage/identity corruption is functional failure. Findings returned
  together for User disposition; no automatic repair or repeat audit.

## Result and next

Append immutable concise results per actual stage/attempt with changed paths,
original errors,command exits,exact evidence bindings,verdicts,limits and next_handoff.
Keep successful installation,Full Rebuild correctness,performance and representative
query sampling as separate evidence layers. Preserve TASK-064 v1 failure unchanged.

- Actor: `User/Planner`
- Action: authorize the exact bounded Stage A target/admission reads and align the
  installation/start/cancel owners before operational stages.
- Gate: operational actions NOT AUTHORIZED; one real-run allowance NOT CONSUMED.
- Dispatch status: `prepared_waiting_operational_stage_authorization`.

## Stage A/B Installation Continuation - 2026-10-09

- User requested continuation after agreeing target should remain closed for
  installation. Planner admitted bounded configuration/runtime/process/resource
  reads and the supported R6 install plus ResDB-only package-reference switch.
- Exact target exists and no matching Unity/Sidecar live process was observed.
  Available memory10.46GiB; target/output volumes117.19/112.57GiB free at intake.
  No resource-tree enumeration or source/.meta content read. Existing source-linked
  ResDB package and old Runtime differ from the accepted immutable release.
- Legacy control project identity differs from current ProjectSettings identity;
  old configuration lacks formal v2 binding fields. No active generation or v2
  queue head at the named production paths. These observations do not authorize
  adoption/reset or prove missing state elsewhere. Preserve old settings/control
  evidence; complete package/runtime installation separately from live adoption.
- Full Rebuild,start/cancel and any incompatible-state reset remain NOT AUTHORIZED.

## Stage B Installation Result - 2026-10-09

- Supported packaged R6 installation PASS,exit0,8,859ms. Exact target remained
  closed; Service/incremental/Worker/launch/publisher locks released,no current
  index request/claim or owned staging at checked production paths. No process kill.
- Active Runtime now R6;244/244 installed file length/hash checks PASS,manifest
  and pointer digest match frozen release. Installer verified release Package
  and Runtime inventories. Only ResDB UPM reference switched from source-linked
  checkout to matching immutable dist package; other dependencies unchanged.
- UPM lock/settings/project version/old control configuration and any captured
  receipts remain unchanged before reopen. Old Runtime retained. Local backups,
  logs,before/admission/installed receipts:
  .codex-artifacts/task075-representative-rebuild-v2/.
- Live binding remains PENDING: legacy control and current settings identities
  and exclusions differ. Supported formal adoption is a later explicit action;
  no settings/control/queue reset was done. Launcher ValidateOnly deferred until
  valid formal binding; do not report live-ready from installation success.
- User next opens the exact target normally and waits for compilation,without
  index/adoption/recovery clicks. Planner then reads live identity and discusses
  the existing supported adoption/excludes transition. No Full Rebuild is authorized.
- No source/.meta content reads,Dataset capture,Unity launch,build,test,publish,
  source repair,commit/push. Initial oversized configuration output corrected to
  compact metadata; this is an inspection limitation,not product failure.

## Stage B Human Reopen Read-only Intake - 2026-10-09

- User opened exact representative target. Existing Unity MCP connects to that
  project,2022.3.47f1,Editor idle/not compiling/not updating. R6 package is resolved
  by UPM and active Runtime pointer matches installed manifest. No target Service
  live process at intake; first-index readiness not claimed. No MCP reload needed.
- Console baseline has2 entries: CharacterOverlayRenderer Update signature error
  and Unity type-null assertion. No ResDB-attributed error established by these
  bounded entries; preserve as baseline,not a blanket zero-error admission gate.
- Authoritative settings/control identities still differ; settings excludes empty
  while frozen/legacy control excludes **/AIWork/**. Formal adoption not performed.
  Current ResDB query connector remains Fixture-bound and was not used as target
  evidence. Project Control window not open in observed Editor window list.
- Local evidence live-open-admission.json. Next proposed named action: preserve
  authoritative project ID,add the agreed settings exclude,then native Initialize
  Project to transition legacy binding into formal binding/capture and lightweight
  Service readiness. Explicit incompatible owned development queue/application
  reset requires its declared grant; no manual control identity edits/migration.
  Preserve resources,old canonical binding history,published DBs and receipts.
- User decision pending for that settings/adoption/reset action. No resource read,
  Initialize,Service retry,index,start/cancel,queue mutation or Git publication.

## Stage B Formal Adoption Authorized - 2026-10-09

- User explicitly authorized preserving authoritative settings project ID,adding
  **/AIWork/** excludes and one supported Initialize Project equivalent operation.
  Grant includes the supported owned incompatible development queue/application
  reset required by this legacy-to-formal transition,not arbitrary Library cleanup.
  Preserve source resources,published DBs,old canonical binding history and receipts.
- Planner may invoke the same existing InitializeDefaultWithOutcome and
  RequestServiceReadiness methods used by Project Control through current ZT Unity
  MCP execute_code. Methods independently reflected in live Editor; exact target
  idle and verified. No new script,synthetic callback or raw control-file write.
- Capture/readiness startup is authorized; first Full Rebuild,Worker/index command,
  retry after failure,source repair,test/build and Git publication remain excluded.

## Stage B Adoption Attempt 1 First-failure Stop - 2026-10-09

- Exact existing native initialization invoked once via ZT Unity MCP after
  authorized settings exclude edit. It threw InvalidDataException:
  `Invalid exclude asset path prefix: **/AIWork/**` before binding transition;
  RequestServiceReadiness was not invoked. No index/Worker command or retry.
- Bounded attribution: production UnityResDBSettings validates exclusions as
  concrete Assets path prefixes strictly below roots and uses descendant matching.
  The agreed task/legacy configuration uses a wildcard directory exclusion.
  This is a scope-language mismatch,not a Unity MCP transport problem or a missing
  resource. Planner failed to check this setting syntax before the authorized
  edit/invocation; no accepted Fixture claim proves this wildcard case.
- Removed only the invalid setting introduced here. Full settings byte hash again
  equals backed-up pre-attempt settings. Legacy control binding unchanged; no v2
  queue/application root created,no target Service/Worker process observed. Old
  Runtime,resources and evidence remain; R6 installation itself remains accepted.
- Original exception/tool receipt retained at local adoption-attempt1-error.json.
  Functional operation did not complete / evidence PARTIAL. Full Rebuild NOT RUN.
- Return to scope/design alignment before another initialization: decide the single
  production excludes language shared by authoritative settings,formal binding,
  inventory/reader/callback admission and reports. Preserve agreed all-level AIWork
  exclusion unless User explicitly changes it; a single root path prefix is not
  equivalent. No local whitelist workaround,source repair or new attempt dispatched.
  Next actor User/Planner; current operation stopped,writer none.

## Exclusion Product Semantics Confirmed - 2026-10-09

- User explicitly retains exclusion of AIWork folders at any depth. Keep configured
  **/AIWork/** semantics; do not narrow to one fixed directory to bypass validation.
- Bounded source attribution confirms Service ProductionExcludeMatcher and Editor
  queue match globs,but real settings/formal settings readers still validate concrete
  prefix paths. Complete-segment matching,canonical scope/hash and callback/scanner
  agreement require one coherent source/generated closure,not only a local validator edit.
- Prepared TASK-076-coverage-exclusion-closure with Coder/Verifier deep profiles,
  focused dual-graph primary/nearest regressions and no operational mutation. User
  design agreement does not dispatch that source task. TASK-075 stays paused until
  accepted source,matching new immutable release/installation and new adoption attempt
  authorization; no in-place patch to accepted R6 or source-linked target workaround.

## TASK-076 Scoped Closure and Next Release Selection - 2026-10-09

- TASK-076 DONE: current v2 arbitrary-depth explicit AIWork exclusion accepted by
  shared/Worker33/33, source review and actual Fixture Editor4/4 with independent
  scoped PASS/no findings. Legacy OS watcher defect deferred outside v2; real
  settings execution gap CLOSED. Historical adoption failure remains immutable.
- Next proposed consumed release is the exact Fixture-validated immutable
  `dist/0.3.0-preview.1-task076-s5-20261009`, release SHA-256
  `509a27b12c66047dc96bd2e740ddd460bcd6a4a2d4879155fb69a0ffd3af76de`,
  Runtime manifest SHA-256
  `a3d46050df010b1811ff9756dc866a56111e337ba45139b0fd1228a8f73100f9`.
  Runtime244/Package141 files. Existing ZT installation is still R6; S5 has NOT
  been installed or activated in ZT by TASK-076.
- Before Stage B continuation, align one named authorization for same-release
  closed-target install, User reopen, correct project/package/runtime identity,
  explicit Assets/**/AIWork/** configuration adoption and lightweight readiness.
  Preserve project ID, other dependencies and existing index/evidence. Existing
  reset policy does not grant arbitrary real-project queue reset.
- No new restore/build/publish, Dataset capture, real source body read or index
  follows merely from source/Fixture PASS. Stage C remains separately authorized
  with actual start/cancel owners and one-run allowance. No representative run
  has yet been consumed in this card.

Completed: received TASK-076 accepted closure and proposed same-release handoff.
Next actor: User/Planner.
Next action: align and authorize named ZT Stage B S5 installation/adoption.

## Stage B S5/Adoption Attempt 2 Prepared Scope - 2026-10-09

Read-only continuation check found target Unity/ResDB processes absent. ZT still
resolves immutable R6 Package/Runtime. Authoritative settings retain project ID
`6663851e-c6e9-434c-9e01-c28391c7d981`, roots Assets and empty excludes; legacy
v1 configuration retains its older project identity and **/AIWork/** exclusion.
No current v2 queue/application root, active-generation pointer or index
request/claim exists at the checked exact paths. This is bounded target-state
evidence, not a resource-tree inventory or a pre-run performance proof.

Next named grant, ready for User decision, covers one continuous chain:

1. Recheck exact-target inactivity/ownership and named protected state; preserve
   immutable prior adoption failure. Install the accepted S5 Package/Runtime
   once with its packaged installer, changing only the ResDB UPM dependency.
   Retain R6, unrelated dependencies, resource files, authoritative project ID,
   existing databases and operational evidence. No rebuild/publish/restore.
2. User normally reopens ZT and completes compilation. Through an existing
   project-verified Unity MCP connection, prove live project, installed release
   Package and Runtime identities. No reconnect/reconfigure or automatic Unity
   launch/kill. Do not use Fixture-bound resdb tools as ZT evidence.
3. Add only the explicit **/AIWork/** exclusion to authoritative settings; keep
   roots Assets and existing authoritative project ID. Invoke supported native
   InitializeDefaultWithOutcome once, preserving the old canonical configuration
   in supported binding history, then request lightweight Service readiness.
   Any existing incompatible *owned development* queue/application state may be
   reset only through that supported transition at the exact import-queue-v2 and
   incremental-v2 roots, with its normal ownership/lease checks; no manual
   Library deletion or alias/migration compatibility. These roots are currently
   absent, so no historical queue loss is claimed. Unknown/active/unowned state
   or conflicting formal binding stops for disposition.

Verify formal project/instance/config/scope, selected Runtime and idle readiness;
record errors/baseline and settings changes distinctly. Native Initialize may
enable normal capture/readiness, but no resource scan, Dataset capture, Worker,
Full Rebuild or start/cancel action is authorized by this grant. Do not sample
resource bodies or broaden into performance validation. First actual operation
failure stops with original evidence; no retry or source repair. After PASS,
align telemetry/risk and actual start/cancel owners for separately authorized
Stage C. Git stage/commit/push remains outside this scope.

Current gate: proposal prepared, no new installation/adoption attempted.
Next actor: User.
Next action: authorize this exact Stage B continuous install/reopen/adoption/
readiness chain, with User-owned Unity reopen and no Full Rebuild.

## Stage B S5/Adoption Attempt 2 Authorization - 2026-10-09

User explicitly authorized the entire prepared three-step chain above. Operator
Planner starts exact-target closed-state S5 installation now, then waits for User
to normally reopen ZT. Continue identity/one Initialize/readiness without a
second approval, within the frozen grant. Supported incompatible owned
development import-queue-v2/incremental-v2 transition is included; unknown or
active ownership fails closed. Preserve authoritative project ID and old
canonical binding history. No new source work, publish/build/restore, private
resource read, Dataset capture, Worker/index, Full Rebuild, process termination
or Git publication. First actual failure stops and retains original evidence;
no automatic retry.

## Stage B Attempt 2 Closed-Target Installation Result - 2026-10-09

Installation layer **PASS**; actual live adoption/readiness **PENDING**.

- Confirmed exact target Unity/Service/Worker absent, named leases available,
  index request/claim absent and Worker/publication staging empty. Did not inspect
  resources or stop unrelated processes.
- Installed same immutable Fixture-validated S5 with its packaged installer once,
  exit0. Runtime244 payload lengths/hashes match; active pointer selects
  `releases/task076-s5-20261009/win-x64`, manifest SHA-256
  `a3d46050df010b1811ff9756dc866a56111e337ba45139b0fd1228a8f73100f9`.
  Release SHA-256 remains
  `509a27b12c66047dc96bd2e740ddd460bcd6a4a2d4879155fb69a0ffd3af76de`;
  Package141 entries verified by the installer. R6 retained intact.
- Changed only ResDB's UPM reference to the new immutable Package; unrelated
  dependencies/registries and optional properties preserved. Protected settings,
  legacy configuration, package lock, profile/ack and named absent queue/active
  generation state unchanged. Authoritative project ID preserved.
- Local evidence/driver/backups/log under
  `.codex-artifacts/task075-s5-adoption-attempt2-20261009/`.
- Launcher ValidateOnly awaits actual formal binding adoption, consistent with
  the existing legacy-to-formal boundary. Installation identity/hash PASS does
  not claim the old logical project/configuration is already adopted.
- NOT RUN: Unity launch, live compile/MCP identity, scope edit, Initialize,
  transition/reset, Service readiness, Full Rebuild, resource/Dataset reads,
  new builds/restores/publish/tests, process termination or Git publication.

Completed: closed-target same-release installation and preserved state evidence.
Next actor: User.
Next action: normally reopen ZT and complete compilation; Planner then continues
already authorized exact live identity, one scope adoption/Initialize/readiness.

## Stage B Attempt 2 Live Adoption/Readiness Result - 2026-10-09

Stage B **PASS / READINESS_NO_BASELINE**. Overall TASK-075 remains DOING;
representative Full Rebuild, performance and publication acceptance NOT RUN.

- User normally reopened the exact ZT target. Existing Unity MCP verified the
  live project and accepted S5 package location; Editor was not compiling,
  updating or playing. No endpoint reconfiguration or automatic Unity launch.
- Changed authoritative settings only by adding explicit **/AIWork/**. Roots
  Assets and authoritative project ID preserved. Other UPM manifest fields and
  dependencies preserved; resolved ResDB package lock selects the same S5.
- Invoked native InitializeDefaultWithOutcome exactly once, then supported
  RequestServiceReadiness. initialized/bindingCommitted/auxiliaryStateChanged
  true; formal resdb-project-config-v2 capture enabled. Native settings hash
  `11573438c1407a8404fab348971f50ac0fee7c26d89ac49730fa52b9c33de1cc`;
  configuration compatibility-projection hash
  `8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`.
  Physical config-record SHA-256 is separately
  `0b5ab9966ec4322e5871ec08da11634a5ead0364f33470376fe814971b6dd065`.
- Supported binding history retained the old canonical config byte-for-byte,
  SHA-256 `b881737ec95a611e11b3ed799e1d4510251ec9378b9eb296b3b064ef33f4d687`.
  Three prior terminal ack slots retired with command/identity/digest receipts;
  these are retirement evidence, not a claim of full ack-content archival.
- Service PID40680, start-time/owner/instance and actual executable match selected
  S5 Runtime. Manifest hash remains
  `a3d46050df010b1811ff9756dc866a56111e337ba45139b0fd1228a8f73100f9`.
  Launcher -ValidateOnly exit0 observed in this attempt; not repeated for logging.
- Live supervisor reports `Service ready; first full index required`, LastError
  null. Service-produced status matches formal identity/config hash, no active
  generation, first_full_complete false, worker_phase none and no command.
  Its service_state `stopped` maps indexing coordinator ServicePhase.Stopped
  (ExternalControlAdapter.PublishStatus), not OS-process death. Query transport
  readiness and a completed/queryable index baseline are distinct evidence.
  Status elapsed_ms is Service uptime, not Full Rebuild duration.
- Index request/claim absent; Worker/publication staging entries0; active pointer
  absent. Import queue head absent; no observed/applied watermark or caught-up
  claim. No resource inventory or artificial callback/head was generated.
- Console before/after contains the same two pre-existing non-ResDB entries
  (CharacterOverlayRenderer Update signature and type assertion). No new ResDB
  error established; blanket Console Error=0 was not imposed.
- Local immutable evidence in
  `.codex-artifacts/task075-s5-adoption-attempt2-20261009/`: live-admission.json,
  initialize-result.json, task075_service_ui.json, task075_after_1.json and
  adoption-final.json, plus installation driver/backups/result already recorded.
  A read-only final-check helper initially compared record SHA-256 to semantic
  ConfigurationHash. Original check error retained in final-check-attribution.json;
  source confirmed formal hashes use compatibility projection. Corrected helper
  separates record digest and native/Service identity binding. No Initialize,
  readiness request, installer or index operation was retried.
- NOT RUN: Full Rebuild/Worker/index, source/meta reads or resource enumeration,
  Dataset capture, tests/build/restore/publish, process termination, Git stage,
  commit or push. R6 and prior evidence preserved.

Completed: authorized Stage B Attempt 2 installation/live adoption/readiness.
Next actor: User/Planner.
Next action: align Stage C telemetry/risk and actual start/cancel owners, then
authorize the single representative run and its stable-result Stage D review.
Gate: Stage C remains NOT AUTHORIZED; no run allowance consumed. Product target
<=600s, supported Cancel boundary750s, large-YAML parsing deferral and all-level
AIWork exclusion remain unchanged. No additional Stage B audit dispatched.

## Stage C Continuous Run/Review Proposal - 2026-10-09

Prepared for alignment; NOT AUTHORIZED and no command enqueued.

- Reuse accepted S5 and admitted Assets/**/AIWork/** formal scope. One native
  First Full Index action maps to the same Full Rebuild v2 production command;
  no second Fast/legacy run or large-YAML parsing. No preparation resource scan.
- Source and live reflection confirm the existing Enqueue(kind,unityVersion,
  createdUtc) command entry; method inspection is not an executed start/cancel
  or proof of deadline automation. Proposed normal start and deadline Cancel
  owner: User, matching the prior human-control preference. Planner handles
  bounded evidence checks/attribution; no autonomous start, process kill or
  invented automatic-cancel guarantee. Freeze owners in the actual grant.
- User starts one local stopwatch with the single First Full Index click and
  reports the action. Record click uncertainty separately from bound admission,
  job timing and terminal completion. At600s unfinished means target missed;
  no repeated click. At750s from click, User requests supported Cancel once if
  complete publication/query readiness/terminal cleanup is not established.
- Current S5 provides Service/Worker phase timing fields and Full Rebuild result
  elapsed/processed/total/identity/fact/DB-byte/peak-working-set fields. Availability
  and binding must be checked on the actual result; field existence alone is
  not complete instrumentation coverage. Runtime uptime is not job duration;
  records are not automatically files. Nested phases and operation metrics do
  not add to wall time. Unmeasured detailed inventory/parser/writer costs and
  combined memory peak stay explicit gaps, not zeros or inferred benchmarks.
- No polling loop. Use agreed finite progress observations and terminal/deadline
  handoff; avoid continuous resource reads. Real run may exceed600s or fail on
  actual source data despite accepted synthetic/Fixture evidence. Risk judgment
  admits a bounded attempt, not advance performance PASS.
- Proposed single named authorization covers Stage C one run/start/cancel,
  read-only Stage D binding/storage/query-sample/phase attribution, and one
  stable-result independent Verifier subagent. Parent waits for review. No Coder,
  automatic repair/retry, fresh Dataset capture, release or Git publication.
- If incomplete/cancelled, functional Full Rebuild PASS is unavailable; report
  original error, target verdict, available telemetry and cleanup distinctly.
  Consolidate measured bottlenecks and redundant work before another design task.

Next actor: User/Planner.
Next action: agree actual start/cancel ownership and authorize this coherent
Stage C/D chain; do not click before operational timing/evidence setup is ready.

## Stage C/D Continuous Authorization - 2026-10-09

User agreed the proposed continuous one-run/evidence/independent-review chain.
Start owner **User**: one normal First Full Index click with local stopwatch.
Cancel owner **User**: one supported Cancel if incomplete at750s from click,
or scoped integrity/ownership/resource danger. Planner prepares and captures
bounded evidence, attributes results and dispatches one stable-result read-only
resdb.verifier.deep subagent, then waits. No automated deadline guarantee or
Planner start/cancel substitution. No Coder/repair/retry/second run/commit/push.

Current operation: preparing before snapshot; one-run allowance not yet consumed.
Finite progress observations may occur at approximately60/300/600s and terminal
or750s cancellation handoff, only as bounded snapshots, no polling loop. User
owns deadline locally even if Planner transport is unavailable. Service uptime,
Worker time and human click uncertainty remain separately reported.

Pre-start live read-only check: exact ZT MCP/Editor idle, supervisor
`Waiting for first full index`, LastError null. Prior Service PID40680 has exited,
owner lease stopped; prior Stage B readiness remains historical, not current
live-process evidence. Supported supervisor source admits normal processing
startup on pending/claimed index; no repeated Initialize/readiness operation.
Console still has the same two prior project entries, no new ResDB error shown.

## Stage C Attempt 1 Preparation Complete - 2026-10-09

- Saved one-shot before.json and live-pre-0/2.json under ignored
  `.codex-artifacts/task075-stagec-attempt1-20261009/`. Snapshot includes UTC
  read window, monotonic tick/frequency, exact control/config/package/runtime,
  prior-generation absence, process memory and resource headroom. Private target
  details stay local. Capture helper is single-shot/read-only to target, not a
  polling monitor or cancellation controller.
- Exact formal scope/authoritative project ID/S5 selection rechecked; index
  request/claim and active pointer absent, staging0, no Worker command, no new
  initialization. Source HEAD f6a33cd21b07490c374be6b73ea42d1a56e2ca11,
  staging empty; dirty source not used as a product gate or deployed payload.
- Available memory7.19GiB, output-volume free117.57GiB at preparation. Memory
  headroom is lower than earlier historical observations; no exact workload
  peak or <=600s forecast is proven. This is disclosed runtime risk, not an
  unrelated-process gate. Stop/cancel for observed system resource danger;
  result will distinguish actual Worker peak from sampled/lifetime process peaks.
- Operator setup ready. User may now click First Full Index exactly once and
  start local stopwatch, then report action. User retains750s supported Cancel
  responsibility. Planner has not clicked or enqueued anything. No run consumed
  until the actual action; subsequent snapshots bind its command/job IDs.

Completed: bounded operational preparation, no Full Rebuild started.
Next actor: User (single start), then Planner (authorized evidence chain).

## Stage C Attempt 1 Failed Terminal / Frozen Handoff - 2026-10-09

User reported the single First Full Index click. Bound command
`fed02911-1a18-4924-9dde-3e96b2f2b129`, canonical full_rebuild_v2,
job `job-fed029111a1849249dde3e96b2f2b129`, Worker launch
`45f8c7ac-b90b-49c7-a9e3-f2c43f0f6396`. One successful Worker launch and
maximum concurrency1 in lifecycle; no Planner index click or second run.

Functional result **FAIL**, published false, reason `resource_elapsed_time`.
Worker result elapsed305073ms; phase total305089.2716ms. Actual handoff retains
maximum_elapsed_milliseconds300000 and round_deadline_milliseconds300000,
despite this task's600s completed-product target and750s cancel boundary. Do not
call the early failure a successful <=600s run or change live limits/retry.
Performance success duration is INCONCLUSIVE because no complete index exists.

- Exact Worker phase ticks sum checked at10000000Hz: bootstrap_recovery
  0.0881973s; manifest_baseline64.9551246s (~21.29%); interrupted candidate_build
  240.0455382s (~78.68%); terminal_write_cleanup0.0004115s. Candidate validation
  and publication not entered. Phase names alone do not identify detailed I/O,
  parsing, validation or writer costs within candidate_build.
- Worker peak514453504bytes =490.62109375MiB. This is dedicated Worker process
  working set, not combined Unity/Service peak or private memory. Available memory
  snapshots vary; no observed evidence makes unrelated CodeDB a cause.
- total_records133634, processed_records0 in failed result. These are result
  counters, not proven unique file counts or0-files/second throughput. Failure
  fallback/default counters require care; route/read/parse operation breakdown
  unavailable. Do not infer all133634 sources were read or none were attempted.
- Original Service PID46764 exited1 with stderr
  `UnauthorizedAccessException: Access to the path is denied.` Exact denied path
  and stack unavailable. Original Stage B Service PID40680 earlier exited with
  the same error after readiness; failure log preserved. No cause inferred from
  MCP/version/permissions alone. Status froze at validating_manifest while Worker
  continued building_candidate; stale Service status is not current progress.
- Planner requested early supported cancellation by its declared User owner.
  User reported Cancel unavailable; no cancel click/request established. Planner
  did not substitute a native command, kill a process or claim deadline enforcement.
  Worker failed automatically before750s. Product supervisor restarted Service
  PID31820 and recovered failed terminal ack/lifecycle; Planner did not retry Service.
- Exact handoff/result/Worker-timing/lifecycle/ack hashes cross-bind. Lifecycle
  terminal failed, claim_retirement_eligible true. Status command_completion
  completed with command_publication not_published, first_full_complete false;
  completion means command closure, not successful Full Rebuild. Service idle,
  worker_phase failed. Request/claim absent, all checked staging0, no active
  generation before/after. No DB/query/SQLite validation because no baseline.
- Service job-timing receipt missing following original owner exit; do not use
  replacement Service uptime as original job timing. Claim06:57:57Z -> terminal
  07:03:09Z is312s at whole-second timestamp resolution, not precise monotonic
  click-to-completion or successful publication duration. Worker exact phase clock
  is separately bound. Console remained the two pre-existing project entries.

Frozen evidence: ignored
`.codex-artifacts/task075-stagec-attempt1-20261009/frozen-result.json`, exact
small canonical receipt copies, terminal.json and supervisor-tail.txt;
after-start/progress-60/failure-observation preserve intermediate evidence.
The progress-60 label denotes the first planned progress snapshot; tool/notification
latency means it is not proof of capture exactly60s after click. Monotonic/UTC
snapshot anchors, not label, establish observation times.

Source HEAD f6a33cd21b07490c374be6b73ea42d1a56e2ca11, staging empty; installed
immutable S5 remains operational authority, not dirty working-tree source.
Operator writes complete; ready for authorized one read-only deep Verifier.
Review frozen run bindings/failure/cleanup/measurements and operational contract
contradictions only, not new source audit. Return findings together; no live
mutation, repeat run, capture, build/test or automatic Coder repair.

Completed: single real run failed; frozen evidence and attribution prepared.
Next actor: resdb.verifier.deep (declared Stage D subagent).
Next action: one bounded independent frozen-evidence review; Planner waits, then
persists consolidated verdict/limits and returns User disposition. TASK-075
remains DOING; representative acceptance not closed or passed.

## Stage D Independent Frozen Evidence Review - 2026-10-09

Profile resdb.verifier.deep, gpt-5.6-sol/max, read-only subagent. Parent waited
for completion. Review verdict **PASS** for evidence interpretation; actual run
**Functional FAIL / Performance INCONCLUSIVE / Evidence PARTIAL-WARNING**.
No BLOCKER finding. This review PASS does not make TASK-075 or Full Rebuild PASS.

- Independently checked exact7 receipt copies: byte lengths/hashes match frozen
  manifest; release/command/job/launch and request/claim/handoff/result/timing/
  lifecycle/ack bindings consistent. Failed result candidate generation is not
  active/published generation. Before/after active empty, terminal request/claim
  removed, all3 staging0, lifecycle terminal failed and retirement eligible.
- Independently checked10000000Hz phase sum3050892716ticks; bootstrap88.1973ms,
  manifest64955.1246ms, interrupted candidate240045.5382ms, cleanup0.4115ms;
  validation/publication not entered. Result elapsed305073ms has another boundary,
  neither replaces the other nor adds to nested Service duration.
- Worker peak514453504bytes/490.62109375MiB accepted as dedicated process peak;
  counters133634/0 do not prove files/read volume/throughput. No successful
  publication/query-ready duration;312s claim-to-terminal whole-second interval
  cannot establish <=600s performance PASS or an actual >600s performance FAIL.
- Original Service access-denied/exit1 and stale status are supported; denied
  path/stack missing. Recovered terminal ack/status close the failed command,
  but cannot restore original Service timing or identify exception cause.
- No cancel request/ack, Worker cancellation_requested false. User's Cancel
  unavailable report and no Planner substitution faithfully recorded; cancellation
  feature/deadline enforcement NOT PROVEN. Worker failed before750s itself.
- FOLLOW-UP evidence gaps only: denied path/stack, Service timing, detailed
  candidate route/read/parse/write cost, reliable throughput, combined-memory
  peak, exact click latency; SQLite/query sampling unavailable without publication.
  No automatic repair, extra audit, rerun or capture was requested by review.

Completed: one real attempt and one independent frozen-result review.
Next actor: User/Planner.
Next action: consolidate design/operational disposition for the actual300s limit,
Service access-denied exit and unavailable Cancel, then decide a coherent next
work slice. Need attributable measurements before claiming parsing/writer or
redundant correctness checks are the cost source. No attempt2/run/source repair
authorized. TASK-075 remains DOING; no Git stage/commit/push performed.

## Run Control Design Alignment / TASK-077 Handoff - 2026-10-09

User accepted:300s must cease to be the default Full Rebuild failure gate;
performance target,operational stop budget and terminal cleanup are distinct.
Keep600s product target and TASK-075750s cancellation agreement;750s is not yet
the universal shipping default. Shared phase/recovery budget must not silently
reintroduce another cap or renew elapsed allowance. Current released behavior
remains unchanged until accepted implementation and matching release adoption.

User also accepted one coherent scope covering lifecycle/Cancel truthfulness,
same-job Service recovery,attributable Access denied diagnostics and meaningful
production cost/progress evidence. TASK-077-rebuild-run-control-closure created
PLANNED; Coder/Verifier deep subagent route,not dispatched. Default replacement
stop policy/shared recovery accounting require one design decision before code.
No new TASK-075 operation,source fix,Runtime deployment or Git publication granted.
TASK-075 stays DOING; its failed run/evidence review immutable.

## TASK-077 Runtime Publication / ZT Installation Handoff - 2026-10-09

User authorized continuation after TASK-077 source closure. The supported
publisher ran once against the current source checkout with
`Publish.ps1 -ReleaseId task077-attempt12-r1-20261009`; it completed exit `0`
and produced the immutable local release
`dist/0.3.0-preview.1-task077-attempt12-r1-20261009`.

Publication identity:
- package version: `0.3.0-preview.1`
- package files: `141`
- runtime files: `244`
- `release.json` SHA-256:
  `9ef8b8fcf4a004499e0a1fdcc120f598474a880f75057ca9b4bea466bb2f4f0d`
- runtime manifest SHA-256:
  `75f3091dd7b2b8397b1f5f23ff8714d545329a0bea232f4fdae96937dfb68bb9`

The packaged installer then ran once with `-Activate` for the exact target
`F:\work\ZT\Client`. It installed
`Library/ResDB/runtime/releases/task077-attempt12-r1-20261009/win-x64`, wrote
the matching active-runtime pointer and ownership marker, and retained prior
releases/sidecars. Launcher `-ValidateOnly` returned the new
`UnityResDB.Sidecar.exe` path without an error. The target package manifest and
lock were switched only for `com.rice.unity-resdb` to the new local package;
all unrelated dependencies remain unchanged.

Pre-install read-only checks found no ZT Unity/Service/Worker process; the
previous owner descriptor was `leaseState=stopped`. No resource tree or source
content was read. Full Rebuild, Initialize, readiness, query, resource capture,
and performance gates were not run.

Source checkout remained at HEAD
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11` with empty staging and its existing
dirty state; no commit or push was performed. Next actor: User, who should
normally reopen `F:\work\ZT\Client` and allow Unity to compile the newly
selected package. After the user confirms readiness, Planner performs the
bounded identity/readiness check before any single Full Rebuild start.
## New Runtime Live Prestart Check - 2026-10-10

After User normally reopened ZT, a read-only call through the existing
PuerTS Editor MCP at its registered local endpoint verified exact project
`F:\work\ZT\Client`, Unity `2022.3.47f1`, compiling/updating/playing false,
and actual loaded Package resolved to
`dist/0.3.0-preview.1-task077-attempt12-r1-20261009/package/com.rice.unity-resdb`.
Supervisor reported `Waiting for first full index`, LastError null. This is
an idle prestart state, not evidence of live Service readiness: no target
Service/Worker process was present; the formal index request owns normal launch.
No repeated Initialize or Retry was invoked.

The registered current-session ResDB MCP bridge remains bound to Fixture;
it was not used to claim ZT identity or query readiness. The existing ZT MCP
endpoint was used without changing registration/configuration. Bounded in-memory
logs returned one `type != NULL` Assert with the same text as historical
project evidence and no matching ResDB error; this is not an exhaustive Console
history or a zero-error claim.

Exact-file preparation exited 0, `PASS_PRESTART_NO_RUN`. Formal project ID,
Assets root and `**/AIWork/**` exclusion match settings/config. Runtime pointer
and actual manifest digest match the newly installed release. Index/cancel
request and claim files absent, active generation absent, three staging roots
empty. Available memory `6.93 GiB`, F: output volume free `117.24 GiB` at this
snapshot. Existing unrelated Unity processes were not stopped or treated as
admission failure. No <=600s forecast or performance PASS is claimed.

Evidence: ignored
`.codex-artifacts/task075-stagec-attempt2-20261010/before.json`, produced once
by `prepare-once.ps1`; it records time anchors and bounded control-file hashes.
An earlier configuration-tool search was inadvertently broader than intended,
enumerated project filenames and read generated tool metadata; this is disclosed
as an administrative scope deviation, not a Dataset capture. Subsequent reads
were confined to named tooling/control files; no asset-body parsing/indexing
or resource mutations occurred.

Full Rebuild NOT RUN. Proposed separate grant remains one Stage C attempt plus
Stage D evidence/review chain, User owns Start/Cancel, no retries. UI now requires
an explicit positive stop budget; proposed per-attempt selection `750 seconds`
retains the earlier operational limit while `600 seconds` remains the complete
correct product target. No command has been enqueued or budget field changed.
Next actor: User/Planner, authorize the single run/review chain before Start.

## Stage C Attempt 2 / Single Run Authorization - 2026-10-10

User explicitly authorized the proposed single Full Rebuild plus Stage D
evidence/independent review chain. Scope remains Assets, any-depth AIWork
excluded, large-YAML parsing deferred. Selected immutable release remains
`task077-attempt12-r1-20261009`; previous failed operational evidence is retained.

User enters `750` into Project Control's `Full Rebuild stop budget (seconds)`
field, starts a local stopwatch, clicks `First Full Index` / `Full Rebuild`
once, and reports the action. Target <=600s is separate from the finite stop
budget. If not complete at750s, User clicks supported Cancel once; product
budget expiry may already have requested cancellation and does not itself
prove successful cancellation/cleanup. If Cancel is unavailable, report that
fact; do not retry, Initialize, or start a second command.

Planner collects single snapshots at finite useful checkpoints (approximately
60/300/600s, terminal or750s), without a polling loop. Observation labels do
not prove exact timing; use recorded UTC/monotonic anchors and actual job timing.
Stable terminal evidence is independently reviewed; functional, performance,
and evidence results remain separate. Original reason, same-job recovery,
Service diagnostics, Worker progress/operation units and memory evidence are
retained. No new capture, broad resource scan, full regression or automatic
repair is authorized. New-run allowance is not consumed until actual Start.

## Stage C Attempt 2 Started / Bound Progress - 2026-10-10

User reported the unique Start click. Request created `2026-10-10T02:06:55Z`,
bound command `90521aa1-222f-4f63-8dc9-b5b1dd9f01ec`, job
`job-90521aa1222f4f638dc9b5b1dd9f01ec`, Worker launch
`0749c848-7462-4b51-9937-2d8abb976372`. Service PID14852 and Worker PID1336
both execute the new `task077-attempt12-r1-20261009` Runtime. The one-run
allowance is consumed; no retry/second command is permitted by this grant.

Claim carries stop_budget_milliseconds750000. Handoff run_budget agrees,
admission `02:06:56Z`, deadline `02:19:26Z` (10:19:26 UTC+8); remaining round
deadline at creation749142ms. Legacy profile literals300000ms still occur in
the snapshot but do not alone prove effective limits; actual run passed300s.
Large-YAML deferral and Assets/AIWork scope remain explicit.

Finite snapshots `after-start`, `progress-60`, `progress-300` were saved.
Their labels are nominal: the last snapshot read ended `02:12:20.3878224Z`,
about324s after admission. Service and Worker agree building_candidate,
processed3583/total133634, original owner still active, no error/result yet.
Worker sampled lifecycle working-set peak518094848bytes (494.09MiB), not
combined job memory peak. Source producer shows progress counts completed
manifest-record loop iterations (including non-indexed records); indexed
records await their assigned route, so counters are not source-byte throughput
or a count of bodies fully read. No product performance PASS is established.

## Stage C Attempt 2 Cancelled / Frozen Result - 2026-10-10

User reported Cancel. Canonical index ack is cancelled and Cancel ack completed,
both at02:18:51Z with empty error fields; this is about715s after admission,
before02:19:26Z deadline. Supported live cancellation is observed;750s expiry
and dead-Service cancellation/recovery are NOT PROVEN. No second run occurred.

Final snapshot02:21:02.9424265Z: original Service14852 alive/idle, Worker1336
absent, command completion completed/not_published, active generation empty,
first_full_complete false, LastError empty. Request/claim absent, all3 staging0.
Lifecycle cancelled/terminal, one successful launch/max concurrency1,
claim retirement eligible. Result cancelled/source_epoch_cancelled,
published=false/recovered=false. Result processed19573/133634, identity19574,
fact171338, database_bytes0; no completed/published DB available for integrity
or query acceptance. Identity/processed counters have different boundaries.

Eight canonical receipt copies and frozen-result.json are under ignored
`.codex-artifacts/task075-stagec-attempt2-20261010`. Worker/Service digest
bindings and phase tick sums match. Worker714243.7761ms: bootstrap62.8482ms,
manifest42762.0093ms (5.987%), interrupted candidate671418.6370ms (94.004%),
validation/publication not entered, instrumented terminal_write_cleanup0.2816ms.
Result elapsed714233ms is a distinct boundary. Service714677.4751ms, of which
worker_wait714503.8913ms; do not add nested Worker/Service durations.

Worker peak518094848bytes=494.09375MiB, vs previous490.62109375MiB (~0.71%
higher). Manifest time vs previous64955.1246ms is ~34.17% lower, but different
partial workloads/terminal reasons prevent complete speedup claims. Original
Service remained alive past300s and through Cancel, Service timing now present;
this does not independently close the old Access denied cause. Dominant cost
is candidate build; per-route/read/parse/write/check attribution still absent.
Do not infer redundant correctness validation or memory pressure from this alone.

Disposition pending independent review: Full index acceptance INCOMPLETE /
CANCELLED;600s target NOT MET (still building at actual~682s); cancellation
command/cleanup closure observed. TASK-075 remains DOING, not Full Rebuild PASS.
Snapshot names are nominal: target-600 captured~512s; target-600-actual~682s;
cancel-750 observed before deadline. Earlier immutable-label/invalid-label
orchestration rejections preserved; none started another run. Freeze helper's
console projection displayed null columns; persisted JSON was inspected and
contains actual data. Planner analysis records these limitations explicitly.

No tests/build/SQLite/query/second run/capture/release/source repair performed;
no stage/commit/push. Prior failures remain immutable. Next actor: independent
resdb.verifier.deep, read-only frozen operational evidence/interpretation only;
parent waits, then returns measured-cost design decision to User/Planner.

## Stage D Attempt 2 Independent Frozen Evidence Review - 2026-10-10

Profile resdb.verifier.deep, gpt-5.6-sol/max, read-only subagent. Parent waited
until completion. Verdict PASS for frozen evidence integrity and Planner
interpretation only; no BLOCKER or new FOLLOW-UP finding. This is not Full
Rebuild/TASK-075 or performance PASS. Functional INCOMPLETE / CANCELLED,
<=600s NOT MET. Actual late checkpoint682.529s still building_candidate;
nominal target-600 checkpoint512.338s is not target timing proof.

Independent review verified all8 receipt byte lengths/SHA-256, exact command/
job/launch and handoff/result/timing/lifecycle/index ack bindings, and actual
local release/Runtime manifest digests. Worker7142437761ticks and Service
7146774751ticks sum exactly at10000000Hz; nested durations cannot be added.
Supported live cancellation/terminal cleanup observed: request/claim absent,
3staging0, Service14852 alive/idle, Worker1336 absent, active before/after empty.
Ack715s after admission and35s before deadline;750s expiry and dead-Service
recovery cancellation NOT PROVEN. User reports unique physical Start/Cancel;
telemetry independently corroborates one successful Worker launch and the
current cancel ack, not every possible physical UI click.

Result19573/133634=14.6467% completed manifest records, no complete published
DB. Candidate671418.637ms/94.004% identifies largest measured stage but not
route/read/parse/write/check bottleneck. Worker494.09375MiB sampled/process
peak is not simultaneous combined memory peak or memory contention proof.
Instrumented terminal_write_cleanup0.2816ms does not cover all cleanup work.
Manifest comparison -34.1668% and Worker peak +0.7078% vs Attempt1 accepted;
different partial workloads/terminal reasons prevent whole-run acceleration,
completion extrapolation or old Access denied root-cause closure claims.

NOT RUN: tests/build, Unity/MCP, second Full Rebuild, SQLite/integrity/query,
source-wide audit, capture, repair, release, Git stage/commit/push. Verifier
changed no source/card/evidence and is stopped. Prior failed results retained.
Completed: one authorized real run and independent frozen-result review.
Next actor: User/Planner. Next action: align one coherent production candidate
cost/design slice; TASK-075 remains DOING. No further run/repair authorized.

## Stage C Attempt 3 / TASK-079 Runtime - 2026-10-10

User authorized one real ZT run against the installed TASK-079 Attempt 7 local
release. Scope remained `Assets`, with any-depth `**/AIWork/**` excluded and
large-YAML parsing deferred. User performed the single Full Rebuild start and
the supported Cancel action; no Retry, Initialize, second Full Rebuild, queue
reset, process termination, resource-tree scan, or Git operation was used.

Bound run identity:
- command: `full_rebuild_v2`
- command id: `6c993eff-50d6-427e-9095-5ad3dbad67d3`
- job id: `job-6c993eff50d6427e90955ad3dbad67d3`
- Worker launch: `bd7ae4dd-da44-4dc8-b6cc-3d9960f701a0`
- installed Runtime: `task079-attempt7-r1-20261010/win-x64`
- package/config/project binding remained consistent with the prestart check

Canonical terminal evidence:
- lifecycle: `terminal_state=cancelled`, `is_terminal=true`,
  `claim_retirement_eligible=true`, `successful_launch_count=1`,
  `maximum_concurrent_workers=1`, `duplicate_launch_rejected=false`
- result: `outcome=cancelled`, `reason=stop_budget_expired`,
  `published=false`, `recovered=false`, `active_generation_before/after` empty
- editor ack: `disposition=cancelled`, with empty error code/message
- service: idle, `first_full_complete=false`, `command_publication=not_published`,
  `database_bytes=0`, `active_generation` empty, `last_error` empty
- Worker status: `phase=cancelled`, `cancellation_requested=true`; Worker
  process exited before final read; fast-staging, normal staging, and index
  staging each contained zero entries
- no published generation, queryable database, or integrity evidence exists

Measured cost evidence (job/Worker timing is the run-duration authority):
- stop budget: `750000 ms`; result elapsed: `749123 ms`
- processed records: `11219/133634` (`8.395319%`), approximately
  `14.976` processed records/s. This is a manifest-record counter, not files/s,
  bytes/s, or a count of fully parsed source bodies.
- Worker phase timing: manifest baseline `49627.223 ms` (`6.62%`), candidate
  build `699445.050 ms` (`93.37%`), candidate validation/publication not entered,
  Worker total `749150.496 ms`
- result counters: `identity_count=11220`, `fact_count=145138`,
  `database_bytes=0`; these counters have different boundaries
- Worker sampled peak working set: `488.973 MiB`; this is not a combined Unity /
  Service / Worker peak or proof of memory pressure

Timing caveat: the persisted Cancel ack and other control timestamps contain an
inconsistent UTC/local labeling. The evidence proves a completed Cancel ack and
a terminal stop-budget result, but cannot independently establish the exact
ordering of the physical UI click relative to budget expiry. No claim is made
that the run completed because of live cancellation rather than the finite
budget.

Functional verdict: `INCOMPLETE / CANCELLED`; no Full Rebuild PASS.
Performance verdict: target `<=600 s` not met; the run reached the 750 s stop
boundary while still in candidate build. The dominant measured cost is the
candidate-build phase; route/read/parse/write/check attribution is still absent.
Evidence verdict: pending the independent read-only Stage D review below.

Evidence files and hashes:
- result:
  `F:/work/ZT/Client/Library/ResDB/service/external-v1/runtime/worker/fast-control/job-6c993eff50d6427e90955ad3dbad67d3.fast-result.json`
  SHA-256 `8f17ca75ba52fd83701c3a9d8ae99496ee38f913749bdddfd0b57e045a94896b`
- lifecycle SHA-256
  `3c3f0686e9cefe0500054bfe59e2d2b00dc9388af11f7a448f29f2c29f26fcd2`
- job timing SHA-256
  `207f608288be9fc5c73437e9972e8a45a433bf4547a41dfebc4d26b08182095b`
- Worker phase timing SHA-256
  `50fbddecc59d72d8843eab3ff3a748c10c785d0250bdf60ace3dd24f51c8ac45`
- index ack SHA-256
  `c77113e5c13f81aefb770e2c3b2b8c8db292a6ab31d0de3dc8a5a36e3802b155`
- post-start observation:
  `.codex-artifacts/task075-stagec-attempt3-20261010/after-start.json`.
  This is an intermediate observation; its copied ack fields still contained
  the previous Attempt 2 receipt and are not used as Attempt 3 terminal proof.
  The terminal disposition uses only the current result/lifecycle/job-timing/
  phase/index-ack hash chain listed above.

NOT RUN: tests/build, SQLite/integrity/query, another Full Rebuild, resource
capture, source-wide audit, Unity/MCP acceptance, Runtime publication, or Git
stage/commit/push. Prior attempts and evidence remain immutable.

Completed: one authorized real run and bounded terminal evidence capture.
Next actor: `resdb.verifier.deep` for a read-only frozen evidence review.
Next action: review the terminal/result/timing/cleanup bindings; no repair or
new run is implied. TASK-075 remains `DOING`.

## Stage D Attempt 3 Independent Frozen Evidence Review - 2026-10-10

`resdb.verifier.deep` performed a read-only review of the Attempt 3 terminal
evidence. No source, task card, evidence, Unity state, or Git state was
modified by the Verifier.

Verdicts:
- functional: `INCOMPLETE / CANCELLED`; no published index and no Full Rebuild
  acceptance
- performance: `FAIL`; the `<=600 s` product target was not met and the run
  stopped at the 750 s boundary during candidate build
- evidence: `PASS` for the bounded binding/terminal/cleanup evidence, with no
  BLOCKER

The Verifier independently matched command/job/Worker launch, handoff/result,
timing/lifecycle/ack, configuration, project/instance/package, and active
Runtime manifest bindings. It confirmed one Worker launch, no duplicate, a
terminal cancelled lifecycle, `published=false`, empty active generation,
absent request/claim, exited Worker, and zero staging entries. All hashes
recorded in the Attempt 3 section match the current files.

Follow-up findings do not block this evidence disposition:
- persisted control timestamps mix UTC/local labeling, so exact physical
  Cancel-click ordering versus the stop-budget expiry is not independently
  provable;
- route/read/parse/write/check-level attribution is still absent, so the
  candidate-build phase is a measured dominant phase but not a root-cause
  diagnosis.

The Attempt 3 run is therefore closed as a bounded evidence PASS with
functional/performance failure retained. No repair, second run, or Stage B
capture is authorized by this review. TASK-075 remains `DOING`; next actor is
User/Planner to decide the single coherent cost/design slice.

## Stage C Attempt 4 Terminal Evidence - 2026-10-11

User performed the unique Start against TASK-080 Runtime. User subsequently
reported Cancel disabled; the screenshot shows idle, no index request and
`not_published / completed`. No manual Cancel was performed or attributed to
the user. No further command was issued.

Bound command `7c0eabf6-77a6-46aa-bbb4-8a1e5dbb02a0`, job
`job-7c0eabf677a646aabbb48a1e5dbb02a0`, Worker launch
`92aa8187-eed8-4ddc-80aa-4b7f43191f30`.

Single terminal snapshot:
`.codex-artifacts/task080-stagec-attempt4-20261011/terminal.json`, observed
2026-10-11T09:43:48Z. Snapshot contains bounded file copies and SHA-256 hashes;
the observation time is not the run completion time. Current index ack and
lifecycle completed at 09:12:50Z, with one successful Worker launch and terminal
`cancelled`. Result reason `stop_budget_expired`, `published=false`, active
generation before/after empty. Worker 42484 absent; Service 35576 alive/idle;
index/cancel request and claim absent; all three staging directories empty.
The cancel ack dated 2026-10-10 is historical and is not Attempt 4 evidence.

Result SHA-256:
`f26e03c7172794a12eff42d711e37dfb23406f8e62d90c50823b928d771f3813`.
Cost diagnostic SHA-256:
`3d8a07dbe6708a6c65424417154aa9d72baa3cc4bdfdc10e74eef3c05dd54c1d`.
Lifecycle/ack/timing bindings are preserved in the terminal snapshot.

Measured run: result elapsed 749640 ms; Worker total 749.6693971 s; Service job
total 750.3539922 s. Current Service status elapsed is process uptime, not the
job timing authority. Manifest baseline 56.6685512 s; incomplete candidate
build 692.9335830 s. Candidate validation/publication not entered.
Processed 11018/133634 manifest records (not a count of completely read files).
Result Worker peak working set 517349376 bytes; no simultaneous combined
Unity/Service/Worker memory peak or memory-contention conclusion is claimed.

TASK-080 partial diagnostics exists, bound to this result. Candidate elapsed
692.9032008 s; ordinary YAML attempted/completed 9838/9837; identity-only
1181/1181; large/deferred routes 0 in this partial prefix. Selected inclusive
operation totals: parser/provider 266.886371 s; writer 245.070889 s; commit
206.986584 s across 29924 commits; meta read 52.239663 s; source read
26.421804 s; queue wait 14.178473 s; path correctness 0.352967 s.
These overlap/nest and MUST NOT be summed or used as a whole-run time
partition. Batching and terminal overhead remain unmeasured. The partial
workload cannot establish full-run speed or the missing-workload distribution.

Functional: INCOMPLETE/CANCELLED. Performance: <=600s NOT MET. Evidence:
terminal captured, independent read-only review pending. Automatic finite
budget cancellation/cleanup observed; disabled Cancel in the terminal UI is
consistent with completion, not evidence of an ongoing uncancellable Worker.

NOT RUN: second Full Rebuild, Retry/Initialize, queue reset, process
termination, resource-tree scan, tests/build, SQLite/query, source repair,
Git stage/commit/push. Prior evidence preserved. TASK-075 remains DOING.
Next actor: authorized read-only Verifier, then User/Planner for cost analysis.

## Stage D Attempt 4 Independent Frozen Evidence Review - 2026-10-11

`resdb.verifier.deep` completed a read-only review. It made no source, task
card, evidence, Unity, process, or Git changes.

Evidence verdict: `PASS` for frozen command/job/launch binding, terminal
receipt integrity, result/lifecycle/ack/timing/diagnostic digest closure and
cleanup. The terminal snapshot's stable identity and terminal fields match the
current bounded files: one successful Worker launch, terminal `cancelled`,
`stop_budget_expired`, `published=false`, empty active generation, Worker
absent, Service idle, requests/claims absent and all staging empty. The
historical 2026-10-10 cancel ack was not used as Attempt 4 evidence.

Functional verdict: `INCOMPLETE / CANCELLED`. Performance verdict: `FAIL`;
result elapsed `749.640 s` exceeded the `<=600 s` target by `149.640 s`.
Worker timing was `749.6693971 s`; job timing authority was `750.3539922 s`.
Manifest baseline was `56.6685512 s`; incomplete candidate build was
`692.9335830 s` (92.43% of Worker timing); validation and publication were
never entered. Processed `11018/133634` manifest records, or `14.6977`
records/s. This is a manifest-record counter, not files/s, bytes/s, or a count
of fully read files. Worker sampled peak was `517349376` bytes (493.38 MiB),
not a combined Unity/Service/Worker peak or memory-pressure proof.

The partial candidate diagnostics remain useful for attribution but are
inclusive/nested and must not be summed into a whole-run partition:
ordinary YAML `9838` attempted / `9837` completed; identity-only `1181/1181`;
large/deferred routes `0` in the observed prefix; parser/provider
`266.886371 s`; writer `245.070889 s`; commit `206.986584 s` over `29924`
commits; meta read `52.239663 s`; source read `26.421804 s`; queue wait
`14.178473 s`; path correctness `0.352967 s`. Batching and terminal overhead
remain unmeasured, and the partial prefix cannot establish full-run speed or
missing-workload distribution.

Follow-up only: mutable status/heartbeat/owner fields changed after the
terminal snapshot, so their full-file bytes/SHA are not expected to remain
identical. Stable identity, terminal, result, lifecycle, ack, timing and
diagnostic fields remain bound; current Service elapsed is not the job timing
authority. No new run, repair, Stage B capture, SQLite/query, Unity/MCP,
build/test, process termination or Git publication is authorized by this
review. TASK-075 remains `DOING`; next actor is `User/Planner` for the next
single coherent cost/design decision.
