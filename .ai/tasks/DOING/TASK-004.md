# Task Card

```yaml
schema: task-v1
task_id: TASK-004
status: DOING
contract_revision: workflow-v1
source_base_sha: eaedeedc6db14cdfd1aa5d3c4b18724bdf92268e
dispatch_sha: ff9381fdaf065eaa91a08fa312e02335507e77c0
active_writer: coder
risk: ordinary
objective: Require explicit human authorization before any session executes a Git commit, define proposal binding and task-level commit batching, and preserve the stable Coder-to-Verifier source binding.
scope:
  - docs/workflows/development-lifecycle-workflow-v1.md
  - .ai/README.md
  - .ai/tasks/TASK-TEMPLATE.md
  - .ai/reports/coder/RESULT-TEMPLATE.md
  - .ai/reports/verifier/VERIFICATION-TEMPLATE.md
non_goals:
  - changing runtime code, package behavior, or Unity content
  - changing Registry ownership, task-id syntax, or TASK-003 history
  - executing, staging, pushing, or otherwise performing a Git commit during the proposal-only phase; an authorized continuation may create one approved non-empty commit after explicit human confirmation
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
  start: Confirm the current source snapshot, existing protected state, TASK-003 terminal history, and the old automatic-commit wording before editing.
  midpoint: Confirm that proposal identity, explicit authorization, unchanged-state revalidation, and post-authorization stable commit states are unambiguous and do not weaken Verifier admission.
  late: Run only the declared bounded scans and whitespace/path checks; keep the proposal pass uncommitted, and allow staging/one coherent commit only in a separately authorized continuation.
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
  - criterion: Commit authorization is bound to the task and proposal/run, proposed subject, and complete path set; the Coder revalidates that the approved working tree is unchanged and requests new authorization if it drifts.
    evidence: Workflow and Coder RESULT contract define proposal identity, unchanged-state recheck, and authorization actor.
    expected: PASS
  - criterion: Only a post-authorization non-empty commit may move a task from DOING to REVIEW and admit Verifier review.
    evidence: State-transition and Verifier admission wording.
    expected: PASS
  - criterion: Commits normally represent one complete task or important coherent change; interim checkpoints, status-only changes, individual report writes, and empty commits are not committed separately, while approved report-only persistence may be batched without implementation files.
    evidence: Normative workflow, README, and task/RESULT template commit-policy wording.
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
  - proposal/run identity, commit subject, complete proposed path list, and an unchanged-state or diff fingerprint before authorization
  - explicit authorization state and execution actor; head_sha and commit only after a non-empty authorized commit exists
  - one coherent non-empty task commit rather than checkpoint or empty commits; report-only persistence is batched separately and remains implementation-free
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
  owner: Coder
  action: Implement the five-file commit-authorization contract, run only the focused allowlisted checks, and return the proposal-only RESULT before any commit.
  gate: TASK-004 card and registry row are stable, dispatch_sha is ff9381fdaf065eaa91a08fa312e02335507e77c0, and coder is the sole active writer.
  dispatch_status: ready
```

## Dispatch Notes

This task is a process-contract change prompted by the automatic Coder commit
behavior. It must be completed before dispatching implementation work that
relies on the revised commit protocol, including the pending Registry task.
The Coder may update only the five normative workflow/template files listed in
`scope`. On its first pass it may prepare a proposal and focused evidence, but
it must not run `git add` or `git commit`. A later commit continuation is
allowed only after an explicit user confirmation tied to that proposal/run,
subject, and path set; it must revalidate the working tree and produce a new
source-bound RESULT run with the non-empty commit SHA. The implementation
commit should cover the complete task or one important coherent change, not an
intermediate checkpoint or an empty state transition.

The amended card was frozen at commit
`ff9381fdaf065eaa91a08fa312e02335507e77c0`; the Planner recorded that commit
as `dispatch_sha` and activated this card for Coding. The Coder is the sole
active writer for the frozen slice. No automatic commit or dispatch is
performed.

## Transition Log

- TODO -> DOING: Planner completed admission against the frozen card commit
  `ff9381fdaf065eaa91a08fa312e02335507e77c0`; the Coder is the sole active
  writer for this documentation slice.
