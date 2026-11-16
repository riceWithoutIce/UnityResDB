# TASK-###: Task title

<!--
Save a new card as TASK-###-short-name.md, then remove this comment.
The task number must be historically unique. The slug uses 2-5 lowercase ASCII
words separated by single hyphens, targets 16-24 characters, and must not exceed
32 characters excluding TASK-###- and .md. Do not rename a dispatched task.
-->

## Status

TODO

- Parent task / authorized stage: `<TASK-### / stage, or none>`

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

Describe the problem, expected result and observable completion. Freeze the
objective, acceptance and authorization/protection boundaries; ordinary
implementation and validation plans remain adjustable within them.

<!-- Optimization tasks only: keep a concise hypothesis here, following
docs/workflows/lightweight-development-workflow-v1.md#optimization-strategy-and-tactics--2026-10-17.
Name the overall objective; strategic direction and evidenced constraint;
tactical contribution if applicable; expected affected cost and uncertainties.
Distinguish source facts, measurements, and untested hypotheses. Put bounded
verification and stop conditions in Verification. Remove this comment for
non-optimization tasks; no extra planning document or profiling run is required.
-->

## Scope

- Primary implementation locations: `<modules, directories or files>`
- Protected objects and non-goals: `<state and work excluded from this task>`

Locations identify the expected work, not an automatic approval whitelist.
Include necessary direct dependencies within the same objective/effects
autonomously and disclose them in Result. Explicit user file whitelists remain
binding; do not use this rule for unrelated refactoring.

## Authorization envelope

Use the existing goal/scope and the [workflow authorization rules](../workflows/lightweight-development-workflow-v1.md#authorization-envelope--2026-11-06); no extra approval stage.

- Authorization source: `<user instruction / approved parent stage and applicable decision>`
- Inherited target, permitted effects and protected state: `<existing boundary>`
- Genuinely new effects or decision: `<none, or exact addition requiring user decision before that effect>`
- Autonomous work: implementation, technical decisions, debugging, fixture/path/pin/output corrections, proportionate checks and direct regressions; Planner routes in-scope Verifier findings for narrow repair/recheck.
- Necessary user interaction / decisive missing information: `<already-authorized UI assistance, missing fact, or none; distinguish each from an authorization decision>`
- Escalation: missing decisive information, expanded goal/meaning/guarantees, protected-state changes or important external effects not already covered.
- Live attempts, if applicable: `<inherited authority and aggregate conditions/effects/limits; fresh per-attempt call/time budgets and independent immutable evidence; otherwise none>`

Cards record authority; they do not grant new effects or withdraw existing
authority. Splitting a card, assigning a new card ID, handing off roles or making an
in-scope correction does not itself require renewed approval. Do not add
local-only, single-run or later-reapproval restrictions by default. Preserve
explicit historical user limits; a new card cannot reset them.

## Constraints

- User hard limits: `<exact restriction, source/reason and stop scope: attempt, operation or stage; none if absent>`
- Product correctness / ownership requirements: `<applicable contract, invariant and affected stop scope>`
- Adjustable AI execution plan: `<implementation, participating roles, checks, estimates and sequencing; do not present planning choices as user limits>`
- Coder is the sole writer when it participates. Verifier uses a stable Coder Result, or the declared stable snapshot/evidence for a Verifier-only task, and remains read-only. Apply the envelope for Unity, private-resource reads, expanded tests, destructive actions and repository publication/version-control mutations; do not repeat approval for already covered effects. Standalone independent review remains review-only; risk acceptance, deferral of required behavior and contract changes are user decisions.
- Governing [workflow](../workflows/lightweight-development-workflow-v1.md#unity-boundary) restrictions remain applicable: Coder/Verifier do not launch/create Unity or background Unity validation, or start/reconnect/reconfigure an unavailable Unity MCP connection. Stop that Unity operation and notify the user. Its [AIServer boundary](../workflows/lightweight-development-workflow-v1.md#aiserver-memory-and-wiki-boundary) requires an explicit current-task user request for Memory/Wiki queries; omit them otherwise. These restrictions do not stop unrelated authorized work.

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
- Expected duration/resources: `<adjustable estimate; communicate meaningful delays, not a universal ten-minute approval timer>`
- Adjacent regression suite: `<none or one named suite>`
- Local checks: AI-managed proportional corrections/iterations; preserve failures, do not weaken checks or loop without progress. AI-authored run/time estimates are not approval gates.
- Explicit user hard limits or operational attempt STOP/budgets: `<source/reason and attempt/operation/stage stop scope, if applicable; do not invent local run-count restrictions>`
- Do not request a full regression by default.

## Result

Coder appends a concise Result with actual execution model/reasoning, changed files, verification, original errors, gate verdicts, remaining risks and resource ownership/retirement. A read-only Verifier returns one consolidated Verdict, also naming its actual model/reasoning, for Planner to append. Disclose unavailable actual metadata rather than assuming it. Preserve earlier attempt results. In authorized development/fix tasks, in-scope findings automatically route through Planner for Coder repair and focused read-only recheck; independent review alone does not authorize repair. A live attempt STOP closes that attempt, not a wider stage grant. A further attempt needs existing stage authority, independent evidence and fresh per-attempt budget within aggregate limits; never resume the stopped attempt or infer unlimited retries. Task creation and handoff do not require version-control publication or another approval.

## Next

- Actor: Coder
- Action: Begin or continue the authorized work. A stable Coder pass triggers the participating read-only Verifier automatically in subagent mode. For a Verifier-only task, name its stable snapshot/evidence. Continue unfinished in-scope work autonomously; report completion or an actual block, with the next actor/action and only a genuinely remaining gate. Do not make every Result a request for next-stage approval or add audits after required checks pass.
