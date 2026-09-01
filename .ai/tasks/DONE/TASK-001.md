# Task Card

```yaml
schema: task-v1
task_id: TASK-001
status: DONE
contract_revision: workflow-v1
base_sha: e4e447ce6c6cc5ce1624a326072ddfdc09f8b26e
active_writer: none
risk: ordinary
objective: Align the workflow User decision summary with the existing DECISION protocol by documenting the stop outcome.
scope:
  - docs/workflows/development-lifecycle-workflow-v1.md
  - focused consistency checks for the adjacent workflow and packet templates
non_goals:
  - runtime code, implementation tests, or package behavior
  - changes to the existing TASK, RESULT, or VERIFICATION semantics beyond the missing stop summary
  - model selection or dynamic reasoning policy
  - Unity, external-project, build, runtime, or large-resource validation
  - changes to MCP or project configuration
  - GitProject synchronization
  - retroactive reclassification of the previous review as a formal handoff
validation_scope: focused
full_regression_authorized: false
allowed_test_commands:
  - git status --short --branch
  - git diff --check
  - rg -n "User decision|DECISION|accept|fix|defer|stop|DEFERRED" docs/workflows/development-lifecycle-workflow-v1.md .ai/README.md .ai/tasks/TASK-TEMPLATE.md .ai/reports/coder/RESULT-TEMPLATE.md .ai/reports/verifier/VERIFICATION-TEMPLATE.md
  - rg -n "consumer-specific|machine-local|absolute local path" docs/workflows/development-lifecycle-workflow-v1.md .ai
text_read_scope:
  roots:
    - docs/workflows/development-lifecycle-workflow-v1.md
    - .ai/README.md
    - .ai/context/README.md
    - .ai/tasks/TASK-TEMPLATE.md
    - .ai/reports/coder/RESULT-TEMPLATE.md
    - .ai/reports/verifier/VERIFICATION-TEMPLATE.md
  globs:
    - "*.md"
  max_candidate_files: 20
  max_aggregate_bytes: 200000
  max_matches: 100
  max_output_bytes: 20000
timebox:
  active_minutes: 20-30
  hard_cap_minutes: 45
checkpoint:
  start: Confirm base SHA, writer ownership, and known protected local state before editing.
  midpoint: Confirm that only the User decision summary is being changed and no scope expansion is needed.
  late: Run the declared focused consistency and whitespace checks, then prepare the complete handoff.
  expansion_rule: Any additional semantic or workflow change requires a new task.
unity_external_boundary:
  unity: not-authorized
  existing_project: none
  external_projects: not-authorized
  network: not-authorized
  process_control: not-authorized
protected_state:
  - Preserve all pre-existing project-local configuration, package, bootstrap, and generated validation evidence changes.
  - Do not stage or alter unrelated local changes or existing immutable verifier reports.
acceptance_matrix:
  - criterion: The User decision summary explicitly includes stop or states that stop normalizes to DEFERRED.
    evidence: Targeted read and consistency scan of the workflow document.
    expected: PASS
  - criterion: The summary and the later DECISION protocol list the same decision choices and preserve the stop reason/history rule.
    evidence: Targeted scan of the workflow and adjacent packet templates.
    expected: PASS
  - criterion: No unrelated workflow semantics or prior finding fixes are changed.
    evidence: Bounded diff review against base_sha.
    expected: PASS
  - criterion: Tracked text remains generic and contains no consumer-specific or machine-local disclosure.
    evidence: Bounded disclosure scan.
    expected: PASS
  - criterion: The Coder returns a formal, source-bound RESULT handoff for this task.
    evidence: .ai/reports/coder/TASK-001/attempt-<n>/run-<id>.md
    expected: PASS
handoff_requirements:
  - base_sha and head_sha
  - non-empty commit and changed-file list
  - commands, exit codes, counts, and skipped checks
  - validation scope and source-state binding
  - scope deviation, blocked evidence, and residual risk
  - final branch, staging, and protected-state summary
  - explicit statement that Unity and external projects were not used
  - Coder Result stored in a new immutable attempt/run path
decision:
  disposition: accept
  normalized_state: DONE
  reason: User accepted the focused Verifier PASS and authorized the next workflow optimization slice.
  decided_by: User
  follow_up_task: none

## Transition Log

- TODO -> REVIEW: Coder Result is complete and bound to implementation commit
  `0b97dc599b93bf6142399a87337b54bb894857ba`; ready for focused Verifier
  recheck. No acceptance decision is implied.
- REVIEW -> DONE: User accepted the focused Verifier PASS; no required checks
  remain for this slice.
```

## Dispatch Notes

This is a focused repair task derived from the remaining P2 in
`TASK-D2D9F5D-WORKFLOW-REVIEW`. The implementation must add the missing `stop`
choice to the User decision summary, or explicitly connect it to the existing
`DEFERRED` normalization rule, without changing the underlying protocol.

The current base commit is the reviewed implementation snapshot. Existing
protected local changes and immutable verifier evidence are known state, not
part of this task. If additional non-protected changes or a moving checkout
are discovered, stop and return `BLOCKED` rather than cleaning or resetting.

The Coder must not mark this task `DONE` or claim verification. After a stable
commit and a complete RESULT handoff, the Planner will move the card to
`REVIEW` and request a targeted Verifier recheck of this finding and its
nearest documentation consistency.
