# TASK-241: Recovery phase gate ordering repair

PROPOSED / LOCAL ONLY — 2026-11-08. Parent: TASK-240 first-anomaly STOP.

## Finding

TASK-240 confirmed the publication lock worked: no `WinError 32` occurred. It
then stopped on `control_before_authority` when the user submitted Recovery.
The sealed `live-gates/phase-1.json` already existed and phase-1 status had
passed, but the observer advanced its phase only after a later
`observation-gates/recovery.json`. That created a circular ordering: Recovery
control was needed for the collector to produce the recovery receipt, while the
observer rejected the control until the receipt-derived gate existed.

## Local repair

The derived observer now treats a valid `live-gates/phase-1.json` as authority
for Recovery controls. Full controls still require `observation-gates/recovery.json`
and a recovered epoch. Missing or malformed phase-1 evidence remains fatal.
No target, Unity, Service, MCP or live process was accessed.

## Verification

Static checks pass 6/6 and all candidate Python files compile. TASK-240 remains
an immutable STOP; this repair has not been installed or used in a new live
attempt. A future TASK-242-style attempt would need a fresh root and its own
authorization.
