# Lightweight Development Workflow v1

## Purpose

Use a small Markdown task as the shared contract between Planner, Coder, and Verifier. Keep task startup, repository inspection, handoff, and verification proportional to the change.

## Task contract

- Every development task is written to `docs/tasks/TASK-###-short-name.md`.
- Planner and the user align the objective, scope, constraints, and acceptance criteria before the task is written.
- A written task must be ready for Coder to execute without a second planning or challenge round.
- Every task declares `Execution mode: subagent | session` and its Coder and Verifier profiles according to [Session Profile Routing v1](../contracts/session-profile-routing-v1.md).
- New tasks default to `subagent`. Already dispatched tasks retain their existing mode and latest explicit authorization; do not migrate them or rewrite historical attempts automatically.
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

## Execution routing

- Use `subagent` for ordinary bounded tasks. Use `session` when cross-day work, repeated manual-operation waits, or sustained independent observation makes a dedicated conversation useful.
- Task importance selects reasoning strength, not execution mode. A critical but bounded task may use a `deep` subagent.
- Planner selects `standard` or `deep` for each participating role once. The same Profile registry applies to both modes; `standard` uses `high` and `deep` uses `max` reasoning.
- In `subagent` mode, the parent Planner starts only the participating roles with the frozen task, minimal context, and the exact registered model/reasoning settings. No pre-created session, session-pool lookup, or separate Relay/Controller is required.
- A single User/Planner authorization for a task covers its Coder stage and the subsequent declared Verifier stage in `subagent` mode. This authorization includes the subagent starts; it does not authorize scope expansion, a new attempt, commit/push, Unity or external operations. When both roles participate, a stable Coder result satisfying the listed review-admission checks triggers a read-only Verifier automatically without another dispatch confirmation. A Verifier-only task uses its declared stable snapshot/evidence directly, without inserting a Coder stage.
- In `session` mode, Planner resolves the declared Profile once and routes only to its exact pre-created session. A missing session requires user creation and binding.
- Both modes share one exclusive writer boundary for this checkout. Do not start Verifier against changing Coder sources; Planner does not review or append instructions while Coder is executing.
- Use completion notifications or the provided wait mechanism instead of repeated progress scans or cross-session polling.
- Unavailable tools, model/reasoning settings, or session bindings require a user notification. Do not silently change mode, reduce reasoning, create a fallback session, or duplicate a running writer.
- Runtime agent/session IDs and occupancy remain local. Task cards, Results, Verdicts, and evidence are the durable history; a separate conversation is not a substitute for them. Do not assume automatic recovery after a crash or across days.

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
- The parent Planner transports subagent results and persists the read-only Verifier's report and task metadata; it does not repeat Coder verification or perform a second code review.
- Verifier returns findings once to User/Planner, without dispatching or interrupting Coder. User decides repair, deferral, or risk acceptance. A repair recheck covers the original finding and immediate regression only.
- Execution-mode approval does not authorize Unity, private or large-resource reads, destructive operations, expanded verification, commit, or push.
- Do not repeat checks already supported by adequate evidence unless the result is stale, contradictory, or relevant to a newly discovered risk.
- Stop for user input only when requirements are materially ambiguous, protected state would be affected, a destructive action is needed, or an external prerequisite is missing.

## Gate classification

- Task admission gates determine whether an authorized task can start: the scope and acceptance contract are frozen, the declared roles are available, writer ownership is unambiguous, and any Unity, private-resource, large-resource, or destructive prerequisite has explicit authorization. A missing admission prerequisite is `PENDING` or `BLOCKED_EXTERNAL_PREREQUISITE`; it is not a product implementation failure.
- Functional hard gates cover product correctness and state integrity: incorrect results, data or publication drift, violated fail-closed behavior, task-scoped test failures, or unauthorized changes within the declared protected boundary. These produce `Functional verdict: FAIL` or `BLOCKED`.
- Evidence and operational conditions are not universal product gates. Unknown recommended dependency versions, an unavailable version-control tool, a first-failure stop, an elapsed-time budget stop, omitted full regression, or a non-critical receipt gap produce `Evidence status: WARNING`, `PARTIAL`, `INCONCLUSIVE`, or `DEFERRED` unless the task explicitly declares the condition as a release criterion.
- External dependencies block only the scoped operation. For example, an unavailable Unity MCP blocks a Unity/MCP acceptance, but does not block unrelated ResDB source or contract work.
- Every completed result records both dimensions when applicable:

```text
Functional verdict: PASS | FAIL | BLOCKED | INCONCLUSIVE
Evidence status: COMPLETE | WARNING | PARTIAL | DEFERRED
```

- A recommended tool or package version is advisory by default. Treat it as a hard gate only when the task explicitly targets compatibility or an observed incompatibility prevents a required user path.

