# Run 身份绑定方案

日期：2026-10-26。仅设计审查，不授权 schema 迁移或生产实现。

## 已确认的现状

- `ImmutableGenerationPublisher` 使用 GUID 形式的 `generation` 作为不可变目录和 manifest 身份。
- `active-generation.json` 指向当前查询可见的 generation，并在切换前后重新校验 manifest 与数据库。
- 候选数据库的 `staging_metadata` 是单例行；`assets`、`reference_evidence`、`reference_edges` 和 `file_attempts` 没有 `run_id` 列。
- 候选数据库通过文件路径隐含隔离一次构建；同一个候选文件不会同时承载多个 Run。
- 部分 Harness/receipt 已记录 `run_id`，但这不是生产候选数据库的统一字段。

因此，当前系统已有“发布 generation 身份”，但还没有“事实表级显式 Run 身份”。

## 方案比较

| 方案 | 做法 | 优点 | 成本/风险 |
| --- | --- | --- | --- |
| A. 文件级绑定 | 一个候选 SQLite 只服务一个 Run；在候选 metadata、generation manifest、发布 receipt 中绑定同一 `run_id` | 迁移面小，保留现有外键和单 Writer；适合当前完整重建 | 同一数据库不能并存多个 Run，事实查询需通过候选文件上下文得到 Run |
| B. 核心表显式绑定 | 给 `staging_metadata` 增加 Run 身份，并由所有事实表通过候选级约束间接绑定 | 比当前隐式边界清楚，仍不必给每一行增加 GUID 外键 | 需要 schema 版本、manifest、receipt 和恢复流程同步升级 |
| C. 每行显式 `run_id` | `assets`、facts、edges、attempts 全部带 `run_id`，主键和索引包含 Run | 支持同库多 Run、并行构建和跨 Run 查询 | 迁移和索引成本最高，容易把发布隔离问题扩散到解析/写入热路径 |

## 建议分层

当前先采用 **A 作为语义基线**，并为未来 B 预留字段位置：

1. 创建 `RunContext`，包含 `run_id`、输入摘要和候选路径；Parser、Writer、Publisher 使用同一上下文。
2. 候选 metadata 记录 Run 身份摘要；generation manifest 和发布 receipt 必须逐字绑定该身份。
3. 发布前检查候选 metadata、manifest、receipt 的 Run 身份和输入摘要一致；active 指针只切换已通过检查的 generation。
4. 事实表继续以候选文件作为隐含 Run 边界，不在热路径增加每行 `run_id`。
5. 只有出现同一 SQLite 并存多个 Run、需要跨 Run 查询，或恢复流程无法靠候选路径隔离时，才升级到 B/C。

## 与目标解析的关系

`reference_facts.target_guid` 仍不需要 `assets` 外键。目标解析状态属于同一候选文件范围，由 Resolver 更新或生成独立投影；
Run 绑定通过候选 metadata 和发布 manifest 保证，而不是通过目标 GUID 关系保证。

## 验收边界

该方案只定义身份和发布边界，不改变 Unity YAML 语义、不改变 Material 数值集合规则、不改变 Parser/Provider 的资源分流。
实现前仍需只读确认：候选创建入口、发布 receipt、恢复流程和查询入口是否都能携带同一 `RunContext`。

