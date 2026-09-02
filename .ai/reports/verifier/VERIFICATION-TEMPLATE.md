# Verifier Report

```yaml
schema: verifier-report-v1
task_id: TASK-000
attempt: 1
run: <unique-run-id>
source_base_sha: <40-hex-sha>
dispatch_sha: <40-hex-sha>
head_sha: <40-hex-sha>
reviewed_sha: <40-hex-sha>
source_state: stable
commit_authorization:
  status: VERIFIED
  task_id: <TASK-ID>
  proposal_run: <TASK-ID/attempt-<n>/run-<id>>
  proposed_subject: <generic subject>
  proposed_files:
    - <complete committed path>
  authorized_by: <human authorizer>
  authorization_ref: <bounded decision reference>
  execution_actor: <Coder or Planner>
  revalidation: PASS
review_scope: focused
validation_scope: focused
full_regression_authorized: false
commands_run:
  - command: <exact allowlisted command>
    exit_code: 0
    result: <bounded result and count>
acceptance_matrix:
  - criterion: <criterion>
    status: NOT RUN
    evidence: <bounded evidence reference>
findings:
  - severity: none
    location: none
    observed: none
    expected: none
    impact: none
    classification: none
    confidence: none
skipped_or_not_run:
  - <reason and classification>
large_text_scope:
  declared_roots: []
  actual_roots: []
  budgets: <file, byte, match, and output limits>
  bounded_results: <counts and representative conclusions>
scope_deviation: none
report_paths:
  raw_evidence: <owned local path or none>
  this_report: <TASK-ID/attempt/run path>
decision_request: pending
residual_risk: <remaining risk or none>
reviewer: <role or handle, no machine identity>
next_handoff:
  owner: User
  action: <record DECISION>
  gate: <acceptance matrix and findings are complete>
  dispatch_status: pending
```

`acceptance_matrix.status` is one of `PASS`, `FAIL`, `BLOCKED`, `DEFERRED`,
or `NOT RUN`. `decision_request` is `pending` until the matrix is complete;
afterward it may be `PASS`, `PASS_WITH_FOLLOW_UP`, `FAIL`, `BLOCKED`,
`DEFERRED`, or `STOP`. A `PASS` or `PASS_WITH_FOLLOW_UP` request is valid only
when every required criterion is `PASS`; any required `FAIL`, `BLOCKED`,
`DEFERRED`, or `NOT RUN` criterion requires a matching non-pass request.
Findings are ordered by severity. The Verifier report is read-only evidence
for the user decision; it never edits the task or directs new Coder work.
Write a new run for a recheck instead of overwriting history.
`source_base_sha` and `dispatch_sha` identify the task ancestry and dispatch
snapshot, `head_sha` is the Coder implementation commit, and `reviewed_sha`
must equal that stable commit. Every report must include
`next_handoff.owner/action/gate/dispatch_status`; this is a recorded readiness
state, not an automatic notification.

Verifier admission must compare the implementation commit's complete changed
path set with the frozen Coder scope and the source-bound Result. Any
unauthorized change to `.ai/task-registry.md`, `.ai/status.md`, a task-state
directory, or another Planner-owned administrative record is an admission
failure: record `BLOCKED`, identify the path, and do not start the acceptance
matrix. A registry/card mismatch is handled the same way. Only an explicit
Planner administrative checkpoint can authorize such metadata, and that
checkpoint must be present in the task and handoff evidence. The historical
registry bootstrap remains a one-time provenance exception and cannot be
used to waive this check for later tasks.

Commit admission has an additional fail-closed gate. The reviewed Coder Result
must be the post-authorization continuation, with a non-empty `commit` and
`head_sha`, a proposal/run identity matching the task, the exact proposed
subject and complete path set, a named human `authorized_by` value and
`execution_actor`, and a passing unchanged-state revalidation. An
`AWAITING_COMMIT_AUTHORIZATION` Result, a generic dispatch/continue message,
or a missing or mismatched authorization record cannot enter `REVIEW` or the
acceptance matrix. The Verifier remains read-only and never creates the commit.