## Verification budget

- Coder runs only the affected-module build, directly relevant contract tests, and failed tests needed by the task.
- Verifier checks the acceptance criteria and may add at most one adjacent regression suite by default.
- Full-repository tests, all Unity Test Runner suites, complete index rebuilds, performance matrices, large-source reads, and external-project scans are excluded by default.
- The task `Verification` section must name the exact command, test suite, or menu entry. `Run relevant tests` is not sufficient.
- Keep a coherent development slice rather than creating a new task or dispatch for every routine compile correction. Any preauthorized in-scope fix/recheck stays within the task's explicit attempt/run budget. A first-failure-stop rule still stops that attempt; never retry indefinitely, expand scope, or rewrite failed evidence automatically.
- Notify the user before expanding verification across unrelated modules or starting a verification step expected to exceed 10 minutes.
- If a running check unexpectedly exceeds 10 minutes, notify the user and do not start further checks until directed. Record the attempt as `PARTIAL` unless the task explicitly defines the elapsed-time target as a release gate. Do not terminate an external process unless instructed.
- A fix recheck covers the original failure and its adjacent regression only; it does not restart a full review.
- Full regression is allowed only for a release task or when the user explicitly authorizes it.

## Repeated-repair design review

- Routine compile corrections, fixture maintenance, and unrelated defects may use bounded in-scope repair attempts. Attempt count alone does not prove a design defect or authorize broader work.
- Pause new repair dispatch when the same user flow or identity/state invariant produces related findings after two focused repairs, or immediately when a finding exposes a contradictory contract, inconsistent cross-component field meaning, or an acceptance fixture that bypasses the required user entry. Do not keep adding allowlist entries or special cases without resolving the governing invariant.
- Coder and Verifier report the observed failures, affected boundaries, and existing evidence without expanding their roles. Verifier remains read-only and does not contact or interrupt Coder. The first-failure stop and immutable attempt history still apply.
- Planner performs a bounded, read-only design review using existing evidence: restate the user goal and end-to-end entry, identify field ownership and valid identity/state combinations, locate the first broken boundary, and distinguish a local implementation omission from a contract or architecture problem. Do not rerun tests, inspect private resources, or start Unity as part of this review.
- Present one consolidated decision to the user: continue a specifically bounded repair under the existing contract, revise the contract and task scope, or defer/accept the risk. No option is selected automatically. A material objective or compatibility change requires an explicit version/migration boundary and a new task; preserve prior Results and Verdicts unchanged.
- After the user decides, resume only the authorized path. A local repair recheck covers the resolved finding and immediate regression; a redesigned contract receives its own frozen acceptance criteria before Coder resumes.

## Unity boundary

- Coder and Verifier do not launch Unity, create a Unity project, or start Unity, BatchMode, or other Unity validation processes in the background.
- Unity work may use only a project already opened by the user and an already available project-level Unity MCP connection.
- If Unity MCP is unavailable, disconnected, or cannot identify the required project, stop Unity-related work and notify the user.
- Do not start, restart, reconnect, reconfigure, or probe alternative Unity MCP endpoints. Do not fall back to a locally launched Unity validation process.

## Change-control boundary

- The workflow is version-control neutral. Git, SVN, or another repository tool is optional and is never a universal task admission or functional acceptance gate.
- Task creation and status updates are not mandatory publication points.
- Coder does not perform repository publication automatically. Coder may recommend a commit, check-in, push, or equivalent operation, but the user decides whether to perform it.
- Do not invoke version-control commands merely to prove a task result. Use task-scoped changed-file disclosure, protected-path checks, or content digests only when the task requires that evidence.
- Any add, stage, commit, check-in, push, branch publication, or equivalent repository mutation requires explicit user authorization and must name the exact tool and path scope when applicable.

## Handoff

Every completion or block report ends with:

```text
Completed: <what was completed or why work is blocked>
Next actor: <Planner | Coder | Verifier | User>
Next action: <one concrete action>
```

The normal logical path is Planner to Coder, Coder to Verifier, and Verifier to User/Planner. In subagent mode, the parent relays these handoffs automatically; an intermediate transport handoff is not another planning or acceptance round.

Coder appends its Result to the task card. A strictly read-only Verifier returns its report for Planner to append; in session mode, Verifier may append only if the task explicitly permits it. Preserve earlier attempt reports and original errors. Every handoff identifies the next role, one action, and any remaining authorization gate.

Coder and Verifier may complete a focused fix/recheck cycle only after the relevant repair is authorized and within its frozen scope and budget. A partial Coder result or Verifier finding returns to User/Planner when a new decision is required; it does not trigger an automatic new attempt. Stop review when the original blocking findings are closed, agreed checks pass, and follow-ups are recorded.
