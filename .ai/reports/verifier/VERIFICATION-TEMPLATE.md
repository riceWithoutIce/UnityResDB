# Verifier Report

```yaml
schema: verifier-report-v1
task_id: TASK-000
attempt: 1
run: <unique-run-id>
reviewed_base_sha: <40-hex-sha>
reviewed_head_sha: <40-hex-sha>
source_state: stable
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
