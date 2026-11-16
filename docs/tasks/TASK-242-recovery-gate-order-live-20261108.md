# TASK-242: Recovery gate-order and publication-lock live attempt

PROPOSED / NOT EXECUTED — 2026-11-08. Parents: TASK-239 publication-lock
candidate and TASK-241 Recovery phase-order repair. TASK-240 remains immutable
STOP evidence and its quota is not reused.

## Purpose

Run one fresh external `ResdbTest_0` attempt to verify the two local tooling
repairs together: attempt-local publication coordination and recognition of the
sealed phase-1 gate as Recovery authority.

## Exact scope

Target only `G:/RiceProgram/Test/ResdbTest/ResdbTest_0` in its current state.
No installation, restart, Retry Service, Pause/Resume, resource/scope/profile/
configuration/package edits. Create fresh task242 snapshot and attempt roots.

After admission, start the repaired observer, guard, Recovery collector and one
stdio driver. Permit exactly one Recovery, one Full with the existing 120-second
budget, and four fixed calls: status before Recovery, old Material read, status
after independently verified Full, and fresh Animation read. First anomaly
stops the attempt; no retry, reconnect, second Recovery or second Full.

The parent creates the attempt-local publication lock before helpers start,
remains active during UI waits, and verifies exact helper exits. Direct stdio is
diagnostic evidence only and cannot establish freshness, performance, scale or
release status.

## Current status

TASK-239 controls pass 3/3 and TASK-241 static/compile checks pass. No TASK-242
snapshot, target read, process launch or live authority exists yet. A new user
decision is required before target snapshotting and field execution.
