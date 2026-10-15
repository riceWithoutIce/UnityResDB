# Development UI Cleanup v1

Status: accepted design on 2026-10-15; initial source reviewed and deployed;
observed basic UI path recorded. Noise-reduction revision below is frozen design,
not yet implemented. Formal release UI remains deferred.

Implementation status (2026-10-15, TASK-098): development UI source and the
observation-error repair passed independent read-only source/focused review.
The original FOLLOW-UP is CLOSED; source-stage verdict is PASS / COMPLETE.
Earlier bounded attempts and their compatibility failures remain recorded in
the immutable task Results; they are not relabeled as successful assertions.

Repair status (2026-10-15, TASK-098 authorized continuation): completion now
requires successful relevant control observations; a published index with failed
request/claim observation is shown as terminal convergence unconfirmed. Attempt 4
compiled all 61 current Editor sources using real Unity API references and passed
all 15 focused fixture methods using the official NUnit 3.14 netstandard2.0
framework in an isolated offline runner. Attempts 1-3 remain immutable; independent
narrow repair recheck confirmed PASS / COMPLETE without rerunning checks.
This is source/fixture evidence, not Unity interaction or operational acceptance.

Deployment status (2026-10-15): one existing publisher chain produced combined
TASK-098 UI + accepted TASK-097 Runtime release `task098-ui097-20261015a`.
Existing distribution verification, packaged install/activation into
`F:\work\ZT\Client`, exact ResDB manifest/lock reference switch, complete file
inventories and launcher `-ValidateOnly` passed. Protected settings/administrative
hashes, 7785 pre-existing generated-file metadata records, 14 earlier release
manifests and persistent environment remained unchanged. Independent read-only
deployment review confirmed PASS / COMPLETE for the local install stage.
Human reopen/compilation/readiness,
UI interaction and joint diagnostics remain pending; no Unity or index was started.

Joint live observation (2026-10-15): the user subsequently reopened ZT,
confirmed compilation without errors, observed the new summary/Setup/Query and
clicked Retry Service once; matching lightweight readiness was confirmed. One
separately authorized First Full Index ended CANCELLED / stop_budget_expired at
the 750s budget, with no index publication. Independent terminal evidence review
PASS / WARNING confirms TASK-097 phase capture and normal cancellation convergence;
memory remains PARTIAL. A subsequent human terminal Index screenshot confirms
cancelled/no-baseline, retained phase counters and correctly disabled Cancel.
The 600s target and complete-index acceptance were not achieved. This does not
close all UI interaction scenarios or authorize a second run.

This contract defines a basic cleanup of `Tools/Unity ResDB/Project Control`
for development and bounded real-project testing. A user must be able to find
Service readiness, understand index availability, start an admitted operation,
observe it and request cancellation without searching across several tabs.
Formal release UI remains a separate, deferred work item.

## Authority and scope

This is a presentation addendum to [Unity Window Control v1](unity-window-control-v1.md).
[Project Binding and Admission v2](project-binding-and-admission-v2.md) owns
binding, lightweight Service readiness and recovery;
[Production Project Runtime v1](production-project-runtime-v1.md) owns command
admission, cancellation and terminal convergence. The active Full Rebuild
coverage contract continues to own indexing semantics.

The Window presents existing authoritative observations and submits existing
explicit commands. It does not create a second readiness authority, infer
readiness from a PID, or use MCP connectivity as proof of Service readiness.
Unknown, stale or unavailable observations remain distinguishable from a
confirmed failure and from a successful empty result.

This cleanup does not change identity, schemas, indexing routes, coverage,
publication, import queues, query authority, execution profiles, memory limits,
stop policy or cancellation/recovery rules. It does not automatically initialize,
start indexing, release Pause/Stop, repair registration or retry a failed command.
No new controller, background health subsystem or persistent UI state protocol
is required.

## Information hierarchy

Keep the existing Setup / Index / Status / MCP / Query tabs. A compact shared
summary stays visible regardless of the selected tab. These are separate logical
meanings, not a requirement for four permanent rows or repeated page summaries:

| Item | Required meaning |
| --- | --- |
| Project | Selected project and readable location; reference display does not switch identity. |
| Service | Not ready, starting, ready, failed, or observation unavailable, using existing readiness evidence. |
| Index | No queryable index, available generation, or availability not confirmed. |
| Operation | Idle, admitted/running phase, cancelling, terminal outcome, or recovery pending. |

