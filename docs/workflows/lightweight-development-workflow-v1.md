# Lightweight Development Workflow v1

## Purpose

Use a small Markdown task as the shared contract between Planner, Coder, and Verifier. Keep task startup, repository inspection, handoff, and verification proportional to the change.

## Task contract

- Every development task is written to `docs/tasks/TASK-###-short-name.md`.
- Planner and the user align the objective, scope, constraints, and acceptance criteria before the task is written.
- A written task must be ready for Coder to execute without a second planning or challenge round.
- Every task declares its Coder and Verifier profiles according to [Session Profile Routing v1](../contracts/session-profile-routing-v1.md).
- Task status is stored inside the file. Do not move files between status directories.
- Use `docs/tasks/TASK-TEMPLATE.md` as the task structure.

## Task file naming

- A task card filename uses `TASK-###-<slug>.md`. The three-digit number is the canonical task identity; the slug is only a readable description and is never used for routing or status decisions.
- A task number is unique across current and historical repository task paths. Never reuse a number from a removed, reverted, archived, or earlier task namespace.
- The slug contains 2 to 5 lowercase ASCII words separated by single hyphens and uses only `[a-z0-9-]`. Its recommended length is 16 to 24 characters and its hard maximum is 32 characters, excluding `TASK-###-` and `.md`.
- Name the stable action or object. Do not put consumer-specific names, machine paths, dates, task status, session names, Profile IDs, or incidental implementation detail in the slug.
- Do not rename a task after dispatch. Existing dispatched filenames that predate this rule remain immutable historical exceptions and are not batch-renamed.
- Divide one task internally with stable labels such as `S1`, `S2`, `P1-1`, or `P1-2`. A slice that needs independent ownership, status, dispatch, or acceptance receives a new task number and records `Parent task: TASK-###` in its Status metadata.
- A material objective change creates a new task number; changing the slug must not be used to rewrite task history.

## Session routing

- Planner selects `standard` or `deep` for each participating role before dispatch.
- Planner resolves the declared Profile once and routes only to its exact pre-created session.
- If the required session is missing, ambiguous, mismatched, or unavailable, notify the user using the routing contract format. Do not create a session or choose a fallback automatically.
- A busy Profile remains pending. Both Coder profiles share one exclusive writer boundary for this checkout.
- Session IDs and other runtime binding state are not written to the repository.

## Bounded inspection

- At task start, run only the minimum repository-state check needed for safe work, normally one `git status --short`.
- Do not default to full `git diff`, broad history inspection, full-repository reads, or repeated status checks.
- Read only task files, directly affected implementation files, and necessary direct dependencies.
- Check log or generated-file size before searching or reading it. Prefer bounded matches, head, tail, or selected ranges.
- Preserve declared local-only and generated state. Do not scan, clean, stage, overwrite, or regenerate it unless the task explicitly requires that work.

## AIServer Memory and Wiki boundary

- Do not query AIServer Memory or Wiki as a default task-start, planning, implementation, or verification step.
- Query AIServer Memory or Wiki only when the user explicitly requests it for the current task.
- Treat repository source, the current task card, and current runtime evidence as authoritative. AIServer Memory and Wiki may be stale and must not override them.
- When an explicitly requested query is used, identify potentially stale conclusions and verify drift-prone facts against the current workspace before acting.
- AIServer Memory or Wiki content alone is not acceptance evidence.

## Responsibilities and trust

- Planner defines a development-ready task and intervenes only when scope, direction, acceptance, or a blocking decision must change.
- Coder trusts the written task, implements only its scope, runs the listed focused verification, and reports changed files, results, and remaining risks.
- Verifier trusts the task and Coder result as the starting point. Verification is limited to the acceptance criteria and adjacent regression risk.
- Do not repeat checks already supported by adequate evidence unless the result is stale, contradictory, or relevant to a newly discovered risk.
- Stop for user input only when requirements are materially ambiguous, protected state would be affected, a destructive action is needed, or an external prerequisite is missing.

## Verification budget

- Coder runs only the affected-module build, directly relevant contract tests, and failed tests needed by the task.
- Verifier checks the acceptance criteria and may add at most one adjacent regression suite by default.
- Full-repository tests, all Unity Test Runner suites, complete index rebuilds, performance matrices, large-source reads, and external-project scans are excluded by default.
- The task `Verification` section must name the exact command, test suite, or menu entry. `Run relevant tests` is not sufficient.
- Notify the user before expanding verification across unrelated modules or starting a verification step expected to exceed 10 minutes.
- If a running check unexpectedly exceeds 10 minutes, notify the user and do not start further checks until directed. Do not terminate an external process unless instructed.
- A fix recheck covers the original failure and its adjacent regression only; it does not restart a full review.
- Full regression is allowed only for a release task or when the user explicitly authorizes it.

## Unity boundary

- Coder and Verifier do not launch Unity, create a Unity project, or start Unity, BatchMode, or other Unity validation processes in the background.
- Unity work may use only a project already opened by the user and an already available project-level Unity MCP connection.
- If Unity MCP is unavailable, disconnected, or cannot identify the required project, stop Unity-related work and notify the user.
- Do not start, restart, reconnect, reconfigure, or probe alternative Unity MCP endpoints. Do not fall back to a locally launched Unity validation process.

## Git boundary

- Task creation and status updates are not mandatory commit points.
- Coder does not commit automatically. Coder may recommend a commit, but the user decides whether to perform it.
- When staging is authorized, add only explicit task paths. Do not use broad staging commands that can include unrelated local state.
- Do not push unless the user explicitly requests it.

## Handoff

Every completion or block report ends with:

```text
Completed: <what was completed or why work is blocked>
Next actor: <Planner | Coder | Verifier | User>
Next action: <one concrete action>
```

The normal path is Planner to Coder, Coder to Verifier, and Verifier to Planner. Coder and Verifier may work directly through a focused fix/recheck cycle when the frozen task scope does not change.
