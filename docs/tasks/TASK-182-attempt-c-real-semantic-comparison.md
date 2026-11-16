# TASK-182 Attempt C — 单份封存 Animation 真实语义对照

日期：2026-10-28。状态：`ADMISSION_BLOCKED / NO_FORMAL_ENTRY_INVOCATION`。

父任务：TASK-182。Attempt A 是 `INVALID_AFTER_STOP_BOUNDARY_VIOLATION`，其证据不作为
当前准入；Repair B 仅为 `PASS_REPAIR_STATIC_ONLY`，不包含编译或运行验收。Attempt C
是一次全新的真实副本运行，不能导入 A/B 的执行结果、计数、预算余额或 PASS。

## 固定输入与入口

- 唯一输入：封存 `.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/sample-2.anim`
  及同名 `.meta`；运行时重新验证预期字节、SHA-256 和 GUID。
- 不读取 ZT 原工程，不复制样本正文到报告，不使用符号链接、junction 或 reparse path。
- 唯一启动宿主：
  `C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/native/powershell/pwsh.exe`。
- 参数固定为 `-NoLogo -NoProfile -NonInteractive -File`，selector 为
  `focused-task182-real-sample`，使用当前 `Run-Contract-Tests.ps1`；不得 manual-build、
  Windows PowerShell 探查、备用宿主或自动切换。
- 入口先通过 TASK-182 专属 PS7/Core guard，再加载 Common、locked restore、Harness build、
  必要的 Production 隔离 build，随后才启动唯一 runner。

## 唯一执行矩阵

Runner 串行执行且只执行两次 Provider：默认 `UnityYamlReferenceProvider` 一次，显式
`UnityYamlSemanticCandidate` 一次。两者使用同一逻辑路径、GUID、source hash、BuildEpoch、
registry/schema identity 和 `(1, 1000000)` FactBatchLimits；不预热、不重复、不导入历史。

默认成功后才允许候选调用；默认失败时候选为 `NOT_RUN` 并保留默认 raw。候选
`Unsupported`、`Incomplete`、`Invalid` 或任一比较/证据闭合差异都立即停止并记录，不用默认
结果替代、不扩展规则、不切换到 Enrichment 兜底。

每次调用后先保存完整 raw、messages、diagnostics、lifecycle terminal、input seal，再做比较。
比较必须逐项核对有序 Facts、source document/object、field path、行列、target fileID、
serialized type、诊断、identity、BaseStatus/reason、DeferredFields、CanCommit 和
EnrichmentJobCreated。比较不排序、去重、裁剪或豁免字段。

## 预算和停止

- 本 Attempt C 准备累计≤900秒；从新 RunId 开始计时，不承诺 A 的剩余预算。
- 唯一 runner 总墙钟≤600秒；两条 Provider 调用各≤280秒，余下用于比较和闭合。
- Working Set 4096 MiB 是本次自有宿主护栏，不是生产大文件或内存配置结论。
- 首个必要入口、restore、build、输入绑定、Provider、生命周期、语义或证据完整性失败即停。
- 不修复、不重试、不延长、不换样本、不缩减矩阵；正式入口非零退出即停止。
- 到期只清理确认归属的本轮测试进程；不结束 Unity、Sidecar、外部 dotnet 或 VBCSCompiler。

## 证据和验收边界

输出根：`.codex-artifacts/task182-sealed-animation-comparison/attempt-c/<RunId>/`，并保留
现有 validation evidence 根下的 receipt、transcript、SDK/lock ledger、source-inputs、
完整 raw、comparison、timing、stable-source manifest 和源码/二进制 hash。`executed`、
`imported`、`pending` 必须反映本次实际值；历史引用字段明确为 false/0。

目标状态仅为 `PASS / ONE_SEALED_ANIMATION_SEMANTIC_COMPARISON`。即使通过，也只覆盖这份
无外部引用样本的默认／候选语义对照；真实引用型 Animation、Material、生产路由、数据库、
Snapshot/Query、Unity、FullBuild、发布和性能仍为 `NOT_RUN`。

Coder 交付稳定快照后才准入一名只读 Verifier。Verifier 只核对本 Attempt C 的冻结输入、
两次调用和证据，不重跑、不修改、不扩展审计；finding 一次返回用户。

## 新准入

需要用户批准本会话原 Coder 以新 RunId 执行 Attempt C，完成后由原只读 Verifier 限定复核。
本卡不授权其它任务、Unity、WPR、ZT、安装、提交或发布。

## Attempt C 当前准入结果

- RunId：`task182-attempt-c-20261028T072114Z`，新epoch已登记。
- 按授权先只读核对当前实际入口。发现冻结条件缺项，未调用正式入口，未restore/build，
  未执行runner或任何Provider，未读asset/meta；`executed=0`、`imported=0`、`pending=2`。
- 当前PS7/Core早期guard、固定pwsh存在、long输入上限与原restore→build顺序可以静态确认。
- 当前Harness两次Provider均传 `CancellationToken.None`；plan仅写出280/600秒数字，没有
  每调用280秒取消实现，脚本只有包含准备耗时的通用HardTimeout，没有独立600秒runner护栏。
- 当前脚本未实现4096MiB Working Set监控。MaxBytes是输入大小限制，不能作为进程工作集护栏。
- 当前比较未建立独立DeferredFields预期；只输出候选实际DeferredFields，也未显式验证候选
  消息的lifecycle终态、occurrence/fact/diagnostic计数或Complete reason。
- 当前输出仍绑定 `attempt-a`，不是本卡的`attempt-c`；传入的evidence路径位于外部任务目录，
  仍受 `paths.AssertOwned(evidence)` 检查，但没有本次实际接线验收。
- 一次准入辅助静态检查原始结果保留。该辅助检查的`per_call_cancellation_280`命中plan字段名
  而误报true，不能当作机制通过；上述实际源码语句优先。没有因误报再执行或重跑检查。
- 结论为`ADMISSION_BLOCKED`，不是资源/候选语义失败，也不是编译、性能或真实对照结论。
  所有必要缺项先返回用户决定；本轮不自行补实现、不降要求、不试跑。
- 证据根：`.codex-artifacts/task182-sealed-animation-comparison/attempt-c/task182-attempt-c-20261028T072114Z/`。
