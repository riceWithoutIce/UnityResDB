# Provider core：低开销观测与 CPU 归因方案筛选

日期：2026-10-26。状态：只读筛选与后续设计建议，未准入新的 POC 或采集。

用户在 TASK-171 结果后回复“ok 同意”，继续对齐低开销观测、方法身份与 CPU 采样方案。当前没有新子agent、安装、构建、trace 或 Full Rebuild。

## 问题与现有证据

TASK-170 指向普通 YAML Provider core 累计成本集中，但其 elapsed 不是函数 CPU。TASK-171 attempt-b Functional PASS、Evidence PARTIAL、self CPU INCONCLUSIVE；原 F1 已关闭，只读复审无新增 finding。

TASK-171 使用的当前 Provider + 完整事件 fingerprint 在六组语义对照中一致，但 trace 只有405个 managed residency样本，其中317个上下文未知、88个已识别上下文均依赖placeholder module；whole-trace loss3992。这个结果不支持扫描、Scalar、结构校验、投影的 CPU 排序。

定点检查另确认：

- `Task171Generated.Invoke` 调用 `AnimationSampleDiagnostic.RunProvider(..., full: true)`；后者启用 `FullDiagnosticFingerprint` 和 document summaries。该路径包含逐事件诊断工作，不能作为生产基线。
- 该 trace 的 admission 固定 `buffer_megabytes=1`，同时收集 SampleProfiler、Runtime GC keyword与标记。官方文档说明缓冲溢出可通过增加buffer或减少事件缓解；本次未证明3992个loss的具体来源，也不能将增大buffer当作已验证修复。
- 一个短调用的有限样本不能稳定解释细粒度方法占比；后续应预先固定足够的生成工作批次，而非按采样结果临时追加轮数。
- “未知分类”“方法名称无法还原”“仅有占位module”“caller-only”是不同维度，必须分别统计；不得通过扩大类型匹配规则强行消除未知。

## 候选比较

| 方案 | 能回答什么 | 本机与分发 | 边界、成本与维护 | 本次建议 |
| --- | --- | --- | --- | --- |
| A：现有调用边界 + 关闭完整事件fingerprint的生成 Harness | 调用墙钟、进程CPU、分配、GC次数；验证观测是否增加工作 | 已有Provider/Harness，无新依赖 | 仓库独立输出；不可从总CPU推导方法CPU；保留sink开销说明 | 作为后续采样的共同基线 |
| B：精简 EventPipe | managed线程栈驻留上下文；在独立分配诊断中观察估算分配热点 | 已封存dotnet-trace/TraceEvent，可复用 | 事件、buffer与rundown需明确；低权限、只面向自有child；方法/module恢复仍未知 | 辅助方案，不承诺CPU归因 |
| C：Windows ETW CPU采样 + CLR方法映射，用本机WPR/WPA | on-CPU采样热点；若加入调度事件，可区分Running/Ready/Waiting | 已有wpr.exe与wpa.exe，官方Windows路径 | 需验证权限、会话归属、CLR方法映射和离线导出；系统采集范围不等于事后PID过滤 | CPU主线的优先设计候选，先做准入核对 |
| D：新增PerfView或其他profiler | 可能提供CPU栈和成熟托管解析 | 本轮未核实可复用安装，涉及额外分发 | 新工具身份、维护、输出与权限要单独审查 | 延期，不因当前能力不足直接下载 |

当前无替换Parser或逐事件计时的方案。新诊断必须保持既定Material/Animation上下文与引用语义。

## 官方资料核对

本轮用Chrome读取下列官方页面，研究tab已关闭；没有下载或安装工具。

1. [dotnet-trace](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-trace)：当前文档明确线程栈采样用于估算wall clock；旧cpu-sampling名称有误导性，因为采样不以线程实际CPU使用为条件。buffer说明给出默认256MB及事件丢失的缓解方向。
2. [EventPipe](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/eventpipe)：EventPipe主要覆盖托管/runtime；native CPU、kernel事件需要ETW/perf等系统工具；ETW有额外权限要求。
3. [WPA CPU analysis](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/cpu-analysis)：CPU Usage (Sampled)来自定期CPU活动采样；CPU Usage (Precise)来自上下文切换事件。方法采样权重不是每次调用的精确CPU计时，调度时间也不自动提供方法self CPU。

