# Coder Result

```yaml
schema: coder-result-v1
task_id: TASK-000
attempt: 1
run: <unique-run-id>
result_status: COMPLETE
source_base_sha: <40-hex-sha>
dispatch_sha: <40-hex-sha>
head_sha: <40-hex-sha>
commit: <40-hex-sha>
commit_subject: <generic subject>
changed_files:
  - <path>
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
  bounded_results: <counts and representative conclusions>
scope_deviation: none
report_paths:
  raw_evidence: <owned local path or none>
  this_report: <TASK-ID/attempt/run path>
source_state_binding: <head_sha and clean/staged assertion>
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
  owner: Verifier
  action: <focused read-only recheck>
  gate: <stable head_sha and report binding>
  dispatch_status: pending
```

`result_status` is `COMPLETE`, `PARTIAL`, or `BLOCKED`. Keep this report
immutable after writing; corrections use a new `attempt` or `run`. Do not
copy raw logs, absolute local paths, machine identities, or consumer content
into the tracked report. `source_base_sha` is the immutable implementation
ancestry, `dispatch_sha` is the Planner dispatch snapshot, and `head_sha` is
the Coder's non-empty commit. The Coder must record
`next_handoff.owner/action/gate/dispatch_status`; `dispatch_status` describes
readiness only and does not send a notification.

`changed_files` must enumerate every path in the implementation commit, and
`semantic_changes` must describe the scoped contract effect. The Coder Result
must explicitly confirm that `.ai/task-registry.md`, `.ai/status.md`, and all
task-state directories were not changed. A request to alter Planner-owned
metadata is recorded as a checkpoint and cannot be fulfilled in this commit;
use `PARTIAL` or `BLOCKED` with the request and gate in
`known_failures_or_blocks` and `next_handoff`. The initial registry bootstrap
is historical provenance, not an implementation precedent.