Show the applicable next action and any blocking reason near the relevant main
action. If that main action is disabled, explain its reason beside it; a tooltip
or another tab is insufficient. Non-current actions may be hidden or folded
instead of showing a disabled button and a permanent explanation for each one.

| Tab | Basic development responsibility |
| --- | --- |
| Setup | Initialization and essential configuration. Put large YAML settings, execution-profile technical details, hashes, epochs and raw IDs in collapsed Advanced/Diagnostics sections. Preserve existing explicit confirmations and admission checks. |
| Index | Main testing page: First Full Index / Full Rebuild, finite stop-budget input, current phase, available progress, elapsed time, remaining stop budget, Cancel, and terminal result/recovery action. |
| Status | Detailed existing state, counters, reasons and diagnostic identity. Do not make this page mandatory to determine readiness or start a normal operation. |
| MCP | Registration/configuration and its own diagnostics. MCP Repair remains separate from Retry Service. Service readiness also appears in the shared summary. |
| Query | Existing query tools and generation availability. Explain why queries cannot run when a baseline is absent or availability is unconfirmed. |

`Retry Service` must be discoverable when Service startup/recovery is relevant,
and keep its existing bounded startup semantics. Hide it from the normal ready
summary; retain applicable diagnostic/recovery access. Initialization may prepare
the lightweight Service but never starts a first index.

## Frozen noise-reduction revision - 2026-10-15

This dated revision supersedes the earlier expectation that every disabled
control and every missing timing field have a permanent explanation on the main
page. It changes presentation, not underlying state meaning or action authority.

| Visibility | Content |
| --- | --- |
| Always visible | Compact project/status summary; on Index, current result/phase, available record progress and the current main action. |
| When applicable | Main-action blocking reason, actual error, needed recovery action and running-job Cancel. |
| Expanded details | Full project path, transport/raw states, identity, technical explanations, unavailable timing fields and history. Status remains the diagnostic destination. |

- Give each fact one primary display location. Do not repeat the same cancelled,
  no-baseline or readiness message in both the shared header and a page summary.
  Each tab otherwise contains information needed for its own function.
- Index is the operation page. Running work exposes Cancel prominently; after
  confirmed terminal convergence, remove the inactive Cancel rather than retain
  its disabled explanation. Pause/Resume and other secondary controls go in
  More actions, subject to unchanged admission and applicable reasons.
- Visibility must preserve the existing unfinished-request/claim cancellation
  route, including missing/stale Service status. Hide Cancel only when no such
  applicable unfinished work exists; readiness alone cannot determine visibility.
- With no baseline, show the first-index main action. Hide/fold Incremental and
  other non-current actions instead of surrounding them with explanatory boxes.
- Display the configured stop budget once in readable seconds. Put raw
  milliseconds, claim details and missing elapsed/deadline explanations in
  expanded details. Show reliable timing when available; do not invent it or
  change the finite budget admission/default policy.
- Supersede transient submission messages with the matching observed operation
  state. A terminal result must not coexist with an obsolete `request queued`
  acknowledgement for that same operation. Preserve actual failure diagnostics
  in details; unrelated operations must not overwrite each other's errors.
- A terminal Index summary states outcome/reason, retained phase records and
  whether an index was published. Show a previous usable baseline only when one
  exists; avoid generic caveats about preserving a nonexistent generation.
- Normal-state explanatory prose belongs in details. Blocking errors remain
  visible when they affect the current flow. This does not authorize suppressing
  uncertainty or presenting a published-but-unclosed operation as complete.

Acceptance of this revision requires the simplified normal/blocked/running/
cancelled/recovery presentations to preserve the existing state and control
boundaries. The recorded ZT cancellation is evidence for the previous layout;
it does not prove this pending revision or authorize another real-project run.

## State vocabulary and feedback

- A ready lightweight Service and an initially `stopped` indexing coordinator
  can coexist. With no baseline or operation, show `Service ready` and
  `尚未开始首次索引`; keep raw coordinator state in diagnostics. Do not present
  this combination as a Service startup failure.
- With confirmed baseline absence, explain `尚无可查询索引，请先完成首次索引`
  instead of showing only `Generation unavailable`. Baseline absence is not
  interchangeable with a failed status read.
- A prior active generation may remain queryable during a rebuild and after
  cancellation/failure. Its availability is independent of the current command
  outcome; do not hide it or imply that the current rebuild published it.
