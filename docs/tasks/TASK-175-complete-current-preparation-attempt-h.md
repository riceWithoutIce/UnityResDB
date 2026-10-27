# TASK-175：完整当前采样准备 attempt-h

日期：2026-10-27。状态：用户已批准并完成原 Coder 与原只读 Verifier 流程；准备 PASS，两个原 finding 在准备验收范围关闭，无新增 finding。真实管理员采样尚未授权。此卡替代 g 的不完整后续准入方案，不改写 f/g 封存结果。

## 目标与完成条件

一次完成实际运行根的依赖部署、本轮 S01—S20 直接检查、同一冻结管理员入口的双门槛接线。关闭 F175-CAPTURE-F-1 的部署缺口与 F175-G-ADMISSION-1 的准入遗漏；不再拆出历史结果导入任务。

准备通过必须同时满足：

1. Host 实际读取的 `TASK173_ROOT/input-plan.json` 已部署在 h 根，入口检查和 launch/frozen manifest 绑定同一个绝对路径、长度与 SHA-256；运行必需的其他明确文件也存在且符合冻结身份。
2. h 的 S01—S20 按原顺序各直接执行一次，executed=20、imported=0，原断言不变，无 NOT_RUN 或失败。结果、逐案原始身份、编排实现和入口消费关系均属于本次准备。
3. 准备入口与未来管理员入口调用同一当前校验实现；管理员入口在创建 runtime 或启动任何 Host/WPR 之前，同时拒绝部署不完整、绑定漂移、当前控制缺失/失败及已存在的 runtime 输出根。不能用其中一个门槛替代另一个。

这只表示静态部署和当前替身编排准入通过。Host 真实端到端路径、Provider 方法覆盖、WPR 采样与 CPU 归因仍为 NOT_RUN，需后续独立授权。

## 新身份与唯一输出

- 根：`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-h/`。
- 准备 RunId：`task175-preparation-h`；未来采样 RunId：`task175-provider-h`。
- 新 nonce、新命名 instance；唯一未来输出为 h 下 `runtime-capture-h/`，本次准备不得创建该目录。
- 不补写 f/g，不复用旧 runtime、PID、创建时间、窗口或 receipt。目标文件与输出位置均显式绑定，不做目录扫描、最近成功或父目录 fallback。

## 允许的实现输入

所有下列路径均相对于 `.codex-artifacts/task175-generated-provider-oncpu-attribution/`。它们是明确的实现文件，不是历史测试结果或历史运行准入；不得递归追溯它们的历史 PASS。

- f 的 `Task174.Generated.ps1`、`Task174.Orchestration.ps1`、`Task174.RuntimeAdapter.ps1`、`Task173.Common.ps1`、`Task173.Cpu.wprp`、`Assert-Task175CurrentControls.ps1`、`Invoke-Task175-F.ps1`、`Run-Once-Administrator.ps1`：复制到 h 后仅适配本次根、运行身份、输出与双门槛接线。共用编排和原 S01—S20 断言不改。
- g 的 `Assert-Task175CaptureG.ps1`、`input-plan-deployment.json`、`Run-Once-Administrator.ps1` 仅供理解已修好的部署检查及记录形状；不复制 g 的部署 receipt 或 READY 为 h 准入。部署检查可窄适配/组合到 h，不新增通用继承框架。
- c 的 `input-plan.json`：复制到 h 根。预期197 bytes，SHA-256 `e50d4a94457df0a12b3dc5783f9d04286fb9bdd78000d2a04f5d2e6fea03392a`；记录来源和目标的实际路径、bytes、hash，内容仍为既定 Animation 输入、预热1次、窗口内16次、0 facts。
- c 的 `graphs/low/bin/Release/net10.0/win-x64/UnityResDB.UnityYamlProvider.Harness.exe`、同目录 host DLL 及其既有运行依赖，和 `reader/bin/Release/net10.0/win-x64/Task175.Reader.dll` 及其既有运行依赖：使用明确文件集合和冻结实际字节，不重建。以 f 的 `launch.json` 明确依赖清单为枚举参考，不接受其测试状态；在 h 重新核对每项真实文件并生成当前 binding。Host/Reader 路径可继续为明确 c 产物路径，`TASK173_ROOT` 必须为 h。
- f 的 `Task175.Host.cs`、`Task175.Reader.cs`、`Task175.Rules.cs`：只读实现输入和未变保护，不修改 Host/Reader/Provider。

