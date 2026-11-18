# TASK-372：UTF 1.1.33 实际入口切片

## Status

`BOUNDED_ENTRY_SLICE_VERIFIED / FULL_VERTICAL_NOT_ACHIEVED / ALL_ENTRY_IDLE_UNQUALIFIED / NO_PRODUCT_INTEGRATION`

Parent: TASK-370 M3; follows TASK-371 policy-model repair and focused verification.

## Objective

In a fresh isolated copy of the verified Unity Test Framework 1.1.33 source, test whether
the first real lifecycle entry and completion boundaries can be wired to one coordinator:
`Execute/ScheduleJob`, command-line pending launch, EditMode outer cleanup, callback rerun,
and reload/quit fail-closed behavior.

The result must distinguish actual source-path compilation/execution from authored policy
events. A substitute harness is not evidence of UTF hook coverage.

## Authorization and limits

Only new evidence files and an isolated source copy are allowed. The official archive,
installed package, product source, Unity/ZT/MCP/live Service, Recovery/Full, desktop,
network/download, PlayMode/remote and real worker settlement are out of scope. Existing
dirty work and all historical evidence roots remain protected. Unknown stays fail-closed.

## Acceptance

- exact archive/package identity and per-file input hashes are recorded;
- actual selected source paths are compiled and their calls are demonstrated, or the
  missing execution boundary is reported explicitly;
- EditMode normal/error/cancel close only after outer cleanup, Dispose and unlock;
- rerun has no Idle gap; reload/quit cannot rearm unknown state;
- controlled SDK environment is restored, numbered raw logs are retained, and no task
  process remains;
- result remains `ENTRY_SLICE_ONLY / ALL_ENTRY_IDLE_UNQUALIFIED` even if focused checks pass.

After this slice, an independent verifier must review the narrow evidence before any M5
design or product integration. No READY, automatic maintenance, or ZT acceptance follows.

## Module owner evidence boundary

The persistent M3 chat completed a read-only check of frozen source, without accessing
the running Coder root. It identifies the non-substitutable chain as:
Execute → default ScheduleJob → TestJobRunner.RunJob/GetTaskList/ExecuteStep →
LegacyEditModeRunTask → EditModeLauncher/EditModeRunner → PerformUndoTask /
CleanupVerificationTask → TestJobRunner terminal handling.

Replacing ScheduleJob or GetTasks demonstrates only the selected entrance, not this chain.
RunFinished callbacks and the flag precede Dispose/unlock; task-level Undo and cleanup
follow. OnRunCancel has a different cleanup path and is also used during unexpected
reload, so cancellation cannot imply closed or idle without an explicit terminal proof.

The final evidence must separate core-path substitutes, environment doubles and injected
events. Compiled source alone does not prove execution. Gaps remain failed/unqualified
acceptance items rather than being erased by passing entry-method controls.

## Progress

Coder sealed a bounded red/green entrance experiment: the same program fails the first
maintenance-admission assertion against unpatched official files; three instrumented
source files pass 10 controls, with zero build warnings/errors. Actual selected methods
are TestRunnerApi.Execute, TestStarter static initialization/UpdateWatch, and RerunCallback.
ScheduleJob/RunJob and command-line Executer are core substitutes. This is
an independently verified finite entrance result and does not cover default TestJobRunner
or complete EditMode cleanup. The full vertical objective remains unqualified.

The 76-file frozen seal SHA256 is
`b9af42e4aa07ac3920063c33ea91854643c1c54ab20dcac5df6ed043a1c7d6e5`.
[Coder result](../../.codex-artifacts/task372-utf-real-entry-slice-20261118/Result.md).
Persistent M3 chat completed independent bounded verification in a fresh review root:
10/10 controls reproduced, zero build warnings/errors; all 76 Coder files and 14 official
archive members match. Environment/working directory restored; bounded task process
query reports zero. No material finding. The raw build suppresses unused field/event
diagnostics 0649/0414/0067 for this environment; no native Unity qualification follows.

[M3 review](../../.codex-artifacts/task372-utf-real-entry-slice-review-20261118/REVIEW.md).
Review stable-result SHA256:
`02bde61c9c0a61b17faf2fb2d6491b3fe10338cb7d69f37379acbd53cba2d405`.
The review retains ENTRY_SLICE_ONLY / HOOK_EXECUTION_UNPROVEN / ALL_ENTRY_IDLE_UNQUALIFIED.
Two non-blocking notes are retained: controls.json omits the hook qualifier locally, and
Capture.py reconstructs nine members while Verify.py adds the other five. The authoritative
reports and independently checked complete source manifest govern interpretation.

Coder and M3 reviewer stopped after sealing. Next missing slice is the real TestJobRunner /
TestJobData/GetTaskList/ExecuteStep → LegacyEditModeRunTask → EditModeRunner pumps through
normal/cancel/error/rerun, plus outer Dispose/unlock, Undo/CleanupVerification, failure
notification and job retirement; command-line must use the real Executer. It is not
implemented by this task. M3/M5 and READY remain incomplete.
