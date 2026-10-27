# Writer 批量与事务边界：当前状态

日期：2026-10-26。只读核对，不授权参数调优或 Writer 重构。

## 当前实现事实

`SingleWriterFactAggregator` 的队列消费者会先收集消息，再创建一个 `AggregatorDatabase.WriterBatch`。
默认事务批量上限为 32 个 operation，硬上限为 64，声明工作量上限为 4 MiB。
Fresh Full Rebuild 还禁止 baseline、producer batching 和 fill timer 的组合，以保持输入与收集边界可解释。

`AggregatorDatabase` 通过 `ambientWriterTransaction` 把同一批次内的 `AcceptIdentity`、attempt、FactBatch、完成和目录消息挂到同一个 SQLite transaction；
批次成功时只提交一次，任意消息失败则回滚整个 WriterBatch。单个 operation 在没有 ambient transaction 时才会自建事务。

因此，当前的“批量”不是单纯的消息数组：它确实降低了提交次数，但也把同一批次的失败回滚范围扩大了。

## 与已有数据的关系

TASK-164 生成数据中 queue high-water 达到 8，说明配置容量被填满；WriterOperation 和 BackpressureWait 同时增长。
这不能单独说明应该把容量或事务上限调大，因为：

- 队列容量决定 Provider 能积压多少消息；
- transactionBatchPolicy 决定一次提交包含多少 operation/bytes；
- 单资源完成消息会把临时事实提升为正式 Evidence，并触发 source edge 重建，具有较大的操作差异；
- 增大批次会减少 commit 次数，但扩大回滚和尾部等待范围。

## 设计讨论边界

后续若要优化 Writer，先区分三个旋钮：

1. **Queue capacity**：影响 Parser/Provider 受背压的时机，不改变事务原子性。
2. **Transaction operation/byte limit**：影响提交频率、回滚范围和内存上限。
3. **Message collection policy**：影响是否等待形成更完整的批次，Fresh Full Rebuild 当前禁止填充计时器。

这三个旋钮不能用一个“增大 batch”结论替代。任何候选都必须同时观察：

- WriterOperation、Transaction、Commit 和 BackpressureWait；
- Provider/Bridge 墙钟与消息供给；
- 批次大小分布和 queue high-water；
- 失败回滚、取消和发布闭合行为。

当前建议保持单 Writer 和现有原子批次边界，先把真实代表项目的批次分布与背压记录完整，再决定调整容量或上限。

