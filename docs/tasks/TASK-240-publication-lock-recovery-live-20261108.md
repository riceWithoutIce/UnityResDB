# TASK-240: Publication-lock coordinated Recovery/Full live attempt

PROPOSED / NOT EXECUTED — 2026-11-08. Parent: TASK-238 first-anomaly STOP and
TASK-239 local publication-coordination candidate.

## Purpose

Validate whether the TASK-239 evidence publication lock removes the false-stop
race before judging the Unity Recovery/Full behavior. TASK-238 remains immutable
STOP evidence and its quota is not reused.

## Exact scope

Target only the existing user-created `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`
with its current Unity 2022.3.62f3, Formal Base, scope, input and installed
runtime. Do not install, restart, Retry Service, Pause/Resume, edit resources,
scope, profile, configuration or package files.

If authorized, create a fresh `task240` snapshot and attempt root. The parent
creates one empty attempt-local `evidence-publication.lock` before starting any
helper. The TASK-239 observer and guard both open that existing lock with native
`OPEN_EXISTING`, exclusive sharing and a 250 ms bound. Missing lock, lock timeout,
malformed JSON, target gap, identity drift or semantic mismatch remains
fail-closed.

The attempt permits exactly one user Recovery, one user Full with the existing
120-second budget, one owned stdio bridge and four fixed calls: status before
Recovery, old Material read, status after independently verified Full, and fresh
Animation read. First anomaly stops the attempt; no retry, reconnect, second
Recovery or second Full.

## Evidence boundary

This card does not authorize installation or product changes. Direct stdio is
diagnostic evidence only and cannot establish freshness, performance, scale or
release status. All evidence must use the fresh task240 root. Parent remains
active during UI waits and verifies exact helper exits after STOP or completion.

## Current status

Local TASK-239 candidate passed 3/3 concurrent controls, static 5/5 checks and
Python compilation. No target access or process launch has occurred for TASK-240.
An explicit decision is required before snapshotting the target and starting a
new live attempt.
