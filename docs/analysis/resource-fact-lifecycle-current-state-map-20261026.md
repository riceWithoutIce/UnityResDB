# 资源事实生命周期：现状归类

日期：2026-10-26。本文是只读源码归类，不授权代码迁移或生产切换。

对应设计基线：[resource-fact-lifecycle-and-publication-boundary-20261026.md](resource-fact-lifecycle-and-publication-boundary-20261026.md)

## 已经具备的部分

现有 Fact Aggregator 已经把引用事实与目标目录部分分离：

- `ReferenceFactInput` 同时保存 `SourceGuid`、`TargetGuid`、关系类型和证据位置。
- `TargetState` 初始为 `Unresolved`，数据库允许 `unresolved`、`project_target`、`external_builtin`、`missing_target`、`excluded_target` 和 `package_unavailable`。
- `reference_evidence.target_guid` 和 `reference_edges.target_guid` 没有指向 `assets` 的外键。
- `target_catalog` 只保存排除目标和包不可用目标，不冒充完整的资源目录。
- `ProviderFileStarted`、批量 Fact、`ProviderFileCompleted`、`ProviderFileFailed` 已表达单个源资源的处理生命周期。
- 失败时会删除临时事实、记录失败状态，并可恢复上一次有效贡献；这属于源资源处理终态，不等同于目标存在性。
- `staging_metadata.candidate_status` 和 `state` 已区分候选构建中与验证后的候选，`ValidatePublishedForQuery` 会检查 SQLite 完整性、外键检查和已验证状态。

这些部分与“保存事实、再补全目标状态、最后发布”的方向一致。

## 仍然混合或缺失的部分

### 1. 当前数据库没有显式 `run_id`

`staging_metadata` 是单例行，`assets`、`reference_evidence`、`reference_edges` 和 `file_attempts` 以当前候选数据库为隐含隔离边界。
这能防止同一候选文件内的部分混写，但还没有把 Run 身份作为每条事实的显式字段，也没有独立的发布指针表。

因此，当前模型更准确地称为“一个候选数据库对应一次隐含 Run”，不能直接称为多 Run 数据库。

### 2. 源端外键是刻意存在的

`file_attempts.source_guid`、`reference_evidence.source_guid` 和 `reference_edges.source_guid` 都引用 `assets(guid)`。
这符合“每条事实必须有源资源归属”的约束。

但它也意味着源资源身份必须先写入，Parser 不能在没有 `assets` 源行时直接提交事实。这个顺序约束与目标端不强制外键是两种不同的设计，后续不能混为“所有 GUID 都不需要目录行”。

### 3. 目标解析状态已经存在，但解析器与目录状态仍部分由聚合器承接

`TargetState` 已能表达未解析和缺失等状态，但当前源码中 `target_catalog`、Evidence 投影、边重建和候选完整性都由 Aggregator 数据库完成。
后续若拆出 Resolver，应保持这些状态语义不变，先拆责任和调用边界，再考虑表迁移。

### 4. 候选内部没有 Run 指针，但外部已有 generation 发布指针

`candidate_status = valid_complete/valid_degraded` 与 `state = validated` 提供了候选内部的发布前状态。
`ImmutableGenerationPublisher` 另外维护不可变 generation 目录、generation manifest 和 `active-generation.json`，
并在切换 active 指针前重新校验候选数据库。这已经提供了外部发布指针和多 generation 保留能力。
但候选数据库自身仍没有显式 `run_id`，generation 与内部事实的绑定主要通过 manifest 摘要、数据库路径和候选摘要完成；
不能把它描述成每条事实都带有可查询的 Run 字段。

## 当前职责分类

| 现有检查/状态 | 当前归属 | 设计判断 |
| --- | --- | --- |
| GUID 格式、内置 GUID、证据位置 | Contract / Parser 输入 | 保留在事实入口 |
| `target_guid` 是否存在于 `assets` | 没有作为数据库外键 | 保持为 Resolver/Query 状态 |
| `source_guid` 是否有 `assets` 行 | SQLite 外键 | 属于源端归属完整性 |
| Provider 临时事实计数与完成消息 | Writer / Aggregator | 属于单资源处理闭合 |
| `CandidateCatalogCompleted` | Aggregator 完整性 | 属于候选输入闭合 |
| `candidate_status`、SQLite integrity/fk 检查 | 发布/查询准入 | 属于候选可见性，不是 Parser 语义 |
| `reference_edges` 重建 | 写入投影 | 不应被解释为目标存在性验证 |

## 设计结论

当前实现不是从零开始：目标端去外键、未解析状态、源资源终态和候选验证已经存在。
最重要的架构差距是 **显式 Run 身份与发布指针**，以及 Parser、Resolver、Writer、Publisher 的责任边界尚未完全分离。

下一步若继续，优先做只读调用图和状态转移图，确认哪些现有调用依赖“单候选文件即单 Run”；暂不迁移 SQLite schema，也不把 `run_id` 直接加到生产表中。

