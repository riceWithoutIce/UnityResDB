# TASK-220: Observer lock diagnostic

## Status

LOCAL ONLY / PASS — 2026-11-06. This task validates the Windows I/O mechanism
behind TASK-218's `[WinError 32]`; it does not change the observer, service,
runtime, Unity project or freshness contract.

## Result

An offline child process held a private `project-service.json` fixture with a
Windows `CreateFileW` handle using `FileShare.None`. The observer's existing
`read_shared` primitive requested read/write/delete sharing and received
`WinError 32`. Once the exclusive handle was released, the same read completed
and returned the file bytes. The result is retained in `result.json`.

This confirms that a short atomic replacement/exclusive-writer window can
produce the observed error. It does not prove the exact duration or every
writer path in the real Service. The formal observer must therefore continue
to report a stop or explicitly recorded sampling gap; this diagnostic is not
freshness evidence.

## Boundary

No Unity, Service, MCP bridge, target file, runtime or product control was
accessed. Any change from strict first-anomaly stop to bounded sampling-gap
handling requires a separate policy review and local regression before a new
live attempt.
