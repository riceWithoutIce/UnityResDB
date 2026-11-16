# Session Profile Routing v1

## Purpose

This contract defines stable Coder and Verifier profiles for both subagent and independent-session dispatch. Repository rules are versioned here; transient agent/session identities and occupancy remain local runtime state.

## Profile registry

| Profile | Role | Model | Reasoning | Fallback |
| --- | --- | --- | --- | --- |
| `resdb.coder.standard` | Coder | `gpt-6.1-sol` | inherit main session at dispatch | none |
| `resdb.coder.deep` | Coder | `gpt-6.1-sol` | inherit main session at dispatch | none |
| `resdb.verifier.standard` | Verifier | `gpt-6.1-sol` | inherit main session at dispatch | none |
| `resdb.verifier.deep` | Verifier | `gpt-6.1-sol` | inherit main session at dispatch | none |

Subagent dispatch does not require these four sessions to exist. Independent-session dispatch requires only the participating Profiles to be pre-created and bound. An idle session has no authorization for Unity, MCP, tests, processes, or repository activity.

Profile IDs are stable names and do not contain a product version. This document version defines the registry revision.

New dispatches must use the registered model and the reasoning resolution below. Earlier tasks and pilots retain their disclosed model/reasoning as historical execution facts; they are not retroactively migrated and do not redefine the current profiles.

## Reasoning resolution — 2026-10-17

- All participating roles default to the owning main Planner session's reasoning level at the time of their dispatch. Profile names, role, complexity and importance do not imply a fixed reasoning level. In particular, `standard` and `deep` no longer map to `medium` and `high`.
- Prefer the dispatch tool's native inheritance when it preserves that main-session setting; omit a reasoning override in that case. If the tool requires an explicit value, use the confirmed main-session value. Do not infer it from a Profile name, silently choose a fallback or claim an unverified level. An intermediate agent's separate override does not redefine the main-session default.
- A separate reasoning setting must be explicitly disclosed before dispatch, naming the affected role, requested level and reason in the task declaration or current handoff. A current explicit User instruction takes precedence. Disclosing an in-scope override does not itself introduce another approval round; existing execution authorization and scope still apply.
- Record the actual model and resolved reasoning level in each execution Result. If the actual level cannot be established, disclose that limitation rather than reporting an assumed value. Unavailable inheritance or an unsupported resolved setting follows the route-unavailable notification below; do not silently change settings or execution mode.
- Resolve each role when it is dispatched. Later main-session changes do not retune running work or rewrite completed attempts. This revision applies to subsequent dispatches; historical disclosures, including TASK-109's actual `high` executions, remain unchanged. It changes reasoning policy only; registered models and other routing/authorization boundaries remain in force.

## Task declaration

Each task records its execution mode and participating routing choices as its
current execution plan:

```markdown
## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: bounded single-module change and focused verification
```

Use `none` when a role does not participate. `subagent` is the default and normal mode for every new task. `session` is an exception and may be selected only when the User explicitly requests cross-session routing, a named independent conversation, or sustained history/observation that cannot be handled by a subagent. Planner must not infer `session` from task importance, duration, cross-day work or repeated manual-operation waits. Complexity selects the Profile, not the mode. Existing dispatched cards without a mode retain their latest explicit handoff; do not automatically reinterpret or migrate them.

The task declares the reasoning policy and any separate setting with its role/level/reason; its Results retain the actual execution model/reasoning. Do not store runtime thread ID, host ID, endpoint, lease or session state in the task; those bindings remain local.

Record the parent task/authorized stage and authorization source alongside the
inherited target, effects and protected state. A card or role declaration does
not grant new effects or create another approval gate. Necessary in-scope role
handoffs and prospective plan adjustments may proceed under that authority;
disclose routing changes before dispatch and preserve executed history. Exact
Profile/model/reasoning, explicit-user session selection, writer ownership and
stable read-only review rules still apply. Do not silently substitute a route.

`standard` is the default routing name. Planner may retain `deep` for architecture, concurrency, persistence, recovery, cross-module behavior, release safety, conflicting evidence or repeated failure. These routing names do not select reasoning strength; both follow the reasoning policy above. Coder and Verifier may recommend a separately disclosed setting, but must not silently change profiles, models, reasoning levels or create sessions.

## Subagent dispatch

