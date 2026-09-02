# Task Card

```yaml
schema: task-v1
task_id: TASK-003
status: TODO
contract_revision: workflow-v1
source_base_sha: 26a28550a866180b396faf3325ec11d397adced2
dispatch_sha: 26a28550a866180b396faf3325ec11d397adced2
active_writer: none
risk: ordinary
objective: Enforce Planner-only ownership of the formal task registry and make initial bootstrap handling auditable for all future tasks.
scope:
  - docs/workflows/development-lifecycle-workflow-v1.md
  - .ai/README.md
  - .ai/tasks/TASK-TEMPLATE.md
  - .ai/reports/coder/RESULT-TEMPLATE.md
  - .ai/reports/verifier/VERIFICATION-TEMPLATE.md
non_goals:
  - changing runtime code, package behavior, or Unity content
  - modifying the historical TASK-002 implementation, reports, or evidence
  - allowing Coder or Verifier writes to the registry, status index, or task-state directories
  - changing TASK-ID syntax or reusing an existing formal id
  - automatic message dispatch, scheduler behavior, or model selection
  - GitProject synchronization or remote actions
  - Unity, external-project, build, runtime, large-resource, or full-regression validation
validation_scope: focused
full_regression_authorized: false
allowed_test_commands:
  - git status --short --branch
  - git diff --check
  - git diff --name-only 26a28550a866180b396faf3325ec11d397adced2
  - rg -n "Planner|Coder|Verifier|registry|bootstrap|ownership|administrative|checkpoint|status index|task-state|BLOCKED" docs/workflows/development-lifecycle-workflow-v1.md .ai
  - rg -n "consumer-specific|machine-local|absolute local path|consumer project" docs/workflows/development-lifecycle-workflow-v1.md .ai
text_read_scope:
  roots:
    - docs/workflows/development-lifecycle-workflow-v1.md
    - .ai/README.md
    - .ai/tasks/TASK-TEMPLATE.md
    - .ai/reports/coder/RESULT-TEMPLATE.md
    - .ai/reports/verifier/VERIFICATION-TEMPLATE.md
    - .ai/task-registry.md
  globs:
    - "*.md"
  max_candidate_files: 12
  max_aggregate_bytes: 120000
  max_matches: 180
  max_output_bytes: 24000
timebox:
  active_minutes: 25-35
  hard_cap_minutes: 45
checkpoint:
  start: Confirm source snapshot, Planner registry bootstrap record, single-writer ownership, protected state, and TASK-002 history before editing.
  midpoint: Confirm the slice remains workflow/template-only and that registry ownership, bootstrap exception, and Verifier admission rules agree.
  late: Run only the declared bounded scans and whitespace/path checks, then return a complete RESULT without moving task state or editing registry/status files.
  expansion_rule: Any runtime change, registry implementation change, historical rewrite, automatic dispatch, or new acceptance matrix requires a new task.
unity_external_boundary:
  unity: not-authorized
  existing_project: none
  external_projects: not-authorized
  network: not-authorized
  process_control: not-authorized
protected_state:
  - Preserve all pre-existing project-local configuration, package, bootstrap, and generated validation evidence changes.
  - Do not stage or alter TASK-002 reports, historical cards, or any protected local state.
acceptance_matrix:
  - criterion: Workflow and README state that only Planner may create, allocate, append, or update the formal task registry.
    evidence: Focused text scan and diff review of the normative workflow documents.
    expected: PASS
  - criterion: The initial registry bootstrap is explicitly documented as a one-time historical exception and is not a precedent for future Coding changes.
    evidence: Planner-owned registry provenance record and matching workflow rule.
    expected: PASS
  - criterion: New task cards and dispatch rules exclude registry, status, and task-state paths from the Coder write boundary.
    evidence: Task template and Coder RESULT boundary wording.
    expected: PASS
  - criterion: A Coder request to change Planner-owned metadata requires a checkpoint, and Verifier admission blocks unauthorized changes.
    evidence: Workflow admission section and Verifier template contract.
    expected: PASS
  - criterion: TASK-002 history, reports, and formal ID uniqueness remain preserved.
    evidence: Bounded diff and registry/path checks.
    expected: PASS
  - criterion: Tracked text remains generic and contains no consumer-specific or machine-local disclosure.
    evidence: Bounded disclosure scan.
    expected: PASS
  - criterion: The Coder returns a complete, source-bound RESULT for this task without modifying Planner-owned metadata.
    evidence: .ai/reports/coder/TASK-003/attempt-<n>/run-<id>.md
    expected: PASS
handoff_requirements:
  - source_base_sha, dispatch_sha, head_sha, and changed-file list
  - non-empty implementation commit, commands, exit codes, and skipped checks
  - validation scope, bounded text-read evidence, scope deviation, and residual risk
  - explicit next_handoff with owner, action, gate, and dispatch status
  - final branch, staging, and protected-state summary
  - explicit statement that Unity, external projects, and automatic validation-project creation were not used
  - Coder Result stored in a new immutable attempt/run path
decision:
  disposition: pending
  normalized_state: none
  reason: none
  decided_by: none
  follow_up_task: none
next_handoff:
  owner: User
  action: Dispatch TASK-003 to Coder after reviewing the frozen task card
  gate: Planner allocation commit is stable, registry row exists, and no other Coding writer is active
  dispatch_status: ready
```

## Dispatch Notes

This is a focused process-contract repair derived from the carried-forward P2
finding in TASK-002. The Planner has already recorded the historical bootstrap
provenance and allocated this new id in the registry. The Coder may update only
the five normative workflow/template files listed in `scope`; it must not touch
`.ai/task-registry.md`, `.ai/status.md`, or any task-state directory.

The TODO card records the current stable snapshot as its provisional
`dispatch_sha`. Before moving the card to `DOING`, the Planner must set
`dispatch_sha` to the actual dispatch snapshot and record the state transition.
After a stable Coder commit and complete RESULT, the Planner will move this card
to `REVIEW`; the Verifier will recheck only this ownership contract and its
nearest admission regression.
```
