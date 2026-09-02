# Task Card

```yaml
schema: task-v1
task_id: TASK-000
status: TODO
contract_revision: workflow-v1
source_base_sha: <40-hex-sha>
dispatch_sha: <40-hex-sha>
active_writer: none
risk: small
objective: <one independently verifiable outcome>
scope:
  - <approved file, module, or contract boundary>
non_goals:
  - <explicitly excluded behavior or validation>
validation_scope: focused
full_regression_authorized: false
allowed_test_commands:
  - <exact command or command family>
text_read_scope:
  roots:
    - <explicit root>
  globs:
    - <explicit glob>
  max_candidate_files: 0
  max_aggregate_bytes: 0
  max_matches: 0
  max_output_bytes: 0
timebox:
  active_minutes: 20-30
  hard_cap_minutes: 45
checkpoint:
  start: <admission evidence>
  midpoint: <decision point at about 50 percent>
  late: <decision point at about 70 percent>
  expansion_rule: <new task required for scope expansion>
unity_external_boundary:
  unity: not-authorized
  existing_project: none
  external_projects: not-authorized
  network: not-authorized
  process_control: not-authorized
protected_state:
  - <project-local configuration or generated evidence to preserve>
acceptance_matrix:
  - criterion: <criterion>
    evidence: <expected command or artifact>
    expected: PASS
handoff_requirements:
  - source_base_sha, dispatch_sha, and head_sha
  - non-empty commit and changed-file list
  - commands, exit codes, counts, and skipped checks
  - validation scope and source-state binding
  - scope deviation, blocked evidence, and residual risk
  - final branch, staging, and protected-state summary
decision:
  disposition: pending
  normalized_state: none
  reason: none
  decided_by: none
  follow_up_task: none
next_handoff:
  owner: <Planner, Coder, Verifier, or User>
  action: <single next action>
  gate: <required prerequisite or evidence>
  dispatch_status: pending
```

Use one card per task and keep the field names stable. Replace placeholders;
do not add model-selection or dynamic-reasoning fields in workflow v1.

`status` must be one of `TODO`, `DOING`, `REVIEW`, `DONE`, `FAILED`,
`BLOCKED`, or `DEFERRED`. `validation_scope` must be `focused`, `affected`,
or `full`; `full` requires `full_regression_authorized: true` and named
commands. A `PARTIAL` result is recorded in the Coder report while this card
stays in `DOING`. A user `stop` decision is recorded in `decision.disposition`
and normalizes this task to `DEFERRED` with the reason preserved.
Formal task ids are allocated once in `.ai/task-registry.md`; bootstrap and
pre-work labels are not ids. `source_base_sha` identifies implementation
ancestry and `dispatch_sha` identifies the frozen dispatch snapshot. Every
task card must include `next_handoff.owner`, `next_handoff.action`,
`next_handoff.gate`, and `next_handoff.dispatch_status`.

The Planner must validate the registry row, task-card path, id uniqueness, and
the actual dispatch snapshot before moving a card to `DOING`. The Planner is
the only role allowed to create or update `.ai/task-registry.md`,
`.ai/status.md`, or the task-state directories. The Coder write boundary is
limited to the listed `scope` and its own Result report; registry, status-index,
and task-state paths are excluded even when a change would be convenient.
When implementation work appears to need Planner-owned metadata, the Coder
records a checkpoint and returns `PARTIAL` or `BLOCKED` until the Planner
performs an authorized administrative update or creates a new task. The
historical registry bootstrap is documented in the registry as a one-time
exception and must not be copied into a new card or implementation commit.