- Applicable User authority, including an approved parent stage, covers its in-scope Coder implementation/debugging/self-checks, participating Verifier handoff and automatic narrow repairs/rechecks in `subagent` mode. A task split, new ID, role handoff, necessary direct dependency or ordinary correction does not require renewed approval. Routine compile/fixture/path/pin/output wiring corrections and AI-authored local run/time estimates are not new approval gates; explicit user hard limits remain binding. Follow [workflow responsibility and verification rules](../workflows/lightweight-development-workflow-v1.md#responsibilities-and-trust) and the [authorization envelope](../workflows/lightweight-development-workflow-v1.md#authorization-envelope--2026-11-06). Effects already authorized need no later-stage reapproval; UI assistance and missing decisive information are distinct from new authorization. Scope expansion and Unity/external/publication effects or live attempts outside that envelope remain unauthorized. Each live attempt retains first-anomaly STOP and independent evidence/fresh budget; its closure does not revoke wider stage authority, whose aggregate limits still govern further attempts. Never resume a stopped attempt or infer unlimited retries. Explicit historical counts/budgets and forbidden actions remain binding. The parent starts only covered roles/stages and waits for completion without reviewing a running Coder or duplicating stable-result review.
- Use the registered model and resolve reasoning from the main session unless a separate setting was explicitly disclosed. Select a dispatch mechanism that preserves both; do not override reasoning merely because a Profile is named `standard` or `deep`. Use the task card, applicable repository rules and minimal bounded context.
- When both roles participate, start one Coder as the sole writer, then a separate read-only Verifier only after a stable Result satisfies the task's review-admission checks. A Verifier-only task uses its declared stable snapshot/evidence without inserting a Coder. The parent relays results and appends the returned Verifier report without duplicating review.
- Verifier must not modify implementation, configuration, task cards, or existing evidence, and must not dispatch Coder. Findings return to Planner, which autonomously routes in-scope repair and narrow recheck for an authorized development/fix task. Standalone independent review remains review-only. Required-behavior deferral, risk acceptance, contract changes and unapproved effects return to the user; Verifier never dispatches Coder itself.
- Keep the profile-to-agent handle in the parent's runtime state. No session-title lookup, pre-created pool, persistent Controller, or new repository registry is required.
- Use completion notifications or the provided wait mechanism. Do not interrupt an executing Coder, continuously inspect its work, or start another writer if its completion or ownership is uncertain.
- On agent loss or restart, preserve task/evidence history and establish the last stable result and writer state before an authorized resume. Automatic crash or cross-day recovery is not assumed.

## Independent-session binding

For `session` mode, the repository must not store `thread_id`, `host_id`, endpoint, occupancy, lease, or `active_task`. A local Planner or Relay/Controller maintains the transient mapping:

```text
profile -> thread_id / host_id / cwd / state / active_task
```

Until a Relay/Controller owns this mapping, the Planner may use the current Codex session registry as the runtime binding after the User's explicit cross-session request. The session title must exactly equal the Profile ID; similar titles are not matches.

At dispatch, Planner performs one lightweight resolution. The mapped session must:

- match the declared Profile and role;
- belong to the current repository project and exact checkout;
- match the registered model and reasoning resolved for this dispatch;
- be available and not leased to another task;
- be the only session mapped to that Profile.

Do not continuously poll or repeat repository preflight after a successful resolution. Both Coder profiles share one exclusive writer boundary for the same checkout and must not modify it concurrently.

## Routing behavior

- Route only using the task's declared execution mode and exact Profile.
- Do not silently fall back, change mode or reasoning, select a similarly named session, or create a missing independent session. Notify the user if the chosen capability is unavailable.
- A busy session or unavailable subagent capacity stays pending; do not create a duplicate worker. The exclusive checkout writer rule applies across both modes.
- When a role finishes or blocks, release its runtime occupancy only after it is confirmed stopped. No further repository inspection is required merely to release a finished role.
- An authorized mode or Profile change for already executed work uses a new attempt and preserves the earlier result. Creating the initial task/mode declaration is not a commit point or separate approval round.
- Missing or invalid routing does not trigger a full repository, Unity, MCP, or AIServer inspection.

## Route failure reasons

| Reason | Meaning | Task disposition | Required response |
| --- | --- | --- | --- |
| `subagent_unavailable` | Subagent tools or capacity are unavailable | Preserve status; leave dispatch pending | Notify the user; do not switch mode automatically |
| `subagent_lost` | A dispatched subagent became unavailable | Set `BLOCKED` | Preserve current work and notify the user; do not start a replacement writer blindly |
| `profile_session_missing` | In session mode, no session is bound to the Profile | Preserve status | Notify the user to create and bind the exact session |
| `profile_session_ambiguous` | In session mode, more than one session matches | Preserve status | Notify the user to resolve the duplicate binding |
| `profile_session_mismatch` | In session mode, role, project, checkout, registered model, or resolved reasoning does not match | Preserve status | Notify the user to correct or replace the binding |
| `profile_session_busy` | The independent session is executing another task | Preserve status; leave dispatch pending | Wait until its runtime occupancy is released |
| `profile_session_lost` | A dispatched independent session became unavailable | Set `BLOCKED` | Preserve current work and notify the user to restore or replace the binding |
| `profile_unavailable` | The registered model or resolved reasoning is unavailable in either mode | Preserve status | Notify the user; do not substitute another Profile or reasoning level |

Routing failure before dispatch never resets an existing task or erases its prior results. A lost executing role is blocked until writer ownership and a safe resume are established.

## User notification

Use this exact compact shape when user action is required:

```text
Profile route unavailable
Task: <TASK-ID>
Execution mode: <subagent | session>
Required profile: <profile-id>
Reason: <stable reason code>
Task status: <current task status>
Required action: <one concrete user action>
Fallback: none
```

Do not include runtime agent or thread IDs unless the user explicitly requests routing diagnostics. Missing independent sessions require user creation only in `session` mode; they do not block `subagent` mode.
