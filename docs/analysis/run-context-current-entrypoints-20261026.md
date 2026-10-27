# RunContext 当前入口归属

日期：2026-10-26。只读核对，不授权代码修改。

## 已有 Run 身份来源

当前实现并非完全没有 RunId：

- `RebuildProjectionExecution` 的请求包含 `RunId`，并据此创建 `ProjectServicePaths`。
- `ProjectServicePaths.RunRoot` 以该 RunId 作为作业目录边界；候选数据库、发布目录和诊断证据均位于该 RunRoot 下。
- 多个 Harness 诊断直接以 `Path.GetFileName(paths.RunRoot)` 写入 `run_id`。
- Worker 启动参数和 receipt 也会携带 RunRoot 或 RunId，恢复与诊断可据此关联一次作业。
- `ImmutableGenerationPublisher` 使用另一个 GUID 形式的 `generation` 作为不可变发布版本和 active pointer 目标。

## 当前断点

`GenerationControlDocument` 目前包含 generation、数据库摘要、schema、candidate status 和内容哈希，
但没有单独的 `run_id` 字段。也就是说：

```text
RunId → RunRoot → candidate.sqlite / receipt / evidence
Generation → immutable generation directory → active-generation.json
```

这两条身份链在目录和调用方通常相邻，但 manifest 本身没有声明它属于哪个 Run。
候选 SQLite 内部也没有 `run_id` 列，事实表依靠候选文件路径隔离。

## 设计判断

当前已经接近“候选文件级绑定”方案 A；缺口不是重新引入 RunId，而是**在发布边界显式证明 RunId 与 generation 的对应关系**。

建议的最小演进顺序：

1. 在已有 `RunContext`/RunRoot 入口生成一次规范 RunId，不由下游从任意路径重新推导。
2. 在候选创建、发布 receipt 和 generation manifest 之间传递同一 RunId。
3. 发布前校验 manifest 的 RunId 与候选 Run metadata/receipt 一致，再切换 active pointer。
4. 查询侧通过 active generation 得到 RunId，继续以 generation 数据库作为事实读取边界。
5. 暂不把 RunId 加到 `reference_evidence`、`reference_edges` 等热路径表；这些表仍由候选文件隔离。

若未来要求同一个 SQLite 并存多个 Run，或 active generation 需要在同一数据库内做跨 Run 查询，再重新评估 B/C 方案。

## 当前不应误读的地方

- `generation` 是发布版本身份，不自动等于业务 RunId；二者需要显式绑定才可审计。
- `run_id` 出现在 Harness 证据文件，不代表生产 SQLite 已具备行级 Run 隔离。
- `ValidatePublishedForQuery` 能证明数据库和 generation 完整，不单独证明 Run 身份链闭合。

