# Task Card

```yaml
schema: task-v1
task_id: TASK-004
status: TODO
contract_revision: workflow-v1
source_base_sha: eaedeedc6db14cdfd1aa5d3c4b18724bdf92268e
dispatch_sha: eaedeedc6db14cdfd1aa5d3c4b18724bdf92268e
active_writer: none
risk: ordinary
objective: Require explicit human authorization before any session executes a Git commit, while preserving the stable Coder-to-Verifier source binding.
scope:
  - docs/workflows/development-lifecycle-workflow-v1.md
  - .ai/README.md
  - .ai/tasks/TASK-TEMPLATE.md
  - .ai/reports/coder/RESULT-TEMPLATE.md
  - .ai/reports/verifier/VERIFICATION-TEMPLATE.md
non_goals:
  - changing runtime code, package behavior, or Unity content
  - changing Registry ownership, task-id syntax, or TASK-003 history
  - executing, staging, pushing, or otherwise performing a Git commit as part of the implementation slice
  - allowing an uncommitted Coder result to enter REVIEW or Verifier acceptance
  - automatic dispatch, scheduler behavior, or model selection
  - GitProject synchronization or remote actions
  - Unity, external-project, build, runtime, large-resource, or full-regression validation
validation_scope: focused
full_regression_authorized: false
allowed_test_commands:
  - git status --short --branch
  - git diff --check
  - git diff --name-only eaedeedc6db14cdfd1aa5d3c4b18724bdf92268e
  - rg -n "commit|authorization|human|manual|AWAITING_COMMIT_AUTHORIZATION|head_sha|reviewed_sha|stable" docs/workflows/development-lifecycle-workflow-v1.md .ai
  - rg -n "consumer-specific|machine-local|absolute local path|consumer project" docs/workflows/development-lifecycle-workflow-v1.md .ai
text_read_scope:
  roots:
    - docs/workflows/development-lifecycle-workflow-v1.md
    - .ai/README.md
    - .ai/tasks/TASK-TEMPLATE.md
    - .ai/reports/coder/RESULT-TEMPLATE.md
    - .ai/reports/verifier/VERIFICATION-TEMPLATE.md
    - .ai/tasks/TODO/TASK-003.md
    - .ai/task-registry.md
  globs:
    - "*.md"
  max_candidate_files: 12
  max_aggregate_bytes: 120000
  max_matches: 220
  max_output_bytes: 26000
timebox:
  active_minutes: 20-30
  hard_cap_minutes: 45
checkpoint:
  start: Confirm the current source snapshot, existing protected state, TASK-003 pending state, and the old automatic-commit wording before editing.
  midpoint: Confirm that the proposal-only Coder handoff, explicit authorization, and post-authorization stable commit states are unambiguous and do not weaken Verifier admission.
  late: Run only the declared bounded scans and whitespace/path checks; do not stage or commit implementation files.
  expansion_rule: Any runtime change, task-state rewrite, new packet family, remote action, or additional validation matrix requires a new task.
unity_external_boundary:
  unity: not-authorized
  existing_project: none
  external_projects: not-authorized
  network: not-authorized
  process_control: not-authorized
protected_state:
  - Preserve all pre-existing project-local configuration, package, bootstrap, and generated validation evidence changes.
  - Do not stage or alter TASK-002 reports, historical cards, TASK-003, or any other protected local state.
acceptance_matrix:
  - criterion: The normative workflow states that no session may execute a Git commit without explicit human authorization for that specific commit.
    evidence: Focused diff and text scan of the normative workflow and role boundaries.
    expected: PASS
  - criterion: Coder may finish implementation and checks with an AWAITING_COMMIT_AUTHORIZATION result that contains a commit proposal but no commit or head SHA.
    evidence: Coder RESULT template and TASK/RESULT contract wording.
    expected: PASS
  - criterion: A generic dispatch, continue message, next_handoff, or task state cannot be treated as commit authorization; the authorization and execution actor are recorded after confirmation.
    evidence: Workflow, README, and packet-template consistency scan.
    expected: PASS
  - criterion: Only a post-authorization non-empty commit may move a task from DOING to REVIEW and admit Verifier review.
    evidence: State-transition and Verifier admission wording.
    expected: PASS
  - criterion: Planner administrative/report persistence commits retain their write boundary but also require explicit user authorization; Verifier remains non-committing.
    evidence: Role table and persistence-sequence wording.
    expected: PASS
  - criterion: Existing TASK-003, TASK-002 history, registry identity, and protected local state remain unchanged by the Coder slice.
    evidence: Bounded changed-path and history checks.
    expected: PASS
  - criterion: Tracked text remains generic and contains no consumer-specific or machine-local disclosure.
    evidence: Bounded disclosure scan.
    expected: PASS
  - criterion: The Coder returns a source-bound RESULT for both the proposal-only pause and the authorized-commit continuation without modifying Planner-owned metadata.
    evidence: New immutable Coder attempt/run report(s).
    expected: PASS
handoff_requirements:
  - source_base_sha, dispatch_sha, and result status in every Coder report
  - commit proposal subject and complete proposed path list before authorization
  - explicit authorization state and execution actor; head_sha and commit only after a non-empty authorized commit exists
  - commands, exit codes, validation scope, bounded text-read evidence, and skipped checks
  - explicit next_handoff with owner, action, gate, and dispatch status
  - final branch, staging, and protected-state summary
  - explicit statement that Unity, external projects, and automatic validation-project creation were not used
  - each Coder report stored in a new immutable attempt/run path
decision:
  disposition: pending
  normalized_state: none
  reason: none
  decided_by: none
  follow_up_task: none
next_handoff:
  owner: User
  action: Review the frozen commit-authorization contract and manually dispatch TASK-004 to Coder after the allocation record is committed.
  gate: TASK-004 registry row and card are stable, no other Coding writer is active, and the user explicitly authorizes the dispatch.
  dispatch_status: pending
```

## Dispatch Notes

This task is a process-contract change prompted by the automatic Coder commit
behavior. It must be completed before dispatching implementation work that
relies on the revised commit protocol, including the pending Registry task.
The Coder may update only the five normative workflow/template files listed in
`scope`. On its first pass it may prepare a proposal and focused evidence, but
it must not run `git add` or `git commit`. A later commit continuation is
allowed only after an explicit user confirmation and must produce a new
source-bound RESULT run with the non-empty commit SHA.

The Planner has prepared this card and registry row in the working tree. The
allocation remains pending until the user authorizes the corresponding
administrative commit; no automatic commit or dispatch is performed.
