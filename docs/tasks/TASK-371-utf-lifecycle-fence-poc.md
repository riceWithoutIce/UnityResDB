# TASK-371：UTF 生命周期 fence 离线 POC

## Status

`POLICY_MODEL_PARTIAL / F1_CLOSED_VERIFIED / UTF_UNQUALIFIED / NO_PRODUCT_INTEGRATION`

- Parent task / authorized stage: `TASK-369 / TASK-370 M3`。
- 用户已选择锁定版本 UTF 框架协作补丁路线，并在模块拆解后要求继续；本卡把下一项限定为隔离离线 POC。

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Reasoning: inherit main session at each role's dispatch
- Selection reason: lifecycle state, cross-entry fencing, lease expiry, crash/reload and conflicting evidence require deep bounded analysis.

## Objective

验证精确 Unity Test Framework 1.1.33 的框架协作 fence 设计是否能在隔离 harness 中覆盖：
Execute/GUI/rerun/command-line/PlayMode/remote 入口、准备和完整收尾、错误/取消、callback 重入、
reload、maintenance grant/release、lease expiry 和旁路入口。验证重点是“测试状态未知或 fence
失效时拒绝 Recovery/Full”，不是证明 Unity 已加载补丁或产品已经 READY。

## Scope

- Primary locations: new `.codex-artifacts/task371-utf-lifecycle-fence-poc-20261118/` only；
  use the previously verified official archive and TASK-369 source snapshots as read-only inputs.
- Independent review and F1 repair use fresh owned `task371-utf-lifecycle-fence-verifier-20261118/`
  and `task371-utf-lifecycle-fence-repair-20261118/` evidence roots. The original sealed root is immutable.
- Focused repair verification uses fresh `task371-utf-lifecycle-fence-recheck-20261118/`; all prior roots remain immutable.
- Harness may add authored policy/state-machine code and explicit managed Unity/dependency doubles；
  unchanged official source snippets may be compiled only when needed to prove the selected ingress/cleanup path.
- Protected state/non-goals: all product source, UTF package/install, Packages/Assets/ProjectSettings,
  existing dirty work, TASK-351/366/367/369 evidence, ZT/Unity/MCP/Service, formal contracts, publisher,
  Recovery/Full implementation and desktop state.

## Authorization envelope

- Authorization source: user-selected TASK-369 offline design route, TASK-370 M3 breakdown, and current “继续”.
- Permitted effects: new isolated evidence/harness files, synchronous local build/run processes and task-local temp/cache.
- Forbidden effects: product or UTF edits, installation/download/upgrade, Unity/ZT/MCP/live Service, network
  publication, process termination, UI/focus control, memory writes or version-control publication.
- Stop conditions: source/version mismatch, evidence-root escape, uncontrolled process/service, any need to
  invent an idle/completion assertion, or a failure that can only be hidden by relaxing unknown/fail-closed policy.

## Acceptance Criteria

- [ ] Official archive identity and package version are exact and bound to the harness; source origin is not
  inferred from a mutable tag label.
- [ ] One coordinator state machine owns all declared ingress and completion events; duplicate/old epoch,
  callback rerun, remote delayed completion, reload ambiguity, crash and lease expiry are represented.
- [ ] Maintenance grant atomically blocks new ingress, rejects active/preparing/finishing/unknown states,
  binds project/instance/config/owner/epoch/deadline, and requires matching release.
- [ ] Recovery→Full→observation-confirmation is modeled as one lease; grant loss, bypass, input mutation,
  owner change or timeout yields `UNKNOWN/STOP`, with no retry or false idle.
- [ ] No synthetic `idle=true`, N-tick settle, RunData/TestRuns snapshot or single RunFinished callback is
  accepted as complete idle evidence.
- [ ] Raw logs, source manifest, stable result and hashes are retained; no long-running resource remains.

## Verification

- Coder runs only the task-local managed harness through the existing controlled SDK wrapper, if compilation
  is needed; no raw Unity or live service invocation.
- Independent Verifier uses a fresh owned evidence root and does not modify the Coder root, product source,
  task card or prior evidence. It verifies source provenance, state transitions, negative controls, seals and cleanup.
