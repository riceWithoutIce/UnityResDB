# TASK-378：UTF Player/native 验收准入准备

## Status

`BLOCKED / LIVE_AUTHORIZATION_PENDING / NO_PRODUCT_INTEGRATION`。

- Parent / authorized stage: `TASK-370 / M3 UTF lifecycle fence`
- Owner: M0统筹；只读边界映射由长期 `UnityResDB M3 测试生命周期` 会话提供

## Execution Profiles

- Execution mode: `session`
- Coder: `none`
- Verifier: `resdb.verifier.standard`
- Reasoning: inherit the owning M3 session at dispatch
- Selection reason: this is a read-only live-acceptance preparation; no implementation writer
  is authorized and no product/Unity effect is included.

## Objective

基于 TASK-377 的 managed Player/remote 结果，准备真实 Player/device/native connection/
reload 验收所需的精确准入、身份绑定、预算、证据和首异常停止条件。明确哪些步骤必须
用户确认并占用共享桌面或改变外部进程，哪些可先只读核对。不得把 managed fixture
或 source map 当作真实 Player 验收。

## Read-only scope

- 核对当前 UTF 1.1.33 官方入口、已安装包/runtime 版本、目标 Unity 版本和 Player
  target 配置所需的事实；发现版本/身份不一致立即停止。
- 形成真实 Player/device、原生连接、domain reload、场景恢复、worker/claim/receipt
  settlement 的准入清单和证据矩阵。
- 指定一条单一 target、一次有界尝试的流程：preflight → admission → launch → remote
  completion → reload/restore → terminal/query；不自动重试、Recovery、Full、切换端点
  或接管桌面。

## Explicit non-goals

不启动 Unity/ZT/Player/device，不调用 MCP/Service，不安装或修改 package/runtime、
Assets、Packages、ProjectSettings，不执行 BuildPipeline、原生连接、domain reload、
Recovery/Full、worker 发布/查询、桌面输入、进程终止、网络或版本库发布。

## Gate and escalation

只读结果必须列出：精确 Name@hash/路径/Unity 版本、包/runtime 绑定、target/device 身份、
正式工具与 scope、预算、共享电脑占用范围、首异常 STOP，以及哪些步骤需要用户明确同意。
真实现场尝试属于新外部影响；本卡不等同于该尝试授权。若准入信息缺失，保持 `BLOCKED`
并回报缺失决定，不猜测或替代。

## Next

准入报告完成后返回 M0。只有用户明确授权真实现场尝试，且所有准入项通过，才建立新的
现场证据根并执行一次有界 Player/native 验收；否则保持只读准备状态。

## Result

只读准备已完成，但现场准入为 `BLOCKED`。当前没有绑定的 live `Name@hash`、项目路径、
Editor/runtime、target/device 或连接身份；TASK-377 fixture 与 harness 不可替代。官方
remote payload 没有 session/owner/epoch，`UnlockReloadAssemblies` 不证明 native reload，
active-scene-path 恢复不覆盖 dirty/unsaved/additive 场景，`DisconnectAll` 还要求排除外部连接。
后台只读核对已找到候选 ZT `F:\work\ZT\Client` 和 Unity PID `20556`，但发现
`manifest.json` 声明 UTF `1.1.33`、`packages-lock.json` 解析 `1.4.6`、PackageCache
实际为 `1.4.6`，与隔离基线不一致；未修改或重启该项目。后续已从实际 Collections
`2.5.7/package.json` 确认其明确依赖 UTF `1.4.6`，不能把该解析结果认定为缓存错误，
也不能只改 lock/cache。用户选择 `1.1.33`，先保留隔离验证基线；ZT 应用该版本前需要
评估 Collections 及其依赖兼容性。只读准备无需关闭 ZT，不直接降级或启动 native 验收。

- [M0 closeout](../../.codex-artifacts/task378-coordinator-closeout-20261118/Result.md)
