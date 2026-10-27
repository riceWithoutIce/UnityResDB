# Writer 与队列成本：已有证据整理

日期：2026-10-26。只读汇总，不授权 Writer 重构或参数调优。

## TASK-164 生成数据

从同一组 12 个 A/B 结果读取 Writer 和队列指标：

| density | 样本数 | WriterOperation 平均 | BackpressureWait 平均 | Transaction 平均 | Commit 平均 | Queue high-water |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 4 | 453,910 µs | 364,575 µs | 10,452 µs | 28,108 µs | 8 |
| 2 | 4 | 661,121 µs | 521,513 µs | 15,186 µs | 41,044 µs | 8 |
| 64 | 4 | 2,872,390 µs | 1,858,203 µs | 39,698 µs | 126,299 µs | 8 |

同一数据中，目标解析最高密度平均约 89.7 ms；Writer 操作约 2.87 s，队列背压等待约 1.86 s。
这表明该生成负载的主要局部信号在 Writer/队列供需，而不是 TargetState SQL 更新。

## 解释边界

- `WriterOperationMicroseconds` 是 Writer 操作包围时间，包含当前实现的事务和数据库工作；不能与 `BackpressureWaitMicroseconds` 直接相加为端到端墙钟。
- Queue high-water=8 只说明达到配置容量，不能单独证明 Writer 是唯一关键路径；需要和 Provider 供给、Parser 并发及墙钟一起看。
- 这是 TASK-164 Harness 生成数据，不代表 ZT 或完整重建的生产比例。

## 设计方向

当前更值得讨论的是：

1. Writer 批量是否与事实大小和资源完成边界匹配；
2. Provider/Bridge 是否因单 Writer 消费速度形成背压；
3. 事务提交和索引维护是否可在不改变发布契约的前提下降低频率；
4. 是否能把部分非关键投影延迟到候选验证前，同时保持 `reference_evidence` 和源资源终态闭合。

不建议现在直接增加 Writer 并发或拆 SQLite 写入者。SQLite 单 Writer 是当前一致性边界，先用代表项目数据确认背压是否处于关键路径。

