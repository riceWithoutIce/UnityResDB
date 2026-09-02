# AI Workflow v1

This directory is the repository-local index for the Planner, Coder, and
Verifier workflow. The normative process remains in
[`docs/workflows/development-lifecycle-workflow-v1.md`](../docs/workflows/development-lifecycle-workflow-v1.md).
This README defines the durable file layout and write boundaries; it does not
replace the normative workflow.

## Directory layout

```text
.ai/
  README.md
  status.md
  context/README.md
  tasks/
    TASK-TEMPLATE.md
    TODO/
    DOING/
    REVIEW/
    DONE/
    FAILED/
    BLOCKED/
    DEFERRED/
  reports/
    coder/
      RESULT-TEMPLATE.md
      <TASK-ID>/attempt-<n>/run-<id>.md
    verifier/
      VERIFICATION-TEMPLATE.md
      <TASK-ID>/attempt-<n>/run-<id>.md
```

Each task card is stored in exactly one state directory and is named
`TASK-ID.md`. The template files and `.gitkeep` files are structure, not task
records. The Planner is the owner of task-card moves and the concise
`.ai/status.md` index.

Coder and Verifier records are grouped by task, attempt, and run. A completed
record is immutable: never overwrite or rename an existing run. A retry,
correction, or new evidence uses a new attempt or run directory. Tracked
reports contain bounded summaries, counts, hashes, and conclusions only;
raw logs and machine-specific temporary evidence stay at their owned local
evidence location and are not copied into tracked files.

## Packet protocol

The four packet names are directional contracts:

- `TASK`: Planner sends a frozen task card to Coder. It includes scope,
  non-goals, validation allowlist, boundaries, protected state, and acceptance
  gates. Once the task enters `DOING`, the contract is frozen.
- `RESULT`: Coder records implementation, focused checks, commit identity,
  source-state binding, and skipped or blocked checks in a Coder report.
- `VERIFICATION`: Verifier records read-only review findings and an acceptance
  matrix against the exact stable commit in a Verifier report.
- `DECISION`: The user decides `accept`, `fix`, `defer`, or `stop`. The Planner
  records the disposition and any newly authorized task; a decision never
  turns missing evidence into a pass.

The report templates define the required fields for `RESULT` and
`VERIFICATION`. A packet is complete only when its task id, attempt, run, and
source SHA are explicit.

Formal task identity is allocated once by the Planner and indexed in
[`task-registry.md`](task-registry.md). Bootstrap, pre-work, admission, and
handoff labels are activity labels, not task ids. A task id is never reused;
corrections and new scope receive a new id.

## Registry ownership

The Planner is the sole writer and administrative owner of
`.ai/task-registry.md`. Only the Planner may create the registry, allocate a
formal id, append an allocation row, or update a row's card path or state. The
Planner performs those changes before dispatch or after an explicit user
decision, and checks uniqueness and card-path consistency as part of admission.

The registry's initial bootstrap is a one-time historical exception. Its
provenance is retained in the registry so that the earlier setup remains
auditable, but it is not permission or precedent for a Coder, Verifier, or any
future implementation commit to create or change registry data. All subsequent
allocations and updates are Planner-owned administrative changes.

Coder and Verifier may read the registry for source and admission evidence but
must not edit it. If implementation work appears to require a registry row,
status-index entry, task-card move, or other Planner-owned metadata change, the
Coder records a checkpoint and waits for a Planner update or a new task. A
Verifier admission check fails closed on an unauthorized metadata change or a
registry/card mismatch; it does not repair or waive the mismatch.

## Source binding and next handoff

The same source fields appear in every packet with one meaning:

- `source_base_sha`: immutable implementation ancestry selected for the task;
- `dispatch_sha`: the Planner's dispatch snapshot containing the frozen card;
- `head_sha`: the Coder's non-empty implementation commit;
- `reviewed_sha`: the Verifier's exact stable commit under review.

Required ancestry is `source_base_sha` ancestor of `dispatch_sha`, and
`dispatch_sha` ancestor of `head_sha`; `reviewed_sha` must equal the reviewed
`head_sha`. A packet cannot substitute current `HEAD` for a missing source
field. Every TASK, RESULT, VERIFICATION, and DECISION stage ends with a
`next_handoff` containing `owner`, `action`, `gate`, and `dispatch_status`.
The field records responsibility and readiness; it never sends an automatic
notification.

## Task states

The state directories are task states, not evidence labels:

`TODO -> DOING -> REVIEW -> DONE`

`FAILED`, `BLOCKED`, and `DEFERRED` are terminal dispositions for the current
task decision. A `stop` decision is recorded as `stop` and normalizes the task
to `DEFERRED`; it is not an acceptance and does not imply that required checks
passed. A `PARTIAL` Coder result is not a directory: the task remains in
`DOING`, and `active_writer` may be `none` while the user decides whether to
resume or close it. A new scope or repair uses a new task id. Reopening a
terminal task requires an explicit user decision and a recorded transition;
history is not deleted.

Evidence and conclusion labels are independent of task states:
`PASS`, `FAIL`, `BLOCKED`, `DEFERRED`, and `NOT RUN`. `FAILED` or `BLOCKED` in
the task tree must not be read as a test result, and a test result must not
move a task without the Planner's recorded transition.

## Write boundaries

| Actor | May write | Must not write |
| --- | --- | --- |
| Planner | `.ai/task-registry.md`, task cards, state-directory moves, `.ai/status.md`, short context indexes, decision summaries, and report-only persistence commits for completed Verifier reports | runtime code, implementation tests, acceptance evidence, or moving-checkout review |
| Coder | approved source/tests/docs for the frozen slice and its own Coder report | `.ai/task-registry.md`, `.ai/status.md`, every task-state directory, unrelated scope, protected local state, Verifier reports, or full regression without authorization |
| Verifier | create one immutable Verifier report in a new task/attempt/run path | source, tests, task implementation, registry/status/task-state metadata, commits, or follow-up instructions to Coder |
| User decision | disposition and authorization for a new task | implicit scope expansion or silent acceptance of missing evidence |

All writers stage only the approved slice. No actor pushes, creates or copies
a Unity validation project automatically, starts Unity, or removes existing
project-local generated evidence under this workflow unless a separately
approved task says so.

Verifier source review remains read-only; creating its own report is the one
allowed evidence-output write. After the Verifier finishes, the Planner may
stage and commit the already-complete report without changing its findings,
evidence, or source references. That administrative commit may include the
corresponding task-state or status-index transition, but no implementation
files. A correction or recheck always uses a new run path.

## Entry and handoff

Before dispatch, the Planner records the task card, registry row, source base
SHA, actual dispatch SHA, writer ownership, protected state, test allowlist,
text-read budgets, and timebox. The Planner is responsible for moving the card
to `DOING`; the Coder does not move it or edit the registry/status index. Coder
returns a stable non-empty commit or an explicit `PARTIAL`/`BLOCKED` handoff.
Verifier starts only after the checkout is stable and the report binds to the
same SHA. The Planner then records the user's `DECISION` and updates the state
directory. See the normative workflow for admission gates, review depth,
evidence classification, and recovery rules.
