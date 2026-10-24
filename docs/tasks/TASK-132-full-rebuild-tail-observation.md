# TASK-132: Full rebuild tail observation

## Status

AUTHORIZED — 2026-10-20. User explicitly agreed to one publish/install,
human-started Full Rebuild and independent read-only review with an 1800-second
finite stop budget, and confirmed the selected ZT consumer is currently closed.
No execution has started at task preparation.

- Parent task: `TASK-131`; related accepted construction/diagnostics: TASK-129/130.
- Target: the exact previously selected `<zt-client>` consumer. Resolve its local
  binding from TASK-113's accepted operational records; no substitute checkout.
- Current grant includes the serial Coder/Verifier subagent starts and human
  handoffs below. A reopen before installation invalidates the close confirmation.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: one attributable release/install/run lifecycle, sole writer
  followed by stable-result independent read-only review.

## Objective

Observe the current accepted combined source on the real consumer with enough
finite budget to attempt full traversal, candidate validation and publication.
Confirm ordinary Summary routing and remaining validation/hash/publication costs
where existing product receipts expose them. Separate safe operational lifecycle,
complete-index publication, the historical <=600-second goal, and performance
attribution; none implies the others.

TASK-113's 750-second run stopped in parsing_provider at 70,572/133,989 processed,
without reaching candidate validation or publication. Generated TASK-130/131
diagnostics support a structural question, not a real-project speedup. Increasing
the budget to 1800 seconds is an observation allowance, not a completion forecast
or a relaxed <=600-second performance target.

## Scope and sequential handoffs

1. Freeze current complete compilation inputs and Package source before delivery.
   Bind them to accepted TASK-131 attempt2 inputs (385 entries, aggregate SHA256
   `98f5801e9d3ff0db8f8d2ad4f62f803405931d6e08f176410d5486a26b59d28c`)
   and current accepted source. Explain any difference before proceeding; do not
   fix, drop files or assume an unexplained delta is accepted. Preserve unrelated
   dirty/untracked FixtureProject, settings, Codex configuration and all history.
2. Inspect existing guarded Publish/Verify-Distribution/packaged installer support
   and reuse it to produce one unique `dist/<version>-task132-zt-20261020a/`
   Package/Runtime release. No speculative executable probes or mode retries.
   Source/build/package/runtime inventories and hashes must be attributable;
   compare source before/after delivery and terminal capture.
3. Install that same snapshot in the exact closed consumer without a consumer
   rebuild. Back up manifest/lock raw bytes, change only ResDB selection literals
   and installer-owned Runtime/launcher/active pointer. Preserve settings, import
   queue/history, published generations, user resources and older releases.
   Existing ownership/process/operation checks remain; never kill external
   processes or clear state to manufacture admission.
4. Run the installed launcher ValidateOnly. Parent asks the human to open Unity
   and confirm clean compilation and Server ready, without starting an index.
   Human owns reopen, necessary Retry and all Start/Cancel operations. No automated
   Unity/MCP/BatchMode launch, UI control, Initialize or queue reset.
5. Reuse accepted TASK-113 readiness/Observer/terminal capture machinery and its
   local binding/provenance. Administrative copies may adapt task/release/source,
   evidence paths, the 1800-second budget and corresponding observer deadlines;
   do not alter product policy or add per-resource instrumentation. Check all
   derived deadlines consistently before execution. Exactly one attributable
   live Observer must be armed before asking the human to start.
6. Human sets 1800 seconds and clicks First Full Index / Full Rebuild once.
   Budget starts at durable ClaimUtc, not human wait or submission time. Retain
   existing automatic budget cancellation and terminal/cleanup grace. Do not
   extend/rearm/retry after budget stop or failure.
7. Capture terminal raw bytes plus separate administrative reports, command/claim/
   job/Worker identity, actual profile, workload counts/bytes, phase timings,
   candidate/validation/hash/publication diagnostics, CPU/memory and available
   wait metrics. Preserve original errors and sample gaps. Record publication,
   active-generation binding, ack/closure, Worker exit and owned staging cleanup.
8. Freeze complete source/evidence identity manifests after the stable Result,
   with hashes/sizes for all retained artifacts. Record the document snapshot's
   point in time; parent Verdict appends must not be mistaken for source drift.
   Stop Coder writes, then admit one independent read-only Verifier automatically.

## Constraints and non-goals

- No production source optimization, test repair, profile/parallelism/queue/storage/
  transaction/memory/large-YAML tuning or generated suite rerun. Use existing
  accepted source checks and ordinary release/distribution checks only.
- No private Assets/Dataset/resource body inspection by agents, direct consumer
  database SQL, or external-project scan. Authorized product indexing reads only
  its normal configured scope. Administrative receipts/settings/status are allowed.
