# TASK-239: Attempt-local evidence publication coordination

PROPOSED / LOCAL ONLY — 2026-11-08. Parent: TASK-238 first-anomaly STOP.

## Finding

TASK-238 stopped before Recovery because the guard encountered WinError 32 while
sampling an attempt-local terminal evidence path during observer publication.
The target was not the failing path. The existing fail-closed rule remains
correct, but observer and guard had no shared publication boundary.

## Local candidate

The derived candidate in `.codex-artifacts/task239-evidence-publication-coordination-20261108/`
adds an attempt-local `evidence-publication.lock`. Observer publication and guard
read/write operations acquire the existing lock with native `CreateFileW`,
`OPEN_EXISTING`, exclusive sharing and a 250 ms bound. The lock is created by the
parent before any helper starts. Lock timeout, missing lock, malformed JSON and
all other errors remain terminal; no stale bytes or error allowlist is added.

## Evidence

The local focused run passed three controls: basic shared read, 100 concurrent
publication/read cycles with zero errors, and lock contention remaining a
WinError 32 fail-closed result. Static checks passed 5/5, and all candidate
Python files compile. No Unity, Service, target project, MCP bridge, Recovery,
Full, query, installation or process probe was performed.

This card does not authorize a new live attempt. A future field attempt must
use a fresh attempt root and separately authorize the new Recovery/Full/four-call
envelope. TASK-238 remains immutable STOP evidence.
