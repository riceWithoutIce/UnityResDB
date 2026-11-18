# TASK-377：UTF Player/remote 托管生命周期切片

## Status

`PASS_MANAGED_PLAYER_REMOTE_SLICE / NATIVE_PLAYER_CONNECTION_RELOAD_UNQUALIFIED`。

- Parent / stage: `TASK-370 / M3 UTF lifecycle fence`
- Coder/Verifier owner: persistent `UnityResDB M3 测试生命周期`
  (`01a1ec91-8fb2-7431-8d00-71175c823b83`)

## Execution Profiles

- Execution mode: `session` (the user-approved persistent M3 module conversation)
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Reasoning: inherit the owning M3 session at each role dispatch
- Selection reason: preserve the already established single-owner UTF lifecycle history;
  no competing writer is introduced.

## Objective

在 TASK-376 已封存的 PlayMode 托管链之后，验证 UTF 1.1.33 的单一 target
Player/remote 管理生命周期，并把维护排他、持久 token 和 Unknown fail-closed
语义贯穿 PlayerLauncher、RemoteTestRunController、远程消息、heartbeat、quit、
Disconnect、postbuild 和 context restore。当前只建立 managed slice，不把 fixture
当成真实设备、Player 进程、原生连接、domain reload 或场景重建验收。

## Source boundary

入口链为 `ExecutionSettings.PlayerIncluded()` → `TestJobRunner.GetTaskList()` →
`LegacyPlayerRunTask` → `PlayerLauncher.Run()`。需映射并执行官方托管方法及其实际
失败/清理路径；不得以 authored labels 或直接终态替代核心 launcher/controller。

## Scope and acceptance

- 单一 target fixture；维护预持有时拒绝 Player admission。
- 覆盖 prebuild、BuildPipeline、launch failure，以及 postbuild/context restore
  failure 保持 `Unknown`。
- 覆盖 `RemoteTestResultSender` 的 run/test 事件、heartbeat 和 Editor 端五类远程消息。
- 覆盖 heartbeat timeout、RunFinished、quit、Disconnect 和 cleanup；本地 job 返回、
  `IsRunning=false` 或单一 callback 不得提前释放排他。
- 所有远程 callback 绑定 session/owner/epoch token；旧 Player/remote 事件不得通知
  successor 或改变 successor durable bytes/revision。
- 保留 TASK-376 及 TASK-375 受影响回归；编译零警告/错误，受控子进程自然退出，
  环境恢复并封存完整 raw、manifest、seal。

## Explicit non-goals

真实设备/Player 进程、BuildPipeline 原生执行、EditorConnection 原生连接、Unity
domain reload、场景重建、真实 worker/claim/receipt settlement、M2/M4 消费、M3
overall、READY、M5、产品源码/安装包、Unity/ZT/MCP/Service、Recovery/Full、桌面和网络。

## Authorization and evidence

沿用 TASK-370 的隔离开发授权：只写新的 `.codex-artifacts/task377-*` 证据根及本任务
卡；不改产品、Packages、ProjectSettings、旧 evidence roots 或现场状态。Coder 单一
写入，冻结后独立 Verifier 只读复现；任何 native boundary 保持 `Unknown` 并明确报告。

## Gate

- Functional hard gates: real managed Player/remote path exercised; admission, token,
  timeout, quit/disconnect and cleanup fail closed; stale events leave successor unchanged.
- Functional verdict: `PASS` only for the exercised managed slice; otherwise `BLOCKED` or
  `INCONCLUSIVE` with first failure preserved.
- Evidence status: `COMPLETE` only after independent review and stable seal.

## Next

完成本片后，另立真实设备/Player/native connection/reload 验收片；在此之前不得把
Player/remote managed PASS 升格为 M3 overall、READY 或启用 M5。

## Result

独立复核 **46/46**、零警告/错误，包含 TASK-376 的 38 项回归；Coder 203 项覆盖和
独立 review 130 项 manifest 覆盖均已封存。实际托管 Player/remote 入口、五类消息、
sender/heartbeat、timeout、quit/disconnect、postbuild/context restore 和 stale-token
路径均已执行。正常 Player 完成保持 `Unknown`，因为 native Player/connection/reload
及 worker settlement 未验证。

- [Coordinator closeout](../../.codex-artifacts/task377-coordinator-closeout-20261118/Result.md)
- [Independent review](../../.codex-artifacts/task377-utf-player-remote-lifecycle-review-20261118/REVIEW.md)
