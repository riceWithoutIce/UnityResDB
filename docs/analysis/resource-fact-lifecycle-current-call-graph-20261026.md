# 资源事实生命周期：当前调用图与状态转移

日期：2026-10-26。只读源码整理，不授权生产迁移。

## 当前调用图

```text
IndexWorkerProductionRoutes / SourceEpochProductionWorkerSession
  ├─ AssetIdentityAccepted / ProvisionalAssetIdentityAccepted
  │    → SingleWriterFactAggregator.PublishAsync
  │    → writer queue / producer batch
  │    → AggregatorDatabase.AcceptIdentity
  ├─ ProviderFileStarted
  │    → AggregatorDatabase.StartAttempt
  ├─ FactBatchProduced
  │    → provisional_reference_facts
  ├─ ProviderFileCompleted
  │    → promote provisional facts to reference_evidence
  │    → rebuild reference_edges
  │    → update source asset completeness=candidate/complete
  ├─ ProviderFileFailed / Cancelled
  │    → delete provisional facts
  │    → optional last-known-good restore
  │    → update attempt and source asset failure state
  ├─ TargetCatalogBatchAccepted / MetaPolicyExclusionChanged
  │    → target catalog / coverage state
  └─ CandidateCatalogCompleted
       → close identity/catalog input
       → SingleWriterFactAggregator.CompleteAsync
            → drain queue
            → reject open attempts
            → require catalog terminal
            → AggregatorDatabase.ValidateCandidate
            → candidate status valid_complete or valid_degraded

AggregatorRunResult
  → ImmutableGenerationPublisher.Publish
       → re-inspect candidate and hash database
       → copy to immutable generation directory
       → validate generation manifest/database
       → atomically update active-generation.json
```

## 状态转移

### 源资源与尝试

```text
source asset: accepted / provisional
  → attempt started
  → provisional facts accumulated
  → completed → evidence promoted + edges rebuilt + completeness=complete
  → failed/cancelled → provisional facts removed + failure recorded
```

Provisional facts 与完成消息由同一个单写入者顺序处理；完成前不会把临时事实当作正式证据。
这符合“Parser 先产出、Writer 在资源完成时提交”的现状，但当前的提交边界仍是单资源 attempt，
不是显式 `run_id` 行级状态。

### 候选与发布

```text
candidate: building / pending
  → catalog terminal received
  → queue drained, no open attempts
  → ValidateCandidate
  → validated + valid_complete/valid_degraded
  → ImmutableGenerationPublisher revalidates
  → immutable generation committed
  → active-generation.json switched
```

`ValidatePublishedForQuery` 只允许读取已验证的不可变 generation 数据；
查询可见性由 active generation 指针决定，而不是由尚在 building 的候选决定。

## 设计含义

1. **现有队列已经提供 Parser/Writer 的异步边界。** 后续优化应先测量队列背压、事务批量和尾部 drain，
   不要重复设计一个新的事实总线。
2. **目标解析仍是数据语义层，而不是源 attempt 的完成条件。** 当前 `TargetState` 和 target catalog 已有承载位置，
   但是否在 Provider 期间更新，需从调用图中单独抽出 Resolver 责任。
3. **发布已有两级校验。** 候选内部的 SQLite/事实完整性校验，加上 generation 目录和 active pointer 校验，
   不应再由 Parser 重复承担发布检查。
4. **显式 Run 的候选落点应优先在现有 generation/manifest 与候选 metadata 之间建立绑定。**
   直接把 `run_id` 扩散到所有事实表会先扩大迁移面，未必是第一步。

## 尚未决定的问题

- 一个候选数据库是否永远只服务一个 generation/run；
- `TargetState` 的补全是在同一 Writer 事务、独立 Resolver 队列，还是发布前批量完成；
- `valid_degraded` 的允许目标状态和发布策略；
- active generation 切换失败时的恢复和旧 generation 保留策略。

