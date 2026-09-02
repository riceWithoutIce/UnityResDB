# Coder Result

```yaml
schema: coder-result-v1
task_id: TASK-000
attempt: 1
run: <unique-run-id>
result_status: AWAITING_COMMIT_AUTHORIZATION
source_base_sha: <40-hex-sha>
dispatch_sha: <40-hex-sha>
head_sha: none
commit: none
commit_subject: <proposed or committed generic subject>
commit_proposal:
  proposal_run: <TASK-ID/attempt-<n>/run-<id>>
  status: PENDING_AUTHORIZATION
  proposed_subject: <generic subject>
  proposed_files:
    - <complete proposed path>
  working_tree_fingerprint: <bounded fingerprint>
  diff_fingerprint: <bounded fingerprint or none>
commit_authorization:
  status: PENDING
  task_id: <TASK-ID>
  proposal_run: <same proposal_run>
  authorized_by: none
  authorization_ref: none
  execution_actor: none
  revalidation: NOT_RUN
changed_files: []
semantic_changes:
  - <behavior or contract change>
pure_moves_or_generated_outputs: []
commands_run:
  - command: <exact allowlisted command>
    exit_code: 0
    result: <bounded result and count>
test_scope: focused
validation_scope: focused
full_regression_authorized: false
allowed_test_commands:
  - <exact command or command family>
skipped_or_not_run:
  - <reason and classification>
conditional_preflight:
  triggers: []
  results: []
  environment_fingerprint: <stable fingerprint or none>
large_text_scope:
  declared_roots: []
  actual_roots: []
  budgets: <file, byte, match, and output limits>
  budget_status: WITHIN_BUDGET
  overruns: []
  checkpoint: none
  bounded_results: <counts and representative conclusions>
scope_deviation: none
report_paths:
  raw_evidence: <owned local path or none>
  this_report: <TASK-ID/attempt/run path>
source_state_binding: <proposal base/dispatch or authorized head assertion>
known_failures_or_blocks: []
residual_risk: <remaining risk>
elapsed:
  active_minutes: 0
  checkpoint: complete
unity_used: false
validation_project_created: false
external_project_used: false
branch: main
staged_state: empty
protected_state: preserved and unstaged
next_handoff:
  owner: User
  action: <authorize exact proposal or request focused read-only recheck>
  gate: <proposal authorization or stable head_sha and report binding>
  dispatch_status: pending
```

`result_status` is `AWAITING_COMMIT_AUTHORIZATION`, `COMPLETE`, `PARTIAL`, or
`BLOCKED`. Keep this report
immutable after writing; corrections use a new `attempt` or `run`. Do not
copy raw logs, absolute local paths, machine identities, or consumer content
into the tracked report. `source_base_sha` is the immutable implementation
ancestry, `dispatch_sha` is the Planner dispatch snapshot, and `head_sha` is
the Coder's non-empty commit after authorization. The Coder must record
`next_handoff.owner/action/gate/dispatch_status`; `dispatch_status` describes
readiness only and does not send a notification.

The proposal phase uses `result_status: AWAITING_COMMIT_AUTHORIZATION`, records
the complete proposed path set, subject, proposal/run identity, and an
unchanged-state or diff fingerprint, and sets `commit: none` and `head_sha:
none`. It does not claim a stable implementation commit. A generic dispatch,
continuation message, `next_handoff`, or task state is not authorization.

After a human authorizes that exact task/proposal/run, subject, and path set,
the Coder revalidates both fingerprints before staging or committing. A drift
requires a new proposal/run and new authorization. The authorized continuation
first creates the authorized non-empty commit and only then writes a new
immutable Result run with `commit_authorization.status: AUTHORIZED`,
`authorized_by`, `authorization_ref`, `execution_actor`, and `revalidation:
PASS`; it must list the exact non-empty `changed_files`, commit, and head SHA.
Only that post-commit continuation can be complete or enter Verifier review.

`changed_files` must enumerate every path in the implementation commit (and is
empty in a proposal-only Result); `commit_proposal.proposed_files` must contain
the complete intended path set before authorization. `semantic_changes` must
describe the scoped contract effect. The Coder Result
must explicitly confirm that `.ai/task-registry.md`, `.ai/status.md`, and all
task-state directories were not changed. A request to alter Planner-owned
metadata is recorded as a checkpoint and cannot be fulfilled in this commit;
use `PARTIAL` or `BLOCKED` with the request and gate in
`known_failures_or_blocks` and `next_handoff`. The initial registry bootstrap
is historical provenance, not an implementation precedent.

`large_text_scope.budget_status` is `WITHIN_BUDGET` or `EXCEEDED`. Exceeding
any declared text-read or search budget stops the current run after the active
operation returns. Record the command, limit, and observed value in
`large_text_scope.overruns`, set its `checkpoint`, describe the deviation in
`scope_deviation`, identify the blocked evidence in
`known_failures_or_blocks`, and provide the resumption gate in `next_handoff`.
The result must be `PARTIAL` when useful work is preserved or `BLOCKED` when a
required gate cannot be evaluated; it cannot be `COMPLETE` or
`AWAITING_COMMIT_AUTHORIZATION`. Do not run a substitute scan in the same run
and treat it as clearing the deviation. A later immutable run may use a
corrected bounded command only after fresh admission or an explicitly approved
scope change, while preserving the original overrun report.
