# TASK-125: Validation 子阶段成本拆分

## Scope

2026-10-19，基于 TASK-124 的 Writer operation attribution，增加
`ValidateAndSnapshot` 内部子阶段观测，用于区分 Validation 的固定成本与随数据规模
增长的成本。本任务只增加可选诊断字段和观测输出，不改变验证顺序、事务策略、队列、
Writer 并发、SQLite 参数、数据库 schema 或路由调度。

## Implementation

`AggregatorValidationBreakdown` 记录以下子阶段的 elapsed microseconds：

- Preflight：暂存状态、完整性和来源证据的前置检查；
- TargetResolution：解析 `reference_evidence.target_state`；
- CandidateFinalization：计算候选状态和基线移除计数；
- IntegrityCheck：SQLite integrity/foreign-key 检查；
- MetadataFinalize：写入 `validated` 状态并执行 `PRAGMA optimize`；
- Inspect：关闭写连接后读取并构造最终 snapshot，包括逻辑内容摘要。

该 breakdown 作为可选字段附加到 Aggregator runtime/completed-run metrics，并通过
`CandidateCostDiagnosticsReceipt` 和 preparation-writer 观测输出。计时是嵌套于
Validation 的诊断计时，不能与端到端 wall time 或其他嵌套计时相加。

## Verification

- Fact Aggregator project build：0 warnings、0 errors。
- Project Service project build：串行重试后 0 warnings、0 errors；第一次并行构建的
  `VBCSCompiler` 输出锁冲突不属于源码失败。
- `focused-preparation-writer`，run `task125-validation-breakdown-observation`：
  22/22 primary、9/9 ordinary adjacent 通过。
- Evidence source snapshot：
  `5129ccb86626d0c45c72097814eb4f503bfcfe75267e259ac77f644fa8947f0e`。