Coder 先建立封闭 source-provenance，列出实际使用的上述文件及运行依赖的绝对路径、用途、bytes、hash；只读比较 f/g 已有明确绑定值与实际字节，若不符即停，不重新指定 expected 来掩盖漂移。身份/路径适配的脚本差异逐项说明。不得读 d/e prior-control、旧20项结果或旧 READY 填充当前检查。

`historical_reference_used=false` 在本卡专指没有导入历史执行结果；实现来源另在 source-provenance 明示，不声称实现从零编写。当前准入对象唯一，为 h 本次 receipt。

## 固定执行顺序

1. 在 h 内完成部署、脚本适配、source-provenance、launch 和冻结输入清单。所有源码、配置、命令与依赖身份先冻结；准备结果不反向进入自身输入 hash，避免循环绑定。
2. 唯一 guarded 准备调用先核对实际部署与冻结身份，再调用共用编排 S01—S20 各一次；逐案保存 raw、ledger、进度和原始错误。真实 WPR/Host/Provider 调用必须为0。
3. 生成当前结果与 receipt；准备入口对本轮内存 receipt、未来管理员入口对 h 本地 receipt，调用同一双门槛校验。运行前检查计划存在、内容/bytes/hash、所有明确依赖、唯一当前20项结果/身份/实现绑定和 runtime 不存在。
4. 保存 owner/命令身份、stdout/stderr、退出/输出闭合、原失败保留和本次稳定 seal。冻结后的脚本/命令/hash不得再编辑；生成结果与封存报告另列输出。
5. Coder 稳定交付后，原只读 Verifier 只复核两个既有 finding、当前20项直接结果、双门槛接线及紧邻身份/保护/闭合。不得启动脚本重跑、扩大全面审计或直接派修。

## 预算与停止

历史准备采用已有保守登记：f 后56.8717499秒，加 g 外层0.6393201秒为57.5110700秒。这不是可独立复核的精确全历史耗时；d 覆盖日志的不确定性继续披露。f 真实失败外层3.7128801秒属于独立真实运行记录，保留且不伪装成未运行。

h 唯一 guarded 准备上限1140秒，沿用原准备1200秒的保守登记口径，不新增或重置预算。另从 h authoring 开始记录单调墙钟至封存，分别报告源码准备、guarded 与报告时间，不再把 guarded deadline 宣称为覆盖全部工作。若无法接受或实现上述口径，执行前停止，交用户决定；不自行换更宽口径。

首个必要失败立即保存并停止，余项 NOT_RUN；不修复、不改 hash/断言、不重跑、不换 RunId 继续。若已有20项检查自身失败，只报告 finding，不能通过部署 PASS 宣称整体 READY。若唯一 guarded 尚未开始便失败，runner=0 也不构成自动重试授权。

## 范围保护与下一关

不重跑43项、六对 Provider 语义或构建；不读 ZT/raw 样本，不启动 Unity/Service/MCP，不做 Full Rebuild，不修改生产 Provider/Parser/并发/默认行为，不下载或访问在线符号，不终止外部进程，不提交或推送。新增文件、缓存和输出限仓库内。保护范围沿用既有明确文件集合并记录，不递归扩展全仓历史审计。

receipt 明确 executed=20/imported=0、当前 S01—S20 实际结果与调用计数、部署绑定、当前入口校验结果以及所有真实调用 NOT_RUN。失败如实保留实际计数，不提前写成功状态。

通过独立复核后，才申请新的单次真实管理员采样授权；本卡不授权 UAC、WPR、Host 运行或 decode，也不沿用 f 的采样授权。后续仍为单实例/单 ETL/一次本地 decode、总≤600秒、30秒内请求 stop、独立 stop≤120秒及既定有限命名清理边界；不追加测量轮数。

## 已执行结果

h 本轮 S01—S20 直接20/20通过、imported=0；准备与管理员入口共用当前双门槛校验，并在创建 runtime 前检查。102项seal、22项冻结、45项launch binding、49条保护记录独立复核一致；输出闭合，未来 runtime 不存在。原路径问题仅在部署/静态接线等级关闭，管理员入口端到端仍未运行。

唯一 guarded 内部1.4713069秒、外层1.9245123秒；authoring至seal预写单调608.160646秒，不含最后seal写入尾部，不是Provider性能数据。历史保守runner登记59.4355823秒，仍非精确全历史成本。

seal SHA-256 `4a16f68fd52998f6462d604a0ab45080379c032562cad1119202a50267a707f1`。详细证据见 attempt-h/report.md 与 attempt-h/verifier-review.md；本次开发和限定复核均已停止。真实 Host/Provider/WPR/Reader/管理员入口调用均0，CPU归因 NOT_RUN。
