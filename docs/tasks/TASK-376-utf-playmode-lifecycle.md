# TASK-376：UTF 1.1.33 PlayMode 生命周期托管接缝

Status: `PASS_REPAIR_REVIEW / MANAGED_PLAYMODE_SLICE_ONLY / NO_PRODUCT_INTEGRATION`.
Parent: TASK-370 M3. Baseline: TASK-375 final evidence index and repaired token-bound persistence/exclusion slice.

## Objective

Extend the isolated exact UTF 1.1.33 patch to a complete managed PlayMode lifecycle path:
actual API/default task-list selection, real PlayMode task/launcher/controller and their
completion, failure and scene/configuration restoration code. Keep the TASK-375 durable
owner/session/epoch token and fail-closed exclusion through the full supported path.
Do not infer completion from IsRunning=false, job retirement or RunFinished alone.

PlayMode is this slice; Player/remote is a required future distinct slice. Inspect only
the remote dependencies needed to separate them, not a second remote implementation.

## Module ownership and effects

Persistent M3 chat `UnityResDB M3 测试生命周期` owns single-Coder implementation and
frozen-snapshot independent verification, plus direct repairs/new roots and narrow rechecks.
M0 owns task/roadmap/final summary. New files only under
`.codex-artifacts/task376-utf-playmode-lifecycle-20261118/` and sibling review/repair roots.
Read-only predecessors: TASK-375 authoritative final index, its repair and final-review
inputs, and verified official 1.1.33 archive. Preserve all old/dirty/product files.

Only isolated source patches, task-local real disk/OS exclusion, managed environment
doubles and bounded naturally exiting owned processes are permitted. No Unity/ZT, installed
UTF/package/product/Assets/Packages/ProjectSettings edits, MCP/live Service, Recovery/Full,
network/download/new dependencies, desktop, process termination, memory or Git publication.
Use the existing controlled SDK wrapper and empty feeds for every new build/run.

## Acceptance

- Before coding, map the exact official PlayMode entry, task list, pending transition,
  runner/controller, callbacks, exit transition, scene/config/console restoration and
  error/cancel paths. Identify native-domain-reload dependencies precisely. Compile actual
  core orchestration; substitutes for native Unity engine/pumps/events are explicit doubles.
- Drive actual official managed methods into PlaymodeLauncher and its required completion
  owners. Preserve durable reservation before any launch/queued transition; maintenance
  pre-held denies actual PlayMode admission. Real selected task/launcher methods cannot
  be replaced by authored labels while claiming coverage.
- Demonstrate finite normal and setup-failure paths, pending/exit transition maintenance
  denial, cleanup/notification/restoration failure retaining Unknown, cancellation where
  genuinely supported, and stale owner/session/epoch callbacks leaving successor bytes
  unchanged. Exercise actual durable state, not a persistence double.
- If normal PlayMode requires native reload and the task cannot prove a trusted continuation,
  retain Unknown and report the exact unresolved boundary. Native-event fixtures or restored
  coordinator objects cannot establish native Unity reconstruction/initial idle. A partial
  outcome is preferable to inventing successful resume or bypassing core code.
- Preserve TASK-375's meaningful 27 regressions where affected and add only the focused
  PlayMode boundaries. No comprehensive new audit or theoretical hardening beyond scope.
- Every callback carries the validated token; old idle or epoch reuse findings stay closed.
  Expiry/owner loss never releases orphaned maintenance exclusion. No real worker release.
- Fresh controlled independent build/run after Coder sealing; exact official archive/source/
  patch/compile manifests and before/after inputs. Number every raw failure. Keep historical
  copied files in an explicit input location or label them; task-local Result/README/seal
  must describe TASK-376 without inherited contradictory metadata.
- Report precise seal coverage including excluded build/temp; restore environment and working
  directory; identify naturally settled child helpers and bounded process query. All claims
  bind to actual final files and hashes. Direct findings repaired before narrow recheck.

## Disposition

Qualify only exercised managed PlayMode paths. Native Unity/package/reload/scene behavior,
Player/remote, trusted initial idle, real worker settlement, product consumption/M2/M4,
all-entry idle, M3 overall, READY/M5 and ZT remain unqualified. Finish required work and
independent checks then seal and stop. Report actual executed paths, gaps and findings,
results/hashes, environment/process settlement and the next concrete capability to M0.

## Dispatch

M3 persistent thread `01a1ec91-8fb2-7431-8d00-71175c823b83` accepted the task and started
direct official-source boundary mapping before single-Coder implementation. M0 owns no
parallel implementation writer. Prior evidence roots are immutable inputs.

## Source-bound checkpoint

Official LegacyPlayModeRunTask waits only for PlaymodeLauncher.IsRunning. The official
BackgroundWatcher clears that flag during ExitingPlayMode, while console/background
settings and original-scene restoration occur later in EnteredEditMode. Maintenance
exclusion must span that gap and failed restoration must stay Unknown even if the outer
job retires. Stale launcher/controller tokens must be checked before scene/config/controller
side effects, not merely before durable writes. The real task, launcher/runtime base and
controller coroutine have now executed under explicit native-event/scene/pump fixtures.
Reload fixtures retain Unknown; native reconstruction is not established.

## Final managed disposition

M3 completed the isolated repair and fresh independent narrow review: 38/38 controls,
zero build warnings/errors, SDK 10.0.300 and empty feeds. This count includes the prior
27 persistence/EditMode/CLI regressions. The actual API/default task list, PlayMode
task/launcher/bootstrap/controller, callbacks, cleanup and exit restoration were executed.
Native Unity scene/events/pumps and finite NUnit execution remain explicit doubles.

Two independent findings are closed: all four predecessor controller events validate the
captured lifecycle token before dispatch and cannot notify a successor; reload revokes
execution permission, so suspended old coroutines and late hooks cannot notify or replace
durable Unknown with Finishing. The independent probe verifies unchanged bytes/revisions
and continued maintenance denial. The historical initial PARTIAL review remains frozen.

- [Repair result](../../.codex-artifacts/task376-utf-playmode-lifecycle-repair-20261118/Result.md)
- [Final independent review](../../.codex-artifacts/task376-utf-playmode-lifecycle-repair-review-20261118/REVIEW.md)
- [Final review seal](../../.codex-artifacts/task376-utf-playmode-lifecycle-repair-review-20261118/stable-result.json)
- [M0 closeout and current hash verification](../../.codex-artifacts/task376-coordinator-closeout-20261118/Result.md)

Final review seal SHA256: `aa786462d0006c7eb89547a76852e478648c5f11c931b9fb7faa21ce41af61ce`.
M0 recomputed 419 listed hash/size checks, including 56 compile inputs on each side;
all equal. No runtime rerun was needed. Controlled run environments/working directories
were restored; six CLI children, lock helper and probe exited naturally, with no remaining
task-owned managed process reported by the bounded query.

Next distinct slice: Player/remote admission and complete settlement. Native reload
reconstruction, trusted initial Idle, real worker/claim/receipt settlement, M2/M4 consumption,
all-entry Idle, M3 overall, READY/M5 and ZT remain unqualified. No product integration or
live operation is authorized by this managed result.
