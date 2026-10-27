# TASK-171：Provider core 成本归因能力检查

日期：2026-10-26。
状态：用户已确认先执行归因能力检查，进入本会话 Coder → 稳定快照 → 只读 Verifier；尚无构建、采集或资源副本解析结果。

本轮确认：用户在两张任务卡对齐后回复“好的 那我们先归因”。执行范围为本卡的生成数据阶段；真实副本阶段仍不准入，TASK-172 仍为设计审查稿。

## 问题与唯一目标

TASK-170 已处理部分的 Provider core 累计 elapsed 为 1705.740 秒；它不是函数级 CPU，且不能与并行墙钟直接相加。先确认现有本地工具能否为当前 Provider 提供比 TASK-154/155 更有用的热点证据，再决定是否值得做新的副本采集。此任务不优化 Provider，不改变普通资源两路基线。

依据：`docs/analysis/provider-core-attribution-and-ordinary-resource-concurrency-freeze-20261026.md`、`.codex-artifacts/task170-bottleneck-analysis/report.md`、`docs/tasks/TASK-154-yaml-parser-cost.md`、`docs/tasks/TASK-155-trace-method-identity.md`。

## 能力边界

现有 dotnet-trace 10.0.750501 与 TraceEvent 3.1.23.0 可以复用其已封存身份；不下载、全局安装、查符号服务器或增加系统级 ETW/WPR 捕获。

旧 SampleProfiler 证据是 managed thread residency，不能仅凭方法名称识别率提高就变成 CPU 时间。旧 allocation tick 是估算分配权重。TASK-155 六窗口约半数 residency 无法分类，且整个 trace 有丢失事件。不得重跑同样工具后承诺输出扫描、Scalar、校验各自的 self CPU 百分比。

本任务允许三类结论：

1. 方法热点与分配上下文有新增、可核对的证据，但精确 self CPU 仍未知。
2. 仅能获得 Provider 调用整体 elapsed、进程 CPU、分配和 GC；内部分类证据不足。
3. 工具能力没有新增信息，建议停止重复采集并返回工具选择讨论。

任一结论都可以构成本任务的有效交付；不得为取得“归因成功”而强行分摊未知成本。

## 本轮执行范围：仅生成数据

批准后使用本会话一名 Coder，稳定封存后进入一名只读 Verifier。当前任务不自动进入真实副本诊断。

允许修改 Harness 诊断代码、分类规则、独立 trace reader、guarded runner 的窄接线。复用 `YamlParserCost.Common.ps1`、`YamlParserCostTraceReader.cs`、`YamlParserCostRules.cs` 和现有 Provider 调用入口；新增文件使用 TASK-171 独立命名。生产 Provider、YamlDotNet、引用语义、Bridge/Queue/Writer、普通路由及大文件策略保持原实现。诊断文件若进入公共项目，必须由现有 Harness 编译隔离机制排除生产执行路径。

不在每个 YAML 事件上添加 Stopwatch。只允许固定数量的调用边界时间戳、现有计数器及采样；不保留完整事件对象列表。

生成检查必须包含：

- 确定的扫描/Token、事件、结构校验、引用投影分类控制；错误 module、同名前缀、未知方法不能被误认。
- leaf、caller、unresolved、missing 分区；各自分母和总和一致。inclusive 单列，不求和。
- PID、进程创建时间、RunId、nonce、输入哈希及采集窗口绑定；窗口外事件排除、身份漂移拒绝。
- 已知丢失与无丢失输入控制；GC 事件、进程 GC 次数、估算分配权重分别报告，不互相替代。
- Material 重复 data 与值属性、Animation 值密集曲线、普通重复键拒绝、引用存在/不存在及失败取消语义。沿用既定规则，不放宽校验。
- 同一生成输入、当前 Provider 二进制和 streaming sink，观测关闭/开启各调用一次；顺序事件指纹、引用结果、错误与终态一致。哈希串行化规则、排序和异常字段在 runner 前冻结。

固定一次生成能力 runner，内部按上述顺序执行，不做性能 A/B 矩阵。固定正控输入各采一份 trace；不得依据结果动态增加时长、次数或换输入。具体输入字节、事件数、采样配置与工具哈希由 Coder 在 runner 前的 admission.json 冻结；不得将自动选择参数作为能力通过条件。

能力报告必须回答：相较 TASK-155，新增了什么可验证信息？哪些方法身份仍只依赖 qualified type 占位？是否区分 GC 暂停与 GC 次数？哪些结果仍仅为 residency？若没有新增信息，明确建议不采真实副本。

## 预算、停止与隔离

本草案建议：执行准备累计不超过 1200 秒，最多一次 guarded 准备调用；生成能力 runner 唯一一次、总计不超过 600 秒。预算属于本任务执行上限，不是 Full Rebuild 验收门槛。准备计时从第一条构建/测试命令开始；能力 runner 包括采集、子进程退出、解码和回执关闭。

首个必要构建、语义、绑定或采集失败即停止；超时协作取消并闭合自有子进程。不自动修复重试，不换 RunId 继续；保留首失败并返回用户。预期的负控拒绝需在运行前声明，不算 runner 意外失败。

所有输出、临时文件、构建与缓存置于仓库 `.codex-artifacts/task171-provider-core-attribution/`；子进程必须有归属与退出回执。不挂接已有 Unity/Service/Worker，不结束外部进程。不读 ZT、不启动 Unity、不安装、不 Full Rebuild、不 commit/push、不清理旧证据。

## 后续副本阶段：本卡不准入

候选样本仅为 TASK-153 已封存的三份 AnimationClip：

| 副本 | 字节 | SHA-256 |
| --- | ---: | --- |
| sample-0.anim | 17670128 | 59324c2262acf84c23bfae807cc2b273f46fb76800a926687e0c8817c58b9379 |
| sample-1.anim | 17538289 | 688d3e6a0a2b772ebdb35e02a0a62ca70fb5b8b827709313961971bfbe25fe1e |
| sample-2.anim | 13496335 | 4d3bd7316d953c4aa020f1ec032938d382abeb36e3fb5977e340d0e163540595 |

其路径由 `.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/capture-1.json` 至 `capture-3.json` 及原 evidence manifest 绑定。本卡只允许读取这些行政记录；不打开或哈希 raw 副本，也不递归扫描样本目录。表中哈希来自原记录，本次尚未复核资源正文。

能力报告与只读复核完成后，用户再决定是否批准一次副本诊断及其预算/调用数。若进行，优先 isolated 单 Provider 取样，用于定位调用内部机制；这不等于生产两路吞吐比较。三份偏置 Animation 样本不能代表 Scene/Prefab/Material，更不能代表剩余未处理资源或整工程收益。

## 稳定交付与审核

交付任务范围源码清单、构建身份、输入与工具身份、命令/预算台账、原失败、能力判定、未解析/loss 分母、进程闭合、稳定源码与证据哈希。

Verifier 只读稳定源码副本和已声明的 JSON/log/manifest/report；不重新构建、采集、解码 trace 或解析资源。Findings 一次性返回用户，修复与否由用户决定；复审仅针对原 finding 及紧邻回归。

分别报告 Functional、Evidence 和 Attribution 状态。Unity、真实资源新采集、Full Rebuild、发布和性能验收均为 NOT RUN。
