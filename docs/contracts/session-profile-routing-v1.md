# Session Profile Routing v1

## Purpose

This contract defines the stable Coder and Verifier profiles used to route a task to a pre-created Codex session. Repository rules are versioned here; transient session identities and occupancy remain local runtime state.

## Profile registry

| Profile | Role | Model | Reasoning | Required sessions | Fallback |
| --- | --- | --- | --- | ---: | --- |
| `resdb.coder.standard` | Coder | `gpt-5.6-sol` | `high` | 1 | none |
| `resdb.coder.deep` | Coder | `gpt-5.6-sol` | `max` | 1 | none |
| `resdb.verifier.standard` | Verifier | `gpt-5.6-sol` | `high` | 1 | none |
| `resdb.verifier.deep` | Verifier | `gpt-5.6-sol` | `max` | 1 | none |

All four sessions are expected to be created before they are needed. A created session remains idle until a task is routed to it; creation does not authorize Unity, MCP, test, process, or repository activity.

Profile IDs are stable names and do not contain a product version. This document version defines the registry revision.

## Task declaration

Each task declares both routing choices once:

```markdown
## Execution Profiles

- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Selection reason: bounded single-module change and focused verification
```

Use `none` when a role does not participate. The task does not record model, reasoning, thread ID, host ID, endpoint, lease, or session state; those values are derived from this contract or local runtime binding.

`standard` is the default. Planner selects `deep` when architecture, concurrency, persistence, recovery, cross-module behavior, release safety, conflicting evidence, or repeated failure requires materially deeper reasoning. Coder and Verifier may recommend an escalation but must not silently change profiles or create sessions.

## Runtime binding

The repository must not store `thread_id`, `host_id`, endpoint, occupancy, lease, or `active_task`. A local Planner or Relay/Controller maintains the transient mapping:

```text
profile -> thread_id / host_id / cwd / state / active_task
```

Until a Relay/Controller owns this mapping, the Planner may use the current Codex session registry as the runtime binding. The session title must exactly equal the Profile ID; similar titles are not matches.

At dispatch, Planner performs one lightweight resolution. The mapped session must:

- match the declared Profile and role;
- belong to the current repository project and exact checkout;
- match the registered model and reasoning configuration;
- be available and not leased to another task;
- be the only session mapped to that Profile.

Do not continuously poll or repeat repository preflight after a successful resolution. Both Coder profiles share one exclusive writer boundary for the same checkout and must not modify it concurrently.

## Routing behavior

- Route only to the exact Profile declared by the task.
- Do not silently fall back, change reasoning, select a similarly named session, or create a missing session.
- A busy single-slot Profile stays pending; do not create a duplicate worker.
- When a session finishes or blocks, release its task lease before routing another task.
- A profile change creates a new execution attempt and preserves the earlier result.
- Missing or invalid routing does not trigger a full repository, Unity, MCP, or AIServer inspection.

## Route failure reasons

| Reason | Meaning | Task disposition | Required response |
| --- | --- | --- | --- |
| `profile_session_missing` | No session is bound to the Profile | Keep `TODO` | Notify the user to create and bind the exact session |
| `profile_session_ambiguous` | More than one session matches | Keep `TODO` | Notify the user to resolve the duplicate binding |
| `profile_session_mismatch` | Role, project, checkout, model, or reasoning does not match | Keep `TODO` | Notify the user to correct or replace the binding |
| `profile_session_busy` | The single session is executing another task | Keep `TODO` | Leave pending until that lease is released |
| `profile_session_lost` | A dispatched session became unavailable | Set `BLOCKED` | Preserve current work and notify the user to restore or replace the binding |
| `profile_unavailable` | The registered model or reasoning is unavailable | Keep `TODO` | Notify the user; do not substitute another Profile |

## User notification

Use this exact compact shape when user action is required:

```text
Profile route unavailable
Task: <TASK-ID>
Required profile: <profile-id>
Reason: <stable reason code>
Task status: <TODO | BLOCKED>
Required action: <one concrete user action>
Fallback: none
```

Do not include runtime thread IDs unless the user explicitly requests routing diagnostics.
