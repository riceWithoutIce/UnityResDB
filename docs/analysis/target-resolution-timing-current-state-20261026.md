# 目标解析状态：当前时机与设计选择

日期：2026-10-26。只读核对，不授权代码迁移。

## 当前实现

Parser/Provider 生成的 `ReferenceFactInput.TargetState` 初始为 `Unresolved`。
`ProviderAttemptAggregatorBridge` 不允许把已解析的目标状态直接伪装成 Provider 输出；
事实先进入 `provisional_reference_facts`，完成后提升到 `reference_evidence`。

真正的目标状态补全发生在 `AggregatorDatabase.ValidateCandidate` 的最终验证阶段：

1. 检查 `target_catalog` 与 `assets` 是否重叠；
2. 在一个写事务中把 `unresolved` 更新为 `external_builtin`、`project_target`、目录指定状态或 `missing_target`；
3. 检查是否仍有 `unresolved`；
4. 提交事务后才继续候选终态、SQLite 完整性检查和 `validated` 状态。

因此当前不是“解析过程中补全”，而是**候选发布前批量补全**。

## 三种时机比较

| 时机 | 优势 | 代价 |
| --- | --- | --- |
| Parser 期间 | 事实一生成就有目标状态 | Parser 需要访问共享目录/目录快照，增加热路径分支和并发争用 |
| Writer 提交后异步补全 | 可与后续解析重叠，减少发布尾部工作 | 需要可回写状态的 Resolver 队列、取消/失败协议和新的发布屏障 |
| 候选验证前批量补全（当前） | 语义集中、一次 SQL 更新、易证明无未解析状态 | 解析完成后存在一段串行尾部；目标状态更新不能与最后阶段完全重叠 |

## 当前判断

在 1200 秒当前目标和 600 秒最终目标下，当前批量补全方案仍是稳妥基线：

- 它没有强制目标 GUID 外键；
- 它保留原始引用事实直到最终状态确定；
- 它把目标存在性和 Parser 语义分开；
- 它已有 `validation.target_resolution` 的独立计时范围，可以先判断尾部成本。

仅凭“目标解析发生在末尾”不能证明它是主要瓶颈。应先读取代表性运行中的 `validation.target_resolution`、候选验证、Writer drain 与发布耗时，再决定是否值得把 Resolver 提前或异步化。

## 若未来需要异步 Resolver

必须同时定义：

- 每条事实从 `unresolved` 到终态的幂等更新键；
- 目标目录在本次 Run 内何时冻结；
- Resolver 失败、取消和缺失目标如何影响 `valid_complete/valid_degraded`；
- Publisher 等待哪些 Resolver 结果，如何避免旧 Run 状态混入；
- 查询是否允许读取仍为 `unresolved` 的候选。

在这些契约没有冻结前，不将当前批量 SQL 更新拆成新的并行管线。