官方网页可能新于本机固定版本。尤其不能把Linux collect-linux或.NET 10.0.10/11新增功能直接套给当前Windows及.NET10.0.8。具体命令、provider keyword和rundown行为必须按本地版本核对。

本机只读检查发现：

- `C:\Windows\system32\wpr.exe`：10.0.19041.6093。
- `C:\Program Files (x86)\Windows Kits\10\Windows Performance Toolkit\wpa.exe`：11.7.395.48728。

仅确认文件存在和版本；未启动这两个工具、未开始或停止ETW会话。一个额外尝试的官方文档URL返回404，未作为证据使用。

## Windows CPU候选的准入状态

| 检查项 | 状态 | 说明 |
| --- | --- | --- |
| Windows目标支持 | PASS（文档层） | 官方WPA CPU采样模型适用Windows；实际本机profile能力待查 |
| 工具分发 | PASS（已有文件） | 复用已安装WPR/WPA，不新增分发；没有运行成功证据 |
| 自有输出范围 | UNKNOWN | 需把ETL、临时merge/cache、日志全部显式约束到仓库目录 |
| 清理与会话归属 | UNKNOWN | 需核对已有session、唯一归属及失败闭合；禁止无归属的wpr cancel或停止外部session |
| 权限与采集范围 | UNKNOWN | 需明确当前权限和kernel采集范围；不把离线PID筛选描述成采集时只记录该PID |
| 排除与结果边界 | 设计要求 | 只分析自有PID+创建时间和固定窗口，不输出其他工程明细；系统侧收集边界另行明确 |
| .NET方法身份与离线解析 | UNKNOWN | 需CLR JIT/loader/rundown等方法映射证据，不能只靠托管PDB或已有WPA推定可解析 |
| 安装/网络/符号副作用 | 设计要求 | 先以本地metadata、已有二进制及本地符号为限；不自动访问符号服务器 |
| 相比EventPipe的收益 | PASS（机制层） | 可以区分on-CPU与线程驻留；能否获得足够方法覆盖需独立能力检查 |
| 可重复命令与移除 | UNKNOWN | 尚无冻结profile、导出命令、输入/工具哈希和闭合回执 |

决定：继续集成前规划；尚不推荐直接进入CPU采样POC。先闭合以上UNKNOWN，不能因为工具已安装就跳过准入。

## 共同的低开销观测设计

把语义证明与成本采集分开：

1. 固定生成输入与当前Provider二进制。一次语义检查可以保留完整有序指纹、错误、引用和终态；其时间不进入性能结论。
2. 测量调用关闭FullDiagnosticFingerprint/document summaries，沿生产常规ReferenceExtraction路径。保留必要terminal/计数和固定sink，不在每个事件做序列化或计时。
3. 明确低开销sink仍可能与实际Bridge不同。先对同一输入检查引用结果、错误、终态和既有计数；不能要求关闭指纹后的结果仍含完整事件hash，也不能因关诊断而略过必要校验。
4. 测量边界只在整个预定批次/调用处设置，输入生成、构建、JIT预热和结果序列化分别记账。实际Parser行为、GC和必要读取仍保留；不forced GC、不flush系统cache。
5. 进程CPU包含该child的GC/JIT等线程，不能自动称为Parser线程CPU；开始/结束按同一边界读取。方法层另依CPU样本，按leaf、caller、未知、本地代码和GC分别解释。
6. CPU热点采集优先不同时开启高事件量allocation采样。若之后确需分配归因，独立设计固定采集，不能把CPU/分配/暂停含义揉在一起。
7. 不引入NoInlining、关闭优化或更改GC策略来提高覆盖后仍宣称生产代表性。任何这类机制控制都要与生产形态分开。

## 下一步范围

先只读核对本机WPR/profile、权限、会话归属和CLR方法映射/离线导出路径；不启动profile、不开Unity、无新资源副本读取。若无法在当前边界内做到可归属、可闭合和本地解析，就返回用户讨论，不自动改用新工具。

准入闭合后再写一张独立执行卡：生成数据、低开销调用、固定批次和次数、显式sample/loss/unknown分母、正确性先行、唯一runner、首失败停止及Coder→稳定快照→只读Verifier。预算和具体命令届时冻结，不从TASK-171未用预算继承新授权。

TASK-171原seal和原F1继续关闭；本讨论不是重开全面审核。TASK-172普通资源文件级并发仍为独立设计，不与归因方案混合测量。
