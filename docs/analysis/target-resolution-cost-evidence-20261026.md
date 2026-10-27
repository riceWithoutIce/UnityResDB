# 目标解析成本：已有证据整理

日期：2026-10-26。只读汇总，不授权代码修改或异步 Resolver 实现。

## 已有可用数据

### TASK-164 生成输入存储比较

从 `task164-inplace-result-storage/attempt-b` 的 12 个 A/B 结果读取 `Metrics.ValidationBreakdown`：

| density | 样本数 | TargetResolution 平均 | Validation 总计平均 | WriterOperation 平均 | Combined 平均 |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 4 | 485.8 µs | 47,494.8 µs | 453,909.8 µs | 0.520 s |
| 2 | 4 | 3,922.5 µs | 84,636.2 µs | 661,120.8 µs | 0.810 s |
| 64 | 4 | 89,717.0 µs | 794,971.8 µs | 2,872,390.2 µs | 3.910 s |

在这组生成数据中，目标解析随引用密度增加，但仍只是候选验证的一部分；density=64 时约占验证总计的 11%。Writer 操作时间明显更大。

该数据是 Harness 生成输入，不能外推真实 ZT 或完整重建，也不能作为生产优化收益证明。TASK-164 本身的功能比较通过，但没有性能继续信号。

### TASK-125 / 代表性阶段证据

TASK-125 的多文件验证记录显示，单次候选验证约 12–13 ms，TargetResolution 约 2.3–2.6 ms；
这同样说明目标解析是可单独观察的子段，但没有显示它超过 Writer 或候选构建的关键路径。

TASK-012 的代表性人工完整运行中，`candidate_validation` 为 17.3048 ms，占 Worker 1.44%；该证据没有更细的 TargetResolution 拆分。

## 当前判断

现有数据支持三点：

1. TargetResolution 的成本随引用/密度增长，值得保留独立观测；
2. 在已有生成数据中，它没有成为比 Writer 或 candidate_build 更明确的主瓶颈；
3. 目前没有证据支持把它提前到 Parser 热路径或拆成异步 Resolver。

因此继续保留“候选验证前批量补全”作为基线。若后续真实代表项目的 `validation.target_resolution` 在端到端关键路径中占比明显升高，再设计异步方案；当前不修改状态机。

