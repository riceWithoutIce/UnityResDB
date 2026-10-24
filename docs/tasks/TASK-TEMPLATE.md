# TASK-###: Task title

<!--
Save a new card as TASK-###-short-name.md, then remove this comment.
The task number must be historically unique. The slug uses 2-5 lowercase ASCII
words separated by single hyphens, targets 16-24 characters, and must not exceed
32 characters excluding TASK-###- and .md. Do not rename a dispatched task.
-->

## Status

TODO

- Parent task: `none`

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: Explain the routing Profile choice without assigning it a fixed reasoning level; explain independent-session mode only if selected.

If a separate reasoning setting is needed, disclose its affected role, level and
reason here or in the current handoff before dispatch. Otherwise retain the
inherited default. Profile names do not imply a reasoning override; this
disclosure does not itself add an approval round.

## Objective

Describe the problem and expected result.

<!-- Optimization tasks only: keep a concise hypothesis here, following
docs/workflows/lightweight-development-workflow-v1.md#optimization-strategy-and-tactics--2026-10-17.
Name the overall objective; strategic direction and evidenced constraint;
tactical contribution if applicable; expected affected cost and uncertainties.
Distinguish source facts, measurements, and untested hypotheses. Put bounded
verification and stop conditions in Verification. Remove this comment for
non-optimization tasks; no extra planning document or profiling run is required.
-->

## Scope

- List the modules, directories, or files that may change.

## Constraints

- List compatibility, safety, performance, and protected-state boundaries.
- Only the listed roles and stages are authorized. Coder is the sole writer when it participates. Verifier uses a stable Coder Result, or the declared stable snapshot/evidence for a Verifier-only task, and remains read-only. Unity, private-resource reads, expanded tests, destructive actions, and repository publication or other version-control mutations require explicit authorization.
- Do not query AIServer Memory or Wiki unless the user explicitly requests it for this task.
- Coder and Verifier must not launch Unity, create a Unity project, or start a background Unity validation process.
- If the required Unity MCP connection is unavailable, notify the user; do not attempt to start, reconnect, or reconfigure it.

## Non-goals

- List work explicitly excluded from this task.

## Acceptance Criteria

- [ ] Add an observable completion condition.
- [ ] Add required boundary or failure behavior.
- [ ] Add the focused test or check that must pass.

## Gate Classification

- Functional hard gates: `<incorrect result, state-integrity, fail-closed, or task-scoped test conditions>`
- External prerequisites and scope: `<conditions that block only this operation, if any>`
- Evidence or operational warnings: `<recommended versions, time budget, omitted regression, or other non-functional conditions>`
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact command, test suite, or menu entry: `<required check>`
- Expected duration: `<= 10 minutes`; if exceeded, notify the user and stop the current attempt unless this task explicitly makes elapsed time a release gate.
- Adjacent regression suite: `<none or one named suite>`
- In-scope fix/run budget and stop condition: `<bounded allowance, or explicit first-failure stop>`
- Do not request a full regression by default.

## Result

Coder appends a concise Result with actual execution model/reasoning, changed files, verification, original errors, gate verdicts, and remaining risks. A read-only Verifier returns one consolidated Verdict, also naming its actual model/reasoning, for Planner to append. Disclose an unavailable actual reasoning value rather than assuming one. Preserve earlier attempt results; each report names the next actor, action, and remaining gate. Task creation and handoff do not require a commit, check-in, or other version-control publication.

## Next

- Actor: Coder
- Action: Read this task and begin the authorized implementation. If Verifier participates, a stable pass meeting the listed review-admission checks triggers its handoff automatically in subagent mode; otherwise report completion or a block to User/Planner without expanding scope. For a Verifier-only task, set Actor to Verifier and name its stable review snapshot/evidence here.
