# TASK-226: Bounded diagnostic live attempt

## Status and decision

PROPOSED / NOT AUTHORIZED — 2026-11-06. Parent: TASK-225.
This freezes one future attempt. It does not authorize reading the consumer,
starting observers/collector/bridge, Recovery or Full. TASK-222 remains STOP.
User decision covers the entire sequence below; later user clicks are execution
interactions, not additional per-click approval stages.

## Target, protected state and permitted effects

Target only the existing user-created
`G:/RiceProgram/Test/ResdbTest/ResdbTest_0` in Unity 2022.3.62f3.
Use the already installed Formal Base runtime, exact current identity validated
against the frozen TASK-217 tool configuration and installed inventories. No
installation, package/config/profile/scope/asset edit, restart, Retry Service,
Pause/Resume, reset, deletion, second Recovery, second Full, retry or reconnect.
Preserve historical controls/diagnostics, all prior generations and evidence.
Never substitute ZT or retired FixtureProject.

Permitted effects, if authorized: one explicit user Recovery changes the
observation/queue epoch; one user Full changes worker/queue state and selects a
new generation; one owned stdio bridge connection performs the four read calls.
All tooling output stays under the repository. No new registry/environment,
server changes or message sending. The user controls Unity startup/lifetime.

## New attempt and exact tools

Use only `.codex-artifacts/task217-live-tooling-preflight-20261106/live-attempt-226/`
and fresh snapshots at that stable root's `snapshots/task226/`.
This layout is required by the existing tools' root-containment checks, not a
continuation of TASK-222. Refuse occupied attempt/snapshot output. Attempt id:
`task226-attempt-a`; no unused quota is inherited.

TASK-225 `tool-pins.json` binds 35 reviewed inputs, including TASK-224 observer,
TASK-217 driver/parser/collectors/admission helpers and TASK-219 phase-2 repair.
Use TASK-225 `command-templates.json`; all commands are proposals until authority
is given. Fresh staging emits `diagnostic-launch-commands.json`; never execute
the formal-observer entry in the legacy generated `launch-commands.json`.
No automatic process starts occur from staging.

Protocol endpoint is the exact admitted project-local Sidecar
`mcp-bridge --project-root <fresh admitted target>`, one stdio connection.
Only `resdb_status` and `res_get_base` are called. This is direct stdio protocol
evidence, not a registered-AI `mcp__unity_resdb` namespace acceptance.

## Fresh admission and sequence

1. Capture new `reopened`-format admission snapshot without reopening Unity.
   Independently verify current Unity/Service PID, executable/start/parent and
   launch identity, advancing owner/producer heartbeat, package/runtime full
   inventories, scope/profile, old Base, historical controls and empty pending
   controls. The existing narrow tools require an observing empty journal and
   their exact expected identity/old generation/runtime. Any mismatch STOPs;
   do not reset, substitute old snapshots or silently change tool constants.
2. Seal the fresh snapshot hash. Run local `prepare226.py` within 60 seconds of
   capture; record a fresh independent launch-admission receipt after staging.
   Record the plan/start time and exact argv/PIDs. Verify all tool/installed
   pins again before any observer/collector/bridge. Start one TASK-224 diagnostic
   observer and one recovery collector; wait for fresh READY and unchanged
   identities. No old latest/ready file is an admission.
3. Create phase-1 gate using the new admitted snapshot. Start the one driver
   connection. Call 1: `resdb_status` (unavailable/baseline proof for old Base).
   Then arm Recovery in the diagnostic observer and ask the user to click
   Re-establish Observation once. Capture/validate its immutable recovery chain,
   confirm the new epoch and unchanged process identity. No repeated click.
4. Build phase-2 proof with TASK-219 repair from this attempt's phase-1 gate and
   independently captured phase-2 freshness. Verify with the unchanged driver
   gate checker. Call 2: old Material `res_get_base`, require_fresh=false.
5. Freeze the pre-Full worker set, arm Full and ask the user for exactly one
   Full Rebuild at configured stop budget 120 seconds. Capture the attributable
   fence -> prepared -> applied -> lifecycle/result -> generation/manifest/
   publication receipt/coverage chain. Independently check actual identities,
   epochs, source hashes, digests, watermarks, worker result and publication;
   a successful label, snapshot or raw file set is insufficient.
6. Only after that chain is checked, seal phase-3 gate. Call 3: `resdb_status`;
   call 4: Animation `res_get_base`, require_fresh=true. Preserve complete
   responses; exact expected data/freshness must match the pinned gate/template.
   Continue final observation, freeze final preservation snapshot, then close
   the bridge/collector/observer and record exact attributable closure.