- No Unity/MCP launch/control/reconfiguration, destructive reset, staging/commit/
  push, remote publication, historical cleanup or AIServer Memory/Wiki query.
- One delivery attempt, one Observer and one human-started run. Stop at first
  executable delivery/admission/source-binding/ownership failure. Retain original
  evidence; no automatic repair/retry/reinstall/new run. If external prerequisites
  fail, return to User without terminating external processes.
- Every SDK entry forces DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false, retaining existing
  guarded environment comparison/restoration and isolated child settings. No
  persistent PATH/User/Machine registration. No unguarded SDK/version probes.
- Release preparation uses a single 600-second executable budget for guarded
  setup/restore/build/verify/install/ValidateOnly. Children inherit the remaining
  absolute deadline. Human waits are excluded. No budget resets or hidden warmups.
- Full Rebuild explicitly permits up to 30 minutes plus existing bounded terminal
  grace; keep parent active through terminal handoffs. It is not subject to a
  separate 10-minute early stop. No silent process termination on observer expiry.

## Observation and interpretation

- Preserve profile and resource corpus. Compare TASK-113 only with disclosed
  source/corpus/order/cache/environment differences; this is cumulative candidate
  validation, not an isolated Summary/hash optimization experiment.
- Report inventory/preparation, Provider/Writer and waits, candidate validation,
  finalization/publication and authoritative end-to-end elapsed separately.
  Nested/concurrent cumulative intervals are not additive wall-time shares.
- Confirm actual Summary mode only from existing attributable receipts, never
  infer runtime mode from source alone. Missing detail/stages are unavailable,
  not measured zero. No supplementary run to fill an evidence gap.
- Only publication plus command closure and active-generation identity establishes
  complete-index success. Progress count/candidate ID alone is insufficient.
- If stopped before the tail, mark unreached stages unknown, index incomplete and
  no publication. Do not extrapolate completion from partial counts/bytes.
- Query-entry total and its scalar database_validation are distinct; query entry
  is not a full Inspect. Preserve the source/inspection trust boundaries.

## Verification and stop rules

- Delivery entry: `pwsh -NoProfile -File
  Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1
  -ReleaseId task132-zt-20261020a`; inspect supported parameters before use.
- Distribution: existing `Verify-Distribution.ps1 -RuntimeRoot
  <release>/runtime/win-x64 -ExpectedVersion <version>`.
- Installation: release-packaged `Tools~/RuntimeInstall/Install-ClientRuntime.ps1
  -ReleaseRoot <release> -ProjectRoot <zt-client> -Activate`.
- Installed launcher: `<zt-client>/Library/ResDB/runtime/Start-UnityResDBMcp.ps1
  -ProjectRoot <zt-client> -ValidateOnly`.
- Human menu: First Full Index / Full Rebuild, 1800 seconds, once after readiness
  and live Observer arming. Exact administrative commands and deadlines are
  recorded from the inspected accepted machinery before use.
- Adjacent suite: none. Do not reopen accepted source tests or run a whole suite.
- Verifier: source/release/install/run identity and terminal safety from stable
  evidence only, without SDK/tests/Unity/resource reads or rerun. Return findings
  once to User; no Coder contact, fixes or expanded audit.

## Acceptance and gate classification

- [ ] Complete source/Package/build/Runtime/release/consumer identities agree;
  protected state is preserved and delivery uses one unique snapshot.
- [ ] Closed admission, human compile/readiness and one live Observer precede
  exactly one attributable 1800-second command/Worker run.
- [ ] Original terminal status, deadline/budget, ack/closure, Worker exit and owned
  cleanup are evidenced without false success or external-process termination.
- [ ] Workload/phase data and available tail diagnostics are retained, with missing
  stages and nested semantics reported honestly.
- [ ] Full index COMPLETE/INCOMPLETE and PUBLISHED/NOT_PUBLISHED, <=600-second
  outcome and performance attribution are reported as distinct outcomes.
- [ ] Stable source/evidence manifests support independent read-only review.

Functional hard gates: source/consumer mismatch, unsafe lifecycle, configuration/
data damage, false success or critical release evidence missing. Operational
budget stop is not itself a production failure; completeness and performance
goals remain explicitly unmet if the run does not publish. Human availability
and closed consumer are external prerequisites.

Functional verdict: NOT_RUN. Evidence status: DEFERRED.

## Result

Preparation only. User authorized the stated scope and 1800-second run and
confirmed ZT closed. No release, installation, Observer or Full Rebuild has been
started by this task at preparation.

## Next

Completed: TASK-132 scope, current authorization and single-run budget frozen.
Next actor: Coder.
Next action: freeze source and perform one bounded delivery attempt; return the
ValidateOnly receipt for the parent's human reopen/readiness handoff.

## Parent recovery record — 2026-10-20

