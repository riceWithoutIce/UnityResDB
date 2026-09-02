# Task Card

```yaml
schema: task-v1
task_id: TASK-002
status: FAILED
contract_revision: workflow-v1
source_base_sha: a3b2a49d1b3bdfe8f8cc6c53dbb23fa05baf448b
dispatch_sha: 3709a2ef41eeeddd4dfd11458934c254e6ee180b
active_writer: none
risk: ordinary
objective: Make formal task identity, review admission, source binding, and post-stage handoff auditable from bootstrap through user decision.
scope:
  - docs/workflows/development-lifecycle-workflow-v1.md
  - .ai/README.md
  - .ai/tasks/TASK-TEMPLATE.md
  - .ai/reports/coder/RESULT-TEMPLATE.md
  - .ai/reports/verifier/VERIFICATION-TEMPLATE.md
  - .ai/task-registry.md
non_goals:
  - runtime code, implementation tests, package behavior, or Unity content
  - retroactive renaming or rewriting of TASK-001 or any existing report
  - automatic message dispatch, scheduler behavior, or model selection
  - changing the established PASS/FAIL/BLOCKED/DEFERRED/NOT RUN meanings
  - Unity, external-project, build, runtime, large-resource, or full-regression validation
  - MCP, project configuration, GitProject synchronization, or remote actions
validation_scope: focused
full_regression_authorized: false
allowed_test_commands:
  - git status --short --branch
  - git diff --check
  - git diff --name-only a3b2a49d1b3bdfe8f8cc6c53dbb23fa05baf448b
  - rg -n "bootstrap|pre-work|task.?id|unique|reuse|source_base_sha|dispatch_sha|head_sha|reviewed_sha|admission|Next Handoff|next_handoff|persistence|DECISION" docs/workflows/development-lifecycle-workflow-v1.md .ai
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
  max_matches: 160
  max_output_bytes: 24000
timebox:
  active_minutes: 25-35
  hard_cap_minutes: 45
checkpoint:
  start: Confirm base SHA, single-writer ownership, protected state, and TASK-001 terminal history before editing.
  midpoint: Confirm the slice remains documentation-only and that identity, admission, SHA, persistence, and next_handoff rules are internally consistent.
  late: Run only the declared bounded scans and whitespace/path checks, then return a complete RESULT handoff without moving task state.
  expansion_rule: Any runtime/tooling implementation, historical migration, automatic dispatch, or new acceptance matrix requires a new task.
unity_external_boundary:
  unity: not-authorized
  existing_project: none
  external_projects: not-authorized
  network: not-authorized
  process_control: not-authorized
protected_state:
  - Preserve all pre-existing project-local configuration, package, bootstrap, and generated validation evidence changes.
  - Do not stage or alter existing immutable reports or terminal TASK-001 history except for read-only reference.
acceptance_matrix:
  - criterion: Bootstrap/pre-work labels are explicitly outside the formal task-ID namespace, and formal IDs are never reused.
    evidence: Workflow text, README, and task registry define the rule and reserve TASK-002 without rewriting TASK-001.
    expected: PASS
  - criterion: Verifier admission requires a stable Coder RESULT, matching source binding, understood staging/protected state, and a REVIEW task state; failed admission is recorded without starting review.
    evidence: Workflow state flow and admission section, with a distinct admission-blocked outcome.
    expected: PASS
  - criterion: Source binding fields have one meaning across TASK, RESULT, and VERIFICATION.
    evidence: Templates and workflow define source_base_sha, dispatch_sha, head_sha, and reviewed_sha and their ancestry checks.
    expected: PASS
  - criterion: Every stage has an explicit Next Handoff containing owner, action, gate, and dispatch status; it does not authorize automatic notification.
    evidence: TASK/RESULT/VERIFICATION templates, README, and workflow phase rules.
    expected: PASS
  - criterion: Coder and Verifier report persistence, user DECISION, and task closure follow one ordered sequence owned by the correct role.
    evidence: Workflow and README persistence sequence; no historical report is overwritten.
    expected: PASS
  - criterion: Existing task/report history is preserved and tracked text remains generic.
    evidence: Bounded diff, path whitelist, and disclosure scan against the base SHA.
    expected: PASS
  - criterion: Coder returns a formal source-bound RESULT for this task.
    evidence: .ai/reports/coder/TASK-002/attempt-<n>/run-<id>.md
    expected: PASS
handoff_requirements:
  - source_base_sha, dispatch_sha, head_sha, and changed-file list
  - non-empty commit, commands, exit codes, counts, and skipped checks
  - validation scope, text-read budgets, scope deviation, and residual risk
  - explicit next_handoff with owner, action, gate, and dispatch status
  - final branch, staging, and protected-state summary
  - explicit statement that Unity, external projects, and automatic validation-project creation were not used
  - Coder Result stored in a new immutable attempt/run path
decision:
  disposition: fix
  normalized_state: FAILED
  reason: User authorized a separate task to resolve the carried-forward P2 Registry ownership conflict.
  decided_by: User
  follow_up_task: TASK-003

next_handoff:
  owner: Planner
  action: Maintain TASK-003 as the separately scoped Registry ownership repair
  gate: TASK-003 is registered with a frozen contract before any Coding dispatch
  dispatch_status: ready

## Transition Log

- TODO -> DOING: Planner completed admission against base
  `a3b2a49d1b3bdfe8f8cc6c53dbb23fa05baf448b`; the Coder is the sole active
  writer for this frozen documentation slice.
- DOING -> REVIEW: Coder completed the frozen documentation slice at
  `dc7966098968d3e174ffbc6e508123182eb0bfed`; corrected immutable
  `attempt-2/run-20260901-02.md` is the current source-bound handoff. No
  Verifier acceptance is implied.
- P1 correction handoff: Coder supplied immutable
  `attempt-3/run-20260902-01.md`, restoring the implementation changed-file
  and semantic-change evidence for the same stable commit. P2 remains a
  separate unresolved process-contract finding; no acceptance is implied.
- REVIEW -> FAILED: User chose `fix` for the carried-forward P2 finding and
  authorized follow-up `TASK-003`; the original history and evidence remain
  immutable.
```

## Dispatch Notes

This is a documentation-only workflow optimization slice authorized after the
focused TASK-001 result was accepted. It consolidates the previously observed
admission, task-ID, SHA-binding, report-persistence, and next-handoff friction
without changing any historical card or report.

The Coder must create the registry and update only the listed workflow/template
files. The Coder must not move this card, close TASK-001, persist Verifier
evidence, start Unity, or send automatic follow-up messages. After a stable
commit and complete RESULT, the Planner will move this card to `REVIEW`; the
Verifier will then perform a focused read-only recheck of this contract.
