# Task Registry

This registry is the Planner-owned index of formal task identities. It is
not a replacement for task cards, reports, or the normative workflow.

## Identity rules

Formal task ids match `TASK-<positive decimal>` and are allocated once. An id
is never reused, even after a task is `DONE`, `FAILED`, `BLOCKED`, or
`DEFERRED`. A correction, recheck, or new scope receives a new formal id.
Bootstrap, pre-work, admission, handoff, review, and other activity labels are
not formal task ids and must not be entered as task identities.

The Planner appends a registry row when an id is allocated and does not delete
or rewrite historical rows. The task card remains authoritative for current
status and scope; this registry is authoritative only for identity uniqueness,
card path, and allocation ancestry.

## Registered tasks

| task_id | card_path | allocated_from | current_state |
| --- | --- | --- | --- |
| `TASK-001` | `.ai/tasks/DONE/TASK-001.md` | `e4e447c` | `DONE` |
| `TASK-002` | `.ai/tasks/REVIEW/TASK-002.md` | `a3b2a49d` | `REVIEW` |

`TASK-002` is reserved for the active workflow handoff slice. Its dispatch
commit is recorded in its task card and must not be inferred from this index.

## Write boundary

Only the Planner allocates ids and updates this registry. Coder and Verifier
may read it but do not edit it. A registry update belongs in the same
administrative commit as the new task card or allocation decision; it must not
include runtime implementation files. Existing task cards and reports are
historical evidence and are never overwritten to make the registry fit.
