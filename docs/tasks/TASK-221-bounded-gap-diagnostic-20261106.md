# TASK-221: Bounded sampling-gap diagnostic

## Status

LOCAL ONLY / PASS — 2026-11-06. This task adds and validates a task-owned
diagnostic mode. It does not change the formal observer or freshness contract.

## Policy

The formal observer remains first-anomaly stop. The diagnostic mode is separate
and permits only a sharing violation (`WinError 32`) on the committed
`service-owner.json` or `project-service.json` paths to be recorded as a
sampling gap. Each polling cycle performs one read; the mode does not retry
within a cycle. A gap is bounded by a continuous-gap deadline. On recovery, the
mode may continue collecting evidence, but it always emits
`freshness_eligible=false` when any gap occurred.

Other errors and locks on non-approved paths stop immediately. A bounded gap
stop is also ineligible for freshness. No mode turns a gap into continuity,
applied watermark or a fresh query result.

## Validation

The offline fixture produced three cases:

- a short status-file lock was recorded, then read recovery completed;
- a persistent status-file lock hit the continuous-gap bound and stopped;
- a lock on an unapproved file stopped as a disallowed error.

The result is retained in `.codex-artifacts/task221-bounded-gap-diagnostic-20261106/result.json`.
The fixture used only task-owned files and the existing `read_shared` helper;
Unity, Service, MCP, runtime and ResdbTest_0 were not accessed.
