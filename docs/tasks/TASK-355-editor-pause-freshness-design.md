# TASK-355: Editor pause, freshness and explicit recovery design

## Status and decision

`DESIGN_RECOMMENDATION_READY / NO_IMPLEMENTATION_OR_FIELD_RUN` — 2026-11-17.

**Recommendation: approve for integration planning**, preserving the existing proof
protocol and two-step explicit Recovery → Full baseline. First validate that existing
path in ZT. A combined, explicitly requested recovery-and-rebuild operation is a later
integration candidate, not an implemented or approved POC. No new dependency is needed.

This document is the requested offline design after
[TASK-354 attribution](TASK-354-zt-heartbeat-gap-attribution.md). It is not permission
to mutate observation epochs, submit a Full, install a build or take desktop control.
No implementation, runtime scaffolding or target operation occurred.

## Problem and evidence baseline

ZT Goods successfully ran a normal Full on installed TASK-319: 41/41 supported
resources, Worker 2180 ms, correct publication/query/closure. Before that claim, Editor
heartbeat-callback entry observations were separated by 7777 ms, exceeding the 5000-ms
validity policy. Freshness became unavailable/observation_gap while stored Base remained
readable. The specific cause of the Editor delay is not known; frequency and normal
interaction cost have not been measured.

Timeout means the online continuity proof was lost; it does **not** prove that a
particular actual callback was lost. Conversely, subsequent liveness does not prove the
missing continuity: Journal Append rejects stale observing state without its specific,
previously admitted mutation window. A fresh proof cannot be rebuilt from sequence
advancement or process liveness alone.

Existing capability is already present, not hypothetical:

- [Project Control](../../Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectWindow.cs)
  displays observation loss, offers Re-establish Observation, explains old Base remains
  readable and no Full is started, and separately offers budgeted Full Rebuild.
- [Observation Recovery](../../Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationRecovery.cs)
  binds explicit request/grant/attempt/result to identities and epochs; successful online
  re-establishment ends at baseline_required, not fresh.
- [Capture](../../Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationCapture.cs)
  returns the Recovery command ID. The current UI does not retain it as a compound flow.
- The query UI offers Require fresh and reports observation state/reason/basis/watermarks.
  The [contract](../contracts/formal-base-observation-and-freshness-v1.md) defines strict
  fresh rejection and permits explicit stored reads when unavailable.

ProjectWindow, Recovery and Capture hashes match installed TASK-319 package source:
`9ed525473b220725e24502ab8457a843fde8d23cc7d843e6ce4770ad12303501`,
`8db256a12188bbb7af2acd161b29ba4c2bcd3fba9956deda6ad36c601a46f1aa`,
`6cc6de817cebed020e7c7e628f6eb24a12f8007c50ea30a37bf6a2a46bfc006c` respectively.
Current Service source remains design context rather than exact TASK-319 source
equivalence, as recorded in TASK-354.

Sources searched: the observation contract's continuity/recovery/query sections;
ProjectWindow recovery and Full controls; Capture RequestRecovery/PollRecovery;
Journal Heartbeat/Append; Recovery's result/consumption logic; current observed-query
service; saved TASK-351/353/354 evidence. No external package candidates were needed.

## Recommended user-visible behavior

Treat stored availability, observation health and query freshness as distinct facts.
The following labels are design wording, not new wire-schema fields or implemented UI.

| Situation | User-visible meaning | Allowed next action |
| --- | --- | --- |
| Gap with valid published Base | Stored snapshot readable; freshness cannot be confirmed | Explicit stored read, or request re-establish observation |
| Recovery pending | Recovery is in progress | Continue explicitly requested stored reads; wait, do not submit another recovery/Full |
| New observation online, baseline_required | Observation re-established; Full baseline needed | Explicitly submit one budgeted Full |
| Full running | Rebuild in progress; old snapshot may still be readable | Show operation progress; no fresh promise |
| Full published, fresh proof absent/pending | New snapshot published; current freshness not established | Read stored with its actual proof state; do not show recovery success as fresh |
| Fresh query succeeds | This query observed the selected generation caught up | Return fresh for this response only; later calls must prove again |
| Gap/identity change/failure during recovery or Full | Recovery goal not achieved; report exact completed portions | Stop, preserve valid publication and evidence; no retry loop |

