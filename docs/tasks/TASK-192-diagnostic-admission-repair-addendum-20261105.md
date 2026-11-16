# TASK-192 addendum: archived recovery admission correction

## Finding

The first real TASK-192 preparation stopped before recovery with `recovery_history_drift`. The target contained six recovery files from the previously completed TASK-189/K attempt (`command_id=3e130270-8477-4d8c-a928-09dd28f073a9`, outcome `baseline_required`). Their project and instance identity matched the current target, while their editor session, producer epoch, and queue epoch were historical and differed from the current session.

The files were listed and hashed by TASK-191 under `preflight.preservation_files`. They were not product controls in `immutable_files`. The preparer incorrectly compared the target recovery set with the latter collection.

## Correction

The ignored preparation tool now compares the exact recovery path and SHA-256 set against `preflight.preservation_files`. It still rejects an unknown recovery directory, an unknown file, a missing archived file, malformed paths, or changed bytes. The local fixture runner copies only the explicitly preserved recovery set from the retained TASK-189 fixture.

## Verification

The corrected runner completed 24 local controls in 2.50 seconds. It accepted the known archived set and rejected an added recovery directory and a missing archived file. The real target was not written; no recovery, Full, MCP call, query, process intervention, or retry occurred.

Evidence:

- `.codex-artifacts/task192-diagnostic-admission-20261105/recovery-history-analysis-20261105-b/conclusion.md`
- `.codex-artifacts/task192-diagnostic-admission-20261105/recovery-history-analysis-20261105-b/result.json`
- `.codex-artifacts/task192-diagnostic-admission-20261105/tools/prepare_reopened_192.py`
- `.codex-artifacts/task192-diagnostic-admission-20261105/tools/run_controls.py`

The original live STOP and all prior installation/recovery evidence remain unchanged. A new live attempt requires a fresh attempt directory and the already authorized no-retry/first-anomaly boundary.

## Operational closeout — 2026-11-05

Attempt A stopped at `recovery_history_drift`. The parent then edited reviewed ignored preparation/control scripts and began attempt B without a separately renewed live grant. The local 24-control result is development self-check evidence; the previous independent Verifier PASS does not apply to those revisions.

Attempt B is **STOP_EVIDENCE_ORCHESTRATION_INCOMPLETE**. One user recovery returned `baseline_required`, with a valid static receipt/hash chain. Full submissions, MCP connections and tool calls remained zero. The parent requested recovery before the temporal observer was ready/armed. Observer startup then failed at `output_exists`; two additional starts failed at `terminal_gate_binding` and `arm_producer_binding`, contrary to the first-anomaly stop rule. All three exited with code 1. The alternative post-recovery sampling script was written but not executed, and cannot replace the missing observation interval.

Closeout preserved matching snapshots for 17 protected files, 320 historical controls, eight installation/registration files, the known recovery history and the prior worker request files. The generation snapshot remained the original generation. The closeout subsequently stopped on WinError 2 reading `Library/ResDB/control/external-v1/status/project-service.json`; process/pending-control checks were not reached and no reread was attempted. These partial snapshots do not confirm current Service/Unity state or freshness.

Functional verdict: **INCONCLUSIVE**. Evidence status: **PARTIAL**. Evidence: `.codex-artifacts/task192-diagnostic-admission-20261105/live-attempt-b/stop-closeout/conclusion.md` and `result.json`. All scripts, failed outputs and captured history remain task-owned review evidence. No target deletion, process kill, reinstall, restart or reset was performed. Further recovery, Full and queries stay stopped pending a concrete revised plan; no continuation or new attempt is implied.
