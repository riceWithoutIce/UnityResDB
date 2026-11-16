# TASK-182 — B：限定修正，不恢复真实对照

日期：2026-10-28。用户指令：“我们先修正”。
本轮只修正已报告的编译类型和准备入口问题，保留 Attempt A 全部证据。
状态：`STABLE / PASS_REPAIR_STATIC_ONLY / AWAITING_READ_ONLY_VERIFIER`。

## 允许范围

复用本会话原 Coder 唯一写入，稳定交付后复用只读 Verifier，仅核对原 finding
及紧邻静态检查。新 repair RunId；本轮独立修正/静态复核预算≤600秒，不宣称是原
Attempt A 的剩余预算。历史 PASS 不导入。

1. 将 Task182SealedAnimationComparison.cs 的 MaxBytes 声明改为 long，保留原数值；
   它是输入字节大小上限，不是 Working Set 护栏。不能以此声明4096 MiB运行时护栏已实现。
2. 对 focused-task182-real-sample 增加仅本 selector 的早期 PowerShell 7/Core 检查，
   在加载 Common、分配输出、restore/build之前拒绝其它宿主，不自动切换、探查或重启。
3. 固定将来运行时唯一入口为已经核实存在的
   C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/native/powershell/pwsh.exe，
   使用 -NoLogo -NoProfile -NonInteractive -File 调用现有 Run-Contract-Tests.ps1。
   保留现有 locked restore 后 Harness build 的顺序；不另造 manual-build 或备用入口。
   非零退出后停止，不改参数/换RunId再次调用。
4. 在本轮行政记录中明确 final封存墙钟1187.5694528秒优先于早期记录；
   不覆盖或修补 Attempt A 的原始 receipt、timing、snapshot或旧hash。

## 仅允许的验证

- 一次本轮静态检查：读取源码，验证long常量/上限数值，使用当前 PowerShell 7 parser
  检查脚本语法，核对早期宿主拒绝分支及 locked restore→build顺序。
- 保存前后文件hash、检查结果、原始异常（如有）、实际调用计数与稳定快照。
- 无 restore/build/runner，不读取asset正文或meta，不调用任何Provider；executed=0、imported=0。
- 首个必要静态检查失败即停；不自动修复、重试、不扩大到原未验收Harness的全面审计。

## 未包含的准入

本轮完成只说明具体类型和入口局部修正已静态核对，不代表编译、宿主护栏、生命周期、
DeferredFields、完整输入绑定或真实语义对照已验收。新真实对照须另行明确预算并授权；
不得把此授权理解为恢复原900/600秒运行。
不读取ZT，不启动Unity/WPR，不安装、不提交、不结束外部进程。

## B 稳定交付

- RunId：`task182-repair-b-20261028T070209Z`；本轮独立预算≤600秒。
- 只修改 `Task182SealedAnimationComparison.cs` 的 MaxBytes 类型与数值后缀，以及
  `Run-Contract-Tests.ps1` 的 selector 专属早期 PowerShell Core/7 拒绝分支。
- 一次静态检查通过：long数值不变、当前PS7/Core、唯一固定宿主存在、PowerShell parser
  无错误、宿主拒绝早于Common、locked restore早于Harness build、拒绝分支无自动切换。
- `static_executed=1`、`imported=0`；restore/build/runner/Provider均为0；未读样本或meta。
- 只通过静态限定修正；不宣称类型之外的完整编译或运行护栏已验收。
- Attempt A 最终封存墙钟采用 `1187.5694528` 秒；不修改其旧receipt/timing/snapshot/hash。
- 本轮证据、完整原始检查、前后hash及稳定快照位于
  `.codex-artifacts/task182-sealed-animation-comparison/repair-b/task182-repair-b-20261028T070209Z/`。

后续若另行授权真实对照，唯一入口固定为上述已存在的pwsh.exe，使用
`-NoLogo -NoProfile -NonInteractive -File` 调用现有 `Run-Contract-Tests.ps1`；
只沿原locked restore→Harness build顺序执行，非零即停，不得manual-build或备用调用。
本轮没有调用此正式入口。