- Functional verdict must distinguish `POC_POLICY_PASS` from `UNITY_OR_PRODUCT_ACCEPTANCE_NOT_RUN`.

## Result

2026-11-18 Coder stable: 27/27 sequential managed policy controls, zero final build warnings/errors.
Overall disposition: `PARTIAL_POLICY_MODEL_PASS_UTF_UNQUALIFIED`. Only authored coordinator/model code
compiled; 20 exact official archive members are read-only source oracles. No actual UTF hooks, atomic
cross-process owner, persistent lease, restart/reload reconstruction or Recovery/Full chain was implemented.
Positive branches use explicitly structural initialization/completion inputs; they are not real idle proof.
M3 remains incomplete, product testing remains unknown, and M5 is not admitted by this result.

Original final logs and 74-file seal are stable. Seal SHA256:
`52DC48836C2C911D9BF76FACCE5A8BC1BDC7A651531C1D090CAA48471039320F`.
[Coder result](../../.codex-artifacts/task371-utf-lifecycle-fence-poc-20261118/Result.md).
Earlier compile diagnostics were overwritten by the initial unnumbered logger; the evidence limitation is
disclosed in Preparatory-Failures.md and is not reconstructed as original raw evidence.
Independent verification reproduced 27/27, zero build warnings/errors, checked the official archive and
20 selected source members, and confirmed all 74 sealed files unchanged. It found F1/P2: BeginReload
from Idle left the model Idle, allowing maintenance grant or a test entry during reload. This is an
authored-model defect, not evidence of a deployed product failure. Original reload control covered only
an active run. [Independent review](../../.codex-artifacts/task371-utf-lifecycle-fence-verifier-20261118/REVIEW.md).
The original Coder repaired only this branch in a new root: BeginReload now enters ReloadPending from
Idle too; RecoverReload remains Unknown with no new rearm. Red evidence passes the original 27 controls
and fails the new regression; green passes 29/29, zero warnings/errors. Original 27 bodies remain unchanged.
[Repair result](../../.codex-artifacts/task371-utf-lifecycle-fence-repair-20261118/Result.md).
Repair seal: 84 files, SHA256 `2b2e0707931f5c7f8e47561662adf8d2c96778659983793f4cfa18a0405f9571`.

Independent focused recheck closes F1: 29/29 independently reproduced, zero warnings/errors;
maintenance and all seven model ingress labels reject reload, recovery stays Unknown, and stale release
cannot rearm. Original 74, repair 84 and 27 copied inputs match before/after. Environment restoration
checks pass and the bounded task-owned process query reports zero. This is not global process cleanliness.
[Focused review](../../.codex-artifacts/task371-utf-lifecycle-fence-recheck-20261118/REVIEW.md).
Recheck seal: 64 files, SHA256 `732a70d7bd536107168656685ea8555ef64f1ea41ef2b31278eadc11097cc2af`.
Both Coder and Verifier stopped writing after sealing. Overall remains PARTIAL/UTF_UNQUALIFIED;
this closes the model defect only, not the framework POC acceptance criteria or M3.

Execution disclosure: initial dispatch requested model gpt-6.1-sol and reasoning high with a full-history
fork, contrary to the declared no-override inheritance policy. Actual backend metadata is unavailable;
do not claim the override took effect or that this historical dispatch conformed. Subsequent Verifier uses
native inheritance with no override. This disclosure does not alter the sealed source or execution evidence.

Coder records actual model/reasoning metadata availability, changed evidence files, commands, warnings/errors,
state-machine controls, resource cleanup and exact limits. Verifier returns one bounded verdict. No result may
enable product READY or change `testing=unknown` without a separately authorized integration task.

## Next

F1 repair/recheck are closed. Actual UTF ingress/completion hooks and cross-process durability remain
unimplemented, so retain unknown. [Next isolated real-source scope](../../.codex-artifacts/task370-module-handoff-20261118/Next-Slice.md)
is prepared under M3, not dispatched. Do not patch official UTF or ResDB within this card.
