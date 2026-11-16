# TASK-208: Consumer freshness retry

## Status

STOPPED / PARTIAL EVIDENCE — 2026-11-06. Parent task: TASK-206. User explicitly authorized a new live attempt after TASK-207 local observer diagnostics passed. TASK-206 remains immutable INCONCLUSIVE; this attempt has a new evidence root and budget. One status call passed; observer target.path_check failed before recovery. No retry, reconnect, recovery, Full or subsequent query occurred.

## Execution Profiles

- Execution mode: subagent
- Coder: none
- Verifier: none
- Reasoning: inherited main session; no implementation role is dispatched.
- Selection reason: operationally bounded continuation using already reviewed driver/observer artifacts.

## Objective

Verify consumer freshness after one explicit recovery and one user Full in the external `ResdbTest_0` project, preserving the prior stopped attempt and distinguishing direct stdio protocol evidence from registered-AI evidence.

## Scope and sequence

- Target: `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`, current Unity 2022.3.62f3, existing candidate runtime and current post-recovery epoch.
- Read-only admission snapshot, one repository-owned observer and one direct stdio bridge connection.
- Call 1 before the new recovery: `resdb_status({})`, expecting the current Base and `baseline_required`.
- User performs one `Re-establish Observation`; canonical recovery receipt must produce one new epoch and `baseline_required`.
- Call 2 before Full: Material GUID `5a91c87dea0c4a638cfdf2cd5fc08b14`, `require_fresh=false`.
- User performs one Full with stop budget 120 seconds.
- Call 3: `resdb_status({})`, requiring same-epoch applied/caught-up freshness.
- Call 4: Animation GUID `69d0a4f6256c41d7be0674095f08d181`, `require_fresh=true`, requiring fresh/caught_up.
- Final 30-second observation, normal child/observer closure.

## Constraints

- New budget: exactly one stdio connection and four calls; no retry, reconnect, second recovery, second Full, Pause/Resume, input/scope/profile changes, or process killing. First anomaly stops and preserves complete evidence.
- The entry is `LIVE_STDIO_PROTOCOL_NOT_REGISTERED_AI`; it is not registered-AI acceptance evidence.
- Preserve old Base, recovery history, prior diagnostics, inputs, scope/profile, installed runtime, worker identity and all TASK-206 artifacts. No reinstall.
- Observer uses TASK-207 diagnostics and pinned helpers. Periodic sampling does not prove all transients; parent independently checks process identity, canonical recovery documents, Full fence/prepared/applied chain and database.
- Unity remains open unless a user-led UI operation requires otherwise. This task does not authorize automatic UI interaction.

## Acceptance Criteria

- [ ] Admission and process identities remain exact; no pending controls or current gap diagnostic.
- [ ] Call 1 complete response matches the new baseline gate.
- [ ] Recovery and call 2 complete with the new epoch and unchanged old Base.
- [ ] One Full publishes a new generation with same-epoch prepared/applied chain and caught-up watermarks.
- [ ] Calls 3 and 4 complete with fresh/caught_up proof and exact stored payloads.
- [ ] First anomaly stops, owned processes close, and protected snapshots pass.

## Gate Classification

- Functional hard gates: payload, identity, recovery, Full publication/application, freshness, protected-state or fail-closed violations.
- Evidence warning: direct stdio is not registered AI; sampling and one project do not establish whole-project/performance/release readiness.
- Functional verdict: pending.
- Evidence status: pending.

## Result

Consumer freshness verdict INCONCLUSIVE; evidence PARTIAL. TASK-207 diagnostics identified target.path_check of external-v1/status/project-service.json, cause read_outside_target from Path.resolve().is_relative_to. Exact resolved value was not captured, so Windows path-normalization/replacement behavior is an unconfirmed cause. No product query failure is established.

All44 protected files, old generation, worker request set and OS process starts unchanged at closeout. No pending controls/new recovery. Driver closed bridge normally exit0; observer exit1 and cooperatively cancelled recovery collector exit0 joined. Unity remains open. Complete evidence: `.codex-artifacts/task208-consumer-freshness-retry-20261106/conclusion.md`.

Next actor: User/Planner. Next action: align a local-only canonical-path investigation using generated files. No further live call or unused operation may resume this stopped attempt.

### Post-closeout evidence — 2026-11-06

A later user recovery385aa0d4 was submitted at11:07:07 CST after the original observer STOP and closeout. Supervisor log confirms old Service140504 exited1 on producer.json sharing violation in Recovery.ServiceStep, then new Service124156 started and finalized recovery failed/service_restarted. This is a separate confirmed product process failure; it does not change the original attempted-call count or retroactively resume the acceptance. Current file snapshot sees Service idle, producer observing, old generation selected, empty requests/claims. Exact restart trigger and conflicting handle are unproven. Read-only evidence and diagnosis: `.codex-artifacts/task208-consumer-freshness-retry-20261106/post-stop-service-failure/diagnosis.md`. Prior snapshots and conclusion retained. Next alignment should prioritize the recovery I/O/Service survival boundary as well as the observer path issue; no repair/install/live retry was performed.
