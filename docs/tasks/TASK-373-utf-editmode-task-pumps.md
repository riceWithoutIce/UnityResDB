# TASK-373：UTF 1.1.33 真实任务泵与 EditMode 收尾

Status: `MANAGED_EDITMODE_CHAIN_VERIFIED / FINALIZATION_FINDING_CLOSED / NATIVE_UNITY_UNQUALIFIED / NO_PRODUCT_INTEGRATION`.
Parent: TASK-370 M3. Predecessor: TASK-372 bounded entry slice (10/10 independently reproduced).

## Objective

Replace the core scheduler/runner substitutes left by TASK-372 with compiled, exercised
exact UTF 1.1.33 source in a new isolated root. Drive default TestRunnerApi.ScheduleJob
through TestJobRunner/TestJobData/GetTaskList/ExecuteStep, LegacyEditModeRunTask and
EditModeLauncher/EditModeRunner, observing both task pumps and outer terminal handling.
Normal, cancel, task/cleanup error and callback rerun must retain exclusion until actual
cleanup, Dispose/unlock, Undo/CleanupVerification, notification and job retirement settle.
If an exception leaves settlement ambiguous, retain unknown/blocked rather than force idle.

## Ownership and authorized effects

Persistent module chat `UnityResDB M3 测试生命周期` owns implementation and independent
verification; M0 owns this task card and integration summary. The module may use a coder
and a separate read-only verifier, with one writer per evidence root and no concurrent
edits across a reviewed snapshot. In-scope review findings may be fixed in a new repair
root and narrowly rechecked without another user decision.

Only new `.codex-artifacts/task373-utf-editmode-task-pumps-20261118/` and sibling
review/repair roots may be written. Extract/copy already verified official UTF 1.1.33
archive members and prior patches as read-only inputs; preserve the archive and old roots.
Patch isolated copies and author minimal harness/environment doubles as needed. Product
source, installed UTF, Assets/Packages/ProjectSettings, existing dirty work, network,
downloads, Unity/ZT/MCP/live Service, Recovery/Full, process termination, desktop, memory
writes and commit/push are excluded. No PlayMode/remote, native reload reconstruction,
cross-process lease or real worker settlement is implemented in this slice.

## Evidence and verification

- Bind exact archive metadata/hash, full original source bytes and patch manifests.
- List actual compiled/executed methods separately from static source and every double.
  Core methods listed in the objective cannot be replaced and still count as achieved.
- Use meaningful controls driven by actual source methods: normal terminal order,
  cancel still draining, exception leaves unknown, cleanup/notification failures,
  callback rerun without idle gap, reload from idle/active denial, and maintenance denial
  at vulnerable callbacks and outer-task boundaries. Distinguish injected Unity events
  and mocked native/NUnit behavior from the real managed orchestration being exercised.
- Fix concrete in-scope model/patch defects rather than merely documenting them; do not
  reconstruct a successful terminal when the framework fails to provide one.
- Controlled offline SDK wrapper only, empty feeds, numbered raw build/run logs including
  failures, restored environment/working directory, bounded task-owned process check.
- Seal the Coder snapshot before independent reproduction in a fresh root. Recheck only
  concrete findings plus necessary regressions; no new comprehensive audit after closure.
- A green result can qualify only this managed EditMode chain, never native Unity,
  all-entry idle, full M3, READY or M5. Real command-line Executer may remain a separately
  named gap rather than being silently represented by the TASK-372 substitute.

## Stop and disposition

If real task pumps cannot be executed under permissible environment doubles, report the
precise remaining core substitution and return partial; do not run another entrance-label
experiment. No metric alone promotes the result. Return completed evidence, executed
boundaries, concrete findings/fixes, hashes, cleanup state and the next missing capability.

## Dispatch

2026-11-18: M3 persistent thread `01a1ec91-8fb2-7431-8d00-71175c823b83` accepted the task
and started its single-Coder / frozen-snapshot independent-Verifier workflow. M0 has no
parallel implementation writer. TASK-372's two stable seal files match their recorded hashes.

## Original Coder snapshot

Coder reports 12/12 managed controls, final attempt 6 zero warnings/errors. Fifteen official
inputs are bound; thirteen sources compile and ten isolated files contain retained patches.
Normal, cancel drain, callback rerun and cleanup/notification/outer-task failure controls
exercise the declared managed chain. Active reload remains Unknown with an unsettled job;
labelled harness-only teardown is resource cleanup, not reload reconstruction or success.

[Coder Result](../../.codex-artifacts/task373-utf-editmode-task-pumps-20261118/Result.md).
The 99-item Coder seal SHA256 is
`939e06311a9c4b6ff91d2e6e838e03db04ed1f74536969dcf2e8215ac50fc84a`.
M3 dispatched an independent verifier in a sibling root after Coder stopped writing.
Native Unity/NUnit behavior remains doubled; command-line Executer, PlayMode/remote,
native reload reconstruction, durable exclusion and product consumption remain outside
this result. The original independent review reproduced all twelve controls; the final
accepted snapshot is the repaired version below.

## In-scope repair

The independent run reproduced 12/12. Before module closeout, the M3 owner identified
a concrete isolated-patch defect: failure in test-object destruction, Dispose or unlock
inside CompleteTestRun's finally can leave the failure flag false and later allow Idle.
This violates the accepted cleanup-exception fail-closed behavior. M3 repaired it in a new
sibling root, preserving the original Coder/review snapshots and adding two focused failure
controls followed by independent narrow recheck. This is not a deployed-product failure
claim. No extra source scope or native Unity validation was performed for this finding.

## Final result

Repair and independent narrow reproduction both pass 14/14, zero build warnings/errors.
Finding `FINALIZER_DISPOSE_FAILURE_FALSE_SETTLED` is closed. CompleteTestRun/Dispose
preserve the first exception, attempt remaining cleanup, mark Unknown, allow the actual
outer task pump to retire and never report successful closed settlement after failure.
The two added controls cover current-object destruction failure and combined runner /
callback destruction plus unlock failure. Their traces demonstrate remaining cleanup
attempts, not recovery of the failed native resource.

[Repair result](../../.codex-artifacts/task373-utf-editmode-task-pumps-repair-20261118/Result.md).
[Independent final review](../../.codex-artifacts/task373-utf-editmode-task-pumps-repair-review-20261118/REVIEW.md).

| Snapshot | Stable-result SHA256 |
| --- | --- |
| Original Coder | `939e06311a9c4b6ff91d2e6e838e03db04ed1f74536969dcf2e8215ac50fc84a` |
| Original independent review | `92a8bf7d5d54b36221ec74e558ce58b43272dda5764b11f4535dec09cba322de` |
| Repair | `e10adee1031b93799e2fd15d81f78d9681151bb999709837dfc6e61119419acf` |
| Independent repair review | `5e3221221214d2f7fe4838990b86a84771a15fb87da925858c8e5a0180ba5408` |

M3 reports all four sealed manifests reverified, environment/working directory/eleven
process variables restored and zero bounded task-owned processes. Writers/reviewers
stopped after sealing. The final review records one non-blocking manifest note: the prior
review seal is not in repair input-seals, but was separately checked and repair inputs
are byte-bound to the Coder baseline.

The bounded managed EditMode chain objective is achieved. All-entry idle, real command-line
Executer, native Unity/package/reload reconstruction, PlayMode/remote, durable cross-process
exclusion, worker settlement and product M2/M4 consumption remain unqualified. M3 overall,
READY and M5 are incomplete. Next proposed slice is real command-line execution; it has
not been dispatched by this task.