The Coder stream disconnected after the Worker had already reached a terminal
state. The parent did not restart or mutate the command. Existing administrative
receipts were captured once with the task's immutable scripts, Final-State returned
`PASS`, and Freeze-Stable returned a stable snapshot before review.

- Delivery/install/ValidateOnly: PASS in **107.595 seconds**; one 143-file Package
  and 244-file Runtime snapshot, 385 source inputs unchanged, protected state
  preserved. Runtime manifest SHA256:
  `db814becf516f34703d3de1e47cf765b053950c9769b89866d18b4ee4315b5b`.
- Human readiness: Unity opened cleanly and Server ready. One Observer was armed
  and running before the human started the command with a 1800-second budget.
- One command/job/Worker binding completed with all lifecycle digest and budget
  checks true. Worker PID 70960 exited; Observer closure was observed; claims,
  requests and owned staging were retired/empty. No retry, rearm, extension or
  external process termination occurred.
- Full Rebuild terminal result: **failed / not published**, reason
  `unity_yaml_duplicate_key`, route `index_worker/ordinary_yaml`, stage
  `parsing_provider`, logical path
  `Assets/Samples/Cinemachine/2.10.4/Cinemachine Example Scenes/Shared/Materials/Trigger.mat`.
  Processed **130,400 / 133,989** records, elapsed **1,705.654 seconds**,
  fact count 12,433,014, database bytes 0, active generation unchanged.
- The run reached `publishing` in the final observer sample, but the initiating
  failure is the provider parse error above; candidate validation/publication was
  not completed. Historical <=600-second completion was not met.
- Stable snapshot: `.codex-artifacts/task132-zt-20261020a/stable-snapshot.json`,
  SHA256 `703b3db723c451a2bdf0ac411f272cc98e0085de2cbf38c72c3aa64e35f24828`.
  It contains 385 source, 143 Package, 244 Runtime, 252 build and 147 evidence
  records. The stream-loss boundary is preserved as operational provenance.

Functional verdict: **FAIL** for complete Full Rebuild/publication; delivery and
lifecycle safety gates PASS. Evidence status: **COMPLETE / WARNING**: terminal
failure and safe cleanup are attributable, but no performance or complete-index
claim is made.

Completed: one authorized delivery/install/readiness/1800-second Full Rebuild
observation, safely captured after Coder stream loss.
Next actor: independent read-only Verifier.
Next action: review the frozen operational result without rerun or Unity access.

## Independent Verifier Verdict — 2026-10-20

- Operational delivery/lifecycle/evidence gates PASS. Full Rebuild functional
  verdict: **FAIL (incomplete / not published)**. Evidence status: **COMPLETE /
  WARNING**. No BLOCKER, P1 or P2 findings.
- Stable snapshot SHA `703b3db723c451a2bdf0ac411f272cc98e0085de2cbf38c72c3aa64e35f24828`
  matches exactly. Source binding is TASK-131 attempt2 with 385 unchanged inputs
  and digest `98f5801e9d3ff0db8f8d2ad4f62f803405931d6e08f176410d5486a26b59d28c`.
  Release `task132-zt-20261020a`, Package 143/143, Runtime 244/244, Runtime
  manifest `db814becf516f34703d3de1e47cf765b053950c9769b89866d18b4ee4315b5b`,
  and exact consumer `F:\work\ZT\Client` all match.
- Delivery, distribution verification, installation, ValidateOnly, protected
  manifest/lock/settings/runtime pointer and human Server-ready confirmation
  pass. Observer armed/running before one command/job/Worker; all lifecycle,
  digest and deadline checks pass, one launch/max concurrency 1, no retry/rearm/
  extension/control mutation. Worker exited, closure observed, claims/requests and
  owned staging empty. Parent capture retained all receipts after Coder stream
  loss; no missing terminal binding was hidden.
- Terminal outcome is failed/not published after **1,705.654 seconds**, with
  **130,400/133,989** records and 12,433,014 facts. Failure is consistently
  `unity_yaml_duplicate_key`, route `index_worker/ordinary_yaml`, stage
  `parsing_provider`, logical path
  `Assets/Samples/Cinemachine/2.10.4/Cinemachine Example Scenes/Shared/Materials/Trigger.mat`.
  Candidate validation/publication stages were unentered; database bytes are 0
  and no active generation was created. Historical <=600-second target is unmet.
- FOLLOW-UP: triage/fix the duplicate YAML key before another real run; optionally
  improve the current `unclassified_failure` summary and fill two unavailable
  memory observations. These are not automatic repair authorization.

Completed: TASK-132 delivery, one human 1800-second run, terminal capture and
independent read-only review.
Next actor: User/Planner.
Next action: decide whether to inspect the named Trigger.mat source and prepare a
separate bounded repair task before authorizing another Full Rebuild.