`require_fresh=true` must reject when fresh proof fails. Never silently resubmit the
same user request with require_fresh=false. A user may choose a separate stored read.
Queries remain read-only: they cannot start Recovery, scans, Full or cleanup. Do not
disable normal stored Full just because the user has not requested fresh recovery.
Service Ready, producer observing, last Recovery success and Full published are not
synonyms for query freshness. A status display should qualify a prior check with its
time/generation rather than promise freshness indefinitely.

## Candidate screening

| Candidate | Purpose and maturity | Environment and distribution | Data and ignore boundary | Integration boundary, advantage and risk |
| --- | --- | --- | --- | --- |
| A: existing two explicit actions | Current shipped baseline; keep protocol | Unity 2022.3.47f1/TASK-319 has both UI paths; current ZT full recovery chain unverified | Existing project Library/ResDB control/journal/runtime and new local evidence only; no new generated path | No new technology; simplest ownership, two user actions; does not reduce repeated gap frequency |
| B: explicit combined Recovery→Full | New orchestration candidate; not implemented | Existing Editor/Service interfaces and distribution pipeline reusable; candidate build/field support not yet proved | Would require versioned durable operation state under owned Library/ResDB paths; schema, retention and target ignore verification not finalized | One clear user intent could remove waiting between two actions; crash/reload/duplicate-submission correctness adds maintenance cost |
| C: longer heartbeat validity | Simple policy edit, unvalidated behavior | Would change Editor and matching Service distribution together | Existing paths, no new dependency | Tolerates a larger blind interval but neither repairs nor explains continuity; one 7.777-s example cannot justify a new lease |
| D: background liveness heartbeat | Familiar technique, insufficient proof here | A timer can run off main thread but does not verify import capture | Extra lifecycle/write coordination and possible release changes | Useful for process liveness only; reject as a substitute for fresh continuity |
| E: explicit bounded pause protocol | New protocol, not implemented | Requires matching Editor/Service and proven clock/identity/ownership behavior | New durable pause/admission/reconciliation evidence and limits needed | Could handle some planned pauses; cannot retroactively admit unknown stalls or reuse the single-resource mutation token for general pauses |
| F: automatic gap clear or repeated recovery/build | No supported safe design selected | Would change query/maintenance authority and lifecycle | New automatic work/backoff/loop state | Reject for this slice; liveness is insufficient and repeated rebuilds can loop when pauses recur |

These are six credible internal choices, including no-new-technology A. No external
tool/package offers the missing callback-continuity proof, so dependency adoption was
not pursued. A is retained; B is approved **for integration planning only**. C/E are
deferred; D is rejected for fresh renewal (not for unrelated liveness use); F is not selected.

## Hard gates for A and B

| Gate | A: existing explicit path | B: proposed combined action |
| --- | --- | --- |
| Target environment | pass for interface availability: installed TASK-319/Unity 2022.3.47f1; full ZT recovery outcome unknown | pass for intended Editor target; actual feature behavior unknown |
| Supported distribution/build | pass: existing release/runtime installer and Verify-Distribution path | pass for repository build route; new build/package validation deferred |
| Scoped generated data | pass: existing owned project Library records; no new flow state | unknown: durable schema/ownership/retention must be designed before POC |
| Ignore/isolation | pass for this offline planning/evidence under ignored .codex-artifacts; existing product path reused | unknown for new target state until exact path and target exclusion are checked |
| Security/privacy/network/credentials | pass: no new dependency, network or credential use; field effects must be explicit | pass for proposed local-only scope; no query-triggered writes permitted |
| Repeatable setup/refresh/removal | pass: existing explicit operations, preserve evidence; recovery does not roll back an epoch | unknown for compound interruption/reload/restart; do not replay on missing outcome |
| Clear integration boundary | pass: current Recovery and Full remain independent | unknown until versioned command/result binding and ownership specified |
| Advantage over baseline | pass as lowest-complexity correctness baseline | plausible fewer manual steps; size/frequency of benefit not measured |

B has unresolved early data/isolation gates; therefore no POC or implementation begins
under this screening. Existing A does not require new infrastructure. Rendering,
shader variants, runtime materials and player-device gates are not applicable to this
Editor-local workflow. No asset migration is proposed. New feature rollback, overhead
and compatibility must be explicit if B proceeds to a later POC.