- `Retry requested` acknowledges submission only. Replace it with the observed
  readiness result or explicit failure when available; retain a locatable error
  reason rather than leaving the acknowledgement as the final status.
- Show active-phase text such as `Discovering bounded work...` only while an
  applicable operation is observed. Idle or absent work must not look active.
- Present a readable explanation alongside existing reason codes. Preserve the
  underlying reason for diagnosis; do not replace failures with generic success.

## Progress, budget and terminal result

Use existing bounded status refresh and collected measurements. This task adds
no instrumentation, per-resource logging, new polling frequency or timing charts.
Show counters with their actual unit and phase; do not label records as files
or one phase's percentage as whole-operation completion. If a denominator or
estimate is unavailable, say so rather than manufacturing progress or an ETA.

An explicit positive finite stop budget remains required by existing command
admission. A performance target and a stop deadline are separate concepts:
missing a target does not itself fail or cancel a job. Do not hardcode the
historical 750-second experiment as a new product default in this cleanup.
Default selection and allowed values retain their existing authority.

Before admission, label an entered budget as configured, not running. Once
admitted, show elapsed/remaining time from the existing authoritative command
origin/deadline, including its recovery behavior. Do not restart the countdown
on tab switch, refresh, Service restart or another Editor observation. When
timing cannot be confirmed, retain that limitation in expanded details rather
than a false deadline or several permanent unavailable rows.

Cancel uses existing unfinished-command admission, including the supported case
of absent/stale Service status with a matching unfinished claim. A missing ready
indicator alone must not disable that existing route. Submission shows
`取消请求已提交` / cancelling until a terminal outcome is observed; it is not
proof of completed cancellation. If Cancel is relevant but unavailable, show why;
after confirmed terminal convergence the inactive control may be hidden.

`Full Rebuild 完成` means the index has been published and the command has
completed terminal acknowledgement/receipt/claim convergence. Publication with
unfinished terminal recovery is `索引已生效，任务待恢复`. Budget expiry or manual
cancellation remains cancelled, even if substantial work was processed. Failed
and cancelled results retain their available phase/counters and initiating
reason. A refresh problem must not silently redefine the command outcome.

## Basic acceptance boundary

| Scenario | Required visible result |
| --- | --- |
| Uninitialized project | Initialization action and its prerequisites are discoverable; no implicit first index. |
| Service ready, no baseline, coordinator stopped | Ready and no-index states are distinct; First Full Index admission is explained on Index. |
| Service startup/retry failure | Concrete reason and applicable existing recovery action; no permanent `Retry requested` message. |
| Invalid or absent stop budget | Start is disabled with an adjacent explanation. |
| Running operation | Phase, available counters, elapsed/remaining budget and Cancel are discoverable on Index. |
| Status unavailable | State is explicitly unconfirmed; existing matching-claim Cancel rules are preserved. |
| Cancelled/failed rebuild with a previous generation | Terminal reason and prior index availability are reported separately. |
| Published, terminal recovery unfinished | Index effective/recovery pending, not Full Rebuild complete. |
| Published and terminal convergence complete | Full Rebuild complete and the matching queryable generation are visible. |

Implementation acceptance covers the changed presentation and existing control
actions in proportion to the change. Source/generated evidence and real Unity
interaction evidence must be identified separately. This contract creates no
requirement to rerun a real-project Full Rebuild merely to prove layout; any
operational run keeps its own scope and authorization.

## Deferred TODO: formal release UI

These are planning items for a later formal UI task, not additional acceptance
gates for this development cleanup. Their detailed scope remains to be agreed.

- [ ] Define the release information architecture, terminology and onboarding
  for ordinary users, including the appropriate exposure of development tools.
- [ ] Establish consistent spacing, typography, hierarchy, icons and theme use.
- [ ] Validate resizing, long project paths, scrolling and narrow-window layout.
- [ ] Review keyboard/focus behavior, readable contrast, accessibility and
  localization requirements.
- [ ] Review normal and recovery journeys, confirmation/error copy and diagnostic
  disclosure using actual user feedback from the development interface.
- [ ] Define supported Editor/theme validation and formal release UI acceptance.

No theme framework, settings framework, animation, new query feature or broad
UI architecture redesign is part of the present contract. Formal UI work does
not reopen the underlying indexing/lifecycle contracts by implication.