Exactly four calls if all prerequisites pass; fewer after a STOP. initialize,
notifications/initialized and tools/list are protocol setup, not tools/call.
Material/Animation GUIDs and full templates are the reviewed TASK-217 frozen
ones, admitted against the fresh actual source/Base; no historical proof is
substituted for new admission.

## Budgets and stop rules

One attempt only. Recovery observation <=60 seconds from its user submission;
Full observation <=180 seconds; each tool call <=30 seconds and all calls
<=120 seconds combined; final observation 30 seconds. User UI waiting is not
proof or permission. Existing collector/driver longer internal wait limits do
not relax these parent-owned operational deadlines. No second bridge/reconnect.

Diagnostic observer permits only native read_shared WinError 2/32 on exact
service-owner.json/project-service.json after containment/reparse validation.
One read per file per polling cycle, no retry/cache substitution. Five-second
per-path deadline includes late successful reads and cross-path delays;
alternating error codes never reset it. Record every gap permanently. Other
errors, identity/heartbeat drift, malformed JSON/response, unexpected control or
worker, missing required chain, timeout or closure failure STOP immediately.
The strict formal observer and producer gap latch remain unchanged.

The existing recovery collector has its own reviewed sampling policy. Its
`sampling_gaps` also excludes overall freshness eligibility; its PASS alone is
not continuity proof. Do not broaden either tool's rules during the attempt.

## Terminal classification and evidence boundary

Keep protocol result, diagnostic terminal and collector gaps separate.
TASK-225 `classify_attempt.py` checks same-attempt paths, source/content pins,
windows, complete protocol/terminal files, generation binding and required
Full-chain file presence. It returns DIAGNOSTIC_ONLY if any diagnostic/collector
gap occurred, otherwise READY_FOR_CHAIN_REVIEW. It never emits freshness PASS.
Missing/stale/mismatched/STOP/incomplete evidence yields STOP. Its manifest is
a local integrity record, not an OS-liveness proof or semantic chain validator.

Parent independently reviews the Full chain and fresh process/preservation
receipts, and records a separate final conclusion. Any gap forbids freshness
PASS even if protocol says PASS; no gap is merely a prerequisite. No closed
evidence chain means no freshness claim. Scope remains two generated smoke
resources, not scale/performance/long-term/production-release acceptance.

## Ownership and closure

Parent owns one observer, collector and bridge invocation plus repository
evidence. Close streams/stdin, request cooperative observer/collector stop and
verify attributable process exits; no broad process kill or external cleanup.
Do not claim closure from a historical PID. On failure preserve first error,
exact remaining object, responsible parent and bounded next action; incomplete
closure prevents success. Existing Unity/Service belong to the user and are
not terminated. Retain task-owned evidence for explicit repository-maintainer
retirement. No new attempt follows automatically after this one stops.

## Execution Result — 2026-11-07

STOP at diagnostic observer startup; freshness NOT_ESTABLISHED. The proposal
above is retained as written. After the concrete TASK-226 scope and TASK-227
workflow discussion, the user's continued instruction to proceed was applied
to this one attempt, not as an unlimited live-stage grant.

- Fresh reopened-format snapshot and sealed local staging succeeded. Independent
  launch admission verified 155 package files, 246 installed runtime files,
  35 tool pins, 63 protected files, unchanged old generation, advancing
  producer/owner heartbeats and current Unity/Service OS identities.
- The diagnostic observer exited 1 on its first tick:
  `duplicate_read_in_cycle:Library/ResDB/control/formal-base-observation-v1/producer-diagnostic-3483ecf6-0a3a-4fac-93e0-b17a694f46c1.json`.
  Its protected-file loop had already read the historical diagnostic that the
  diagnostic loop requested again. The one-native-read-per-cycle guard refused.
- No collector, driver or bridge started; zero tool calls, Recovery submissions,
  Full submissions and target writes. Observer command completion reports exit 1.
  Post-stop closure found zero task-owned processes remaining and no drift in
  the 63 protected files. Existing Unity/Service remain user-owned and running.
- Evidence: `.codex-artifacts/task217-live-tooling-preflight-20261106/live-attempt-226/`
  contains independent-admission.json, attempt-result.json, resource-closure.json
  and live-observer-diagnostic/STOP.json plus complete traceback/raw observations.
  Snapshots and installed inventories are bounded evidence, not proof of all
  transient behavior. Earlier task history and source pins remain unchanged.

Functional verdict: INCONCLUSIVE for live product acceptance; local observer
defect identified. Evidence status: COMPLETE for this stopped startup attempt,
not a freshness PASS. No retry or reconnection.

Completed: stopped attempt sealed and owned observer closed.
Next actor: Coder, then read-only Verifier under the existing local repair grant.
Next action: TASK-228 fixes local overlapping observer read roles in a derived
candidate with focused synthetic checks; it does not resume this live attempt.
