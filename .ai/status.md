# Workflow Status

```yaml
schema: status-v1
workflow_revision: workflow-v1
active_task: TASK-004
active_writer: none
repository_state: todo
last_decision: accept
last_transition: TASK-003 REVIEW -> DONE after Verifier attempt-2 PASS; TASK-004 remains TODO
```

This is a concise Planner-maintained index. The task card in its state
directory is authoritative for task details; Coder and Verifier reports are
authoritative for their respective evidence. Update this file only when a
Planner records a state transition or user decision. Do not put raw logs,
absolute local paths, machine identities, or consumer content here.
