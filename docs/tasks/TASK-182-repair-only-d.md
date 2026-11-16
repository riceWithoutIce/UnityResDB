# TASK-182 — D：补齐 Attempt C Harness 准入接线

日期：2026-10-28。状态：`FAILURE_STOP / STATIC_CHECK_FAILED`。

依据：用户已授权处理 Attempt C 的 `ADMISSION_BLOCKED`。Attempt A 的无效失败和
Attempt C 的准入证据继续保留；Repair B 的静态 PASS 仍只作局部参考。D 不恢复真实
副本运行，不读取 Animation/.meta，不构建、不启动 Provider/Unity/WPR，不导入历史结果。

## 只允许修正的五项

1. **调用取消边界**：Task182 C# 入口为默认和候选分别创建 linked
   `CancellationTokenSource`，每次最多 280 秒，并把取消原因/调用序号原样写入 raw；
   候选只有默认成功且生命周期闭合后才可调用。
2. **独立 runner 护栏**：Task182 selector 为自有 runner 建立独立 600 秒 watchdog，
   不把准备时间混入 runner 预算；到期先取消，退出后才闭合 receipt。准备阶段仍由外层
   `HardTimeoutSeconds=900` 管理。只允许确认归属的 Task182 子进程清理。
3. **工作集护栏**：Task182 selector 对唯一 runner 进程采样 Private/Working Set，
   4096 MiB 超限即取消并记录 guard；该护栏只属于测试入口，不能改写生产配置或把
   `MaxBytes` 当作替代。
4. **独立候选预期**：在任何候选调用前，由固定输入形状和预先写入的 plan 生成/校验
   独立 `expected_deferred_fields`（不得从 candidate result 反推）；比较同时验证顺序、
   identity 和前缀。
5. **候选终态与输出绑定**：显式验证候选 FileStarted/terminal、ProviderSuccess、
   `Complete/complete`、OccurrenceCount/FactCount/DiagnosticCount、BatchCount 与
   `CanCommit` 之间的关系；selector 输出必须位于
   `.codex-artifacts/task182-sealed-animation-comparison/attempt-d/<RunId>/`，不再写
   attempt-a。所有当前 executed/imported/pending 由本次 RunId 产生。

## 边界

- 只改 Task182 C#、Task182 selector 的 PowerShell 接线和本任务行政证据；不改默认
  Provider、候选策略、Yaml parser、registry、adapter 或生产路由。
- 只运行一次静态/源码检查，验证五项实现与边界顺序；不 restore、build、runner、
  Provider，不读取样本或 `.meta`。静态检查发现首个必要失败立即停止。
- 新 repair RunId，repair 预算≤900秒；不承诺 Attempt A/C 的预算余额，不覆盖旧证据。
- 不允许用正则命中 plan 元数据冒充机制检查；静态检查必须定位实际代码/参数。
- 修正交付稳定后，原只读 Verifier 只复核这五项和紧邻边界；真实 Attempt E 需要用户
  另行授权、新 RunId 和新的运行预算。

## Repair D Attempt — 首个静态检查失败

- RunId：`task182-repair-d-20261028T073600Z`；修正预算≤900秒。
- 已按授权只修改 Task182 C#、Task182 selector PowerShell 接线；未 restore、build、
  runner、Provider，未读取 asset/meta，未启动 Unity/WPR/ZT。
- 唯一静态检查通过 PowerShell parser、linked 280秒取消/序号、默认先于候选、600秒
  selector watchdog、Private/Working Set 4096MiB、独立 DeferredFields 写入顺序、候选
  lifecycle/count 检查及 attempt-d 输出路径的源码定位；但 `deferred_identity_order`
  检查失败，故按首个必要失败停止。不能把其它通过项解释为 D 完成，也不再修正或重试。
- 计数：`static_executed=1`、`restore=0`、`build=0`、`runner=0`、`provider=0`、
  `samples_read=0`、`imported=0`。
- 原始检查：`.codex-artifacts/task182-sealed-animation-comparison/repair-d/task182-repair-d-20261028T073600Z/static-check.raw.json`。
- 失败后仅执行行政封存；保留起止 ticks/frequency、前后 hash、stable-source/manifest、
  coder-report 和 timing-final。任何进一步修正或 Attempt E 需要新 RunId 和用户授权。