- 证据文件：
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task125-validation-breakdown-observation/result.json`
  和 `preparation-writer-primary.json`。

## Observed samples

下表为 generated preparation-writer workload 的 Validation 样本，单位为 ms；各列为
Validation 内部计时，不能相加推导端到端耗时。

| 场景 | Validation | Preflight | Target | Finalize | Integrity | Metadata | Inspect |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| operation | 11.41 | 0.35 | 0.15 | 2.20 | 0.91 | 4.76 | 2.94 |
| bytes-True | 9.55 | 0.21 | 0.14 | 2.19 | 0.31 | 4.61 | 2.00 |
| maximum-524288 | 18.75 | 0.27 | 4.41 | 2.45 | 0.38 | 4.53 | 6.35 |
| maximum-4194304 | 56.12 | 0.27 | 19.08 | 2.30 | 0.92 | 4.82 | 27.47 |
| multifile | 12.46 | 0.29 | 2.60 | 2.32 | 0.37 | 4.67 | 2.13 |

## Analysis

在这些 generated 样本中，Preflight 和 IntegrityCheck 通常是小项；CandidateFinalization
约 2.2–2.5 ms。MetadataFinalize 约 4.5 ms，表现出相对固定的尾部成本，其中包含状态
更新和 `PRAGMA optimize`。当 FactBatch 增大时，TargetResolution 与 Inspect 增长明显：
在 `maximum-4194304` 样本中分别约 19.1 ms 和 27.5 ms，占 Validation 的主要部分。

当前证据支持继续拆分两处职责：

1. 检查 `Inspect` 内的表读取、逻辑内容哈希和对象 materialization；
2. 检查 `ResolveTargetStates` 的 UPDATE/验证查询，并单独识别 `PRAGMA optimize` 的固定成本。

## Read-only source analysis

当前实现显示，`Inspect` 的成本由多个职责叠加：

- 先读取并 materialize `assets`、`file_attempts`、`reference_evidence` 和
  `reference_edges`，每个结果集都带有稳定排序；
- 构造最终 snapshot 时再执行计数查询和 `ComputeLogicalContentSha256`；
- `ComputeLogicalContentSha256` 会重新读取 staging metadata、assets、target catalog、
  file attempts、reference evidence、reference edges 以及 coverage summary，其中多个
  查询再次按 GUID/path 排序；
- hash 计算前又会调用 `RequireValidatedMetadata`，因此验证元数据和部分来源证据检查在
  Inspect 路径再次发生。

这说明 Inspect 的增长项不只是对象 materialization，也包含为稳定逻辑摘要而进行的
重复读取和排序。当前没有把这些嵌套读取计时拆开，因此不能从现有数据推断某一条 SQL
或哈希步骤的独立收益。

`MetadataFinalize` 也不是单一 SQLite 操作：状态更新和 `PRAGMA optimize` 都通过
`ExecuteAutocommit` 独立执行，各自计入 transaction/commit 计数。因此当前约 4.5 ms
只能归因于“元数据终结边界”的合计成本，不能直接说成 `PRAGMA optimize` 的成本。

`ResolveTargetStates` 先检查 `target_catalog` 与 `assets` 的 GUID overlap，然后在一个
Writer transaction 中更新所有 `unresolved` evidence，更新表达式对 assets、target
catalog 做存在性查找，最后再扫描 unresolved 行验证收敛。assets 与 target catalog 都
有主键；`reference_evidence.target_state` 当前没有专用索引，因此是否需要额外结构必须
以新的 EXPLAIN/测量证据为依据，不能仅凭本次 breakdown 调参。

源码还显示，候选 Validation 与发布安全检查是两条独立链路。`ImmutableGenerationPublisher`
在接收候选时会再次 `Inspect`；复制到 publication staging 后再次 `Inspect`，并在 staging
目录和最终 generation 目录校验时继续调用 `Inspect`。因此一次正式发布可能对同一 SQLite
内容执行多次完整读取、排序和逻辑哈希。这里的重复是发布不变性与防篡改边界的一部分，
不能直接合并或删除；后续若要优化，应先把“候选快照可复用的证明”与“复制后文件身份
校验”分开测量，确认哪些检查必须重新打开数据库。

后续诊断应至少区分以下阶段：候选接收校验、复制后校验、staging 目录校验、最终 generation
目录校验，以及查询入口的文件身份与发布状态校验。它们不能共用本次 Aggregator
`ValidationBreakdown` 的数值，也不能把发布阶段的重复 `Inspect` 误归入 Provider 或
Writer 成本。

消费者边界修正（2026-10-19）：发布器自身和成本回执主要使用标量，但生产
`IndexWorkerRuntime.ValidateCandidateDegradationPolicy` 明确读取 `candidate.Attempts`
和 `candidate.Assets`，核验失败尝试与降级资源路径集合相等，以及仅允许的 scene timeout
条件。因此不能把所有逐行集合归为测试需求，也不能直接给生产 Worker 返回空集合。
Evidence/Edges 的完整物化是可评估的拆分候选；Assets/Attempts 必须先保持现有消费或
设计等价的降级策略校验。摘要/详细快照拆分仍是假设，需要逐调用者核验及显式一致性测试。

样本解释修正（2026-10-19）：`maximum-524288` 和 `maximum-4194304` 各自只有一条
evidence，主要增加的是 `FieldPath` 字符串字节数；这证明的是宽字段 generated 输入的
成本增长，尚未证明 evidence 行数增长的曲线。后续必须分别控制行数、字段宽度和 target
重复率，不能用这两个样本推导真实大图的瓶颈或收益。

本次对齐的后续诊断范围记录在 [TASK-126](TASK-126-inspection-cost-attribution.md)。

这些结果只提供成本归因，不构成性能提升、真实 ZT 或真实 Full Rebuild 的代表性结论。

## Boundary

本任务保持源码与 generated workload 观测边界。没有启动 Unity、MCP、BatchMode、真实
ZT 或真实 Full Rebuild，也没有调整 queue capacity、Writer 并发、事务策略或 SQLite
参数。若继续测量 Inspect 内部或 `PRAGMA optimize`，应创建独立任务和新的 RunId；在
确认 Validation 的重复读取与终结职责边界前，不进入战术调参或拆分实现。