## Minimum integration plan if B is selected later

The action must explicitly say it will re-establish observation **and execute one full
rebuild**. Keep the original recovery-only and ordinary Full actions available.

1. Persist explicit operation intent bound to project/config/scope/profile, old epochs,
   selected finite budget and a unique operation identity; require idle, conflict-free
   current admission. Define its lifecycle owner and cleanup/retention boundary.
2. Bind exactly the Recovery command created for this intent. Accept only its validated
   baseline_required terminal result with matching new epochs/current binding.
   Historical Last recovery text or a generic observing state cannot advance the flow.
3. Recheck admission and new observation health before Full. Record durable Full intent
   before submission and retain the exact Full command identity. The interface currently
   returns no Full command to a compound flow; specify the required seam explicitly.
4. At most one Full submission. On reload/restart or ambiguous submit outcome, inspect
   the original operation/command evidence; never infer permission to enqueue again from
   an empty fixed slot or missing reply. An unresolved outcome ends as unknown/stopped.
5. Any new gap, failure, cancellation, changed identity/profile/scope, competing work or
   Service identity change stops advancement. Recovery success followed by Full failure
   remains baseline_required/failed recovery goal; published-but-not-fresh stays explicit.
6. Show observation re-established, Base published and query proof as separate results.
   No automatic repeated Recovery/Full, no threshold weakening or silent stored fallback.

Before a POC, resolve the unknown hard gates and specify reload/crash/unknown-result
verification and removal without deleting historical generations. POC scope would be
repository-only isolated state-machine/command-boundary validation first, not immediate
installation into ZT. Its primary pass signal would be durable identity and at-most-once
submission across interruption; a button that merely launches is insufficient.

## Concrete next field envelope: validate existing A

This is a prepared next step, **not started** and outside the consumed TASK-351 one-Full
authorization. It changes observation epochs and builds a new generation, so it must be
explicitly included in the next field instruction. Desktop control remains separately
subject to the user's shared-computer rule; normal manual clicks are sufficient.

- Target ZT through its existing field chat. Freshly verify the exact Unity/project,
  installed distribution/runtime, formal five tools, profile, scope and current state.
  The proposed comparison target is TASK-319/formal_base/v1/Goods; if different, report
  the change rather than silently installing, switching or expanding it.
- If already fresh at admission, report that observation and do not deliberately create
  a gap, restart or run an unnecessary Recovery/Full to simulate one.
- If admission instead shows starting, closing, baseline_required, pending controls or
  another non-gap state, report it and stop this envelope. Do not force that state through
  gap Recovery or infer permission for a different operation sequence.
- If the matching live state is gap and otherwise ready, protect current resources,
  package/config/profile/Runtime, retained generations and evidence. Record original
  producer/queue/session, current Base and pending control state.
- User requests **one** normal Re-establish Observation. Respect the existing 30-second
  recovery protocol; no auto retry/epoch switching. Validate this command's new epochs,
  receipt and baseline_required terminal state before proceeding.
- After new admission, user submits **one** normal Full with a proposed 300-second
  finite safety budget for Goods (confirm suitability from current observations).
  Capture publication, application receipt/watermark, terminal and owned-resource closure.
- Then one formal status and one representative Material `require_fresh=true` read,
  binding the same generation/config and observation/application evidence. Do not claim
  ongoing freshness or follow every page. Capture the first rejection as the final result.
- First error, new gap, identity/coverage/publication/closure problem or ambiguous outcome:
  preserve the exact completed portion and stop. No restart/Recovery retry/second Full,
  scope/profile/package change, new resource, Custom Tool, private control write or repair.
- Success proves one bounded explicit recovery chain and read-time fresh proof. Repeated
  long-pause usability remains unverified. A valid stored Full with fresh rejection is a
  partial recovery outcome, not a reversal of TASK-351's stored baseline success.

## Review and handoff

Two independent read-only reviewers checked UI/capability and continuity/protocol choices.
They agree that recovery exists today, a combined action requires durable orchestration,
and background liveness cannot replace import-continuity proof. No runtime test was
necessary for this screening; no product behavior was changed. Task-card links and
documentation whitespace checks are completed before handoff.
The final narrow review found no material issue; its suggestion to make non-gap
admission outcomes explicit is incorporated in the field envelope above.
