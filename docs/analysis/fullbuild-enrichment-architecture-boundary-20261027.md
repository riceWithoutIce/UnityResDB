# FullBuild 与增强阶段架构边界

日期：2026-10-27。状态：架构讨论结论已固定；本文件只冻结职责和契约边界，不授权生产代码改动、数据库迁移、后台调度实现或 FullBuild 重跑。

## 总体结论

UnityResDB 采用两阶段索引模型：

- **FullBuild** 负责从当前资源状态建立可独立使用的基础索引和依赖闭包，并原子发布基础快照。
- **增强阶段**负责补充不影响基础依赖闭包的高成本资源语义，并在同一构建 epoch 上独立发布增强结果。

增强阶段不是 FullBuild 的兜底解析器，也不能承担基础依赖发现。增强失败不得破坏已经发布的基础索引；如果增强过程中发现本应属于依赖闭包的引用，则记录 `BaseContractInsufficient`，进入设计复核或新的 FullBuild 策略。

```text
BuildEpoch
  ├─ 资源发现与类型策略
  ├─ BaseFacts / DependencyFacts
  ├─ 依赖闭包校验
  ├─ BaseSnapshot 原子发布
  └─ EnrichmentJob → EnrichmentResult 增量发布
```

## FullBuild 的职责

FullBuild 必须完成：

1. 资源身份、GUID、类型和源文件 hash；
2. 对象边界和最小结构信息；
3. 所有构建必需的外部引用和 `PPtr` 关系；
4. 基础依赖闭包校验；
5. 可独立支持依赖查询和后续构建的 `BaseSnapshot` 原子发布。

FullBuild 不依赖上一个 epoch 的增强结果，也不能用历史增强结果填充当前基础结果。没有旧成果的完整重建仍然从当前资源状态建立基础索引。

## 增强阶段的职责

增强阶段只处理可延期语义，例如：

- Animation 曲线、绑定路径和详细数值关键帧；
- Material 的 `m_Colors`、`m_Floats` 等值型属性；
- Prefab/Scene 中不影响依赖闭包的深层字段；
- 已确认安全边界后的超大 YAML 深层语义。

增强结果必须绑定以下身份：

```text
BuildEpoch
ResourceGuid
SourceHash
ParserMode
EnrichmentSchemaVersion
```

任一身份不匹配，结果只能标记为 `Obsolete` 或拒绝发布，不能覆盖当前基础或增强结果。

## 资源策略契约

每种资源由自己的策略定义以下内容，不使用单一文件大小阈值全局推断：

```text
Classify       → 资源类型与 ParserMode
ParseBase      → BaseFacts 与依赖事实
ValidateBase   → 基础结果是否足以完成依赖闭包
CreatePlan     → 可延期语义与增强任务
PublishResult  → epoch/hash/schema 校验后的增强发布
```

当前讨论中的初始策略如下：

| 资源类型 | 初始模式 | 必须同步的 BaseFacts | 可延期内容 | 范围并行 |
| --- | --- | --- | --- | --- |
| Animation | `BaseThenEnrich` | GUID、对象边界、外部引用 | 曲线、关键帧、绑定路径 | 待边界验证 |
| Material | `BaseThenEnrich` | Shader、纹理和外部引用 | `m_Colors`、`m_Floats` 等值属性 | 通常不需要 |
| Prefab/Scene | `FullSync` 或 `BaseThenEnrich` | 层级、组件身份、`PPtr` 引用 | 非依赖深层字段 | 单独评估 |
| Shader | `BaseThenEnrich` | include、依赖和变体入口 | 详细语义分析 | 单独评估 |
| 已知安全边界的超大 YAML | `ChunkedBase` | 已确认边界内的对象和引用 | 深层字段和诊断信息 | 需边界证明 |
| 未知超大文件 | `UnsupportedDeferred` | 不自动猜测 | 暂不延期 | 禁止启用 |

Unity `m_Colors`、`m_Floats` 等上下文重复键继续按资源专用语义处理；不能重新套用全局“所有映射键唯一”规则。

## ParserMode 的最小集合

- `FullSync`：所有构建必需语义在 FullBuild 内完成；
- `BaseThenEnrich`：同步完成基础结构和依赖，详细语义进入增强队列；
- `ChunkedBase`：先识别安全结构边界，再分段完成基础解析；
- `UnsupportedDeferred`：当前无法证明基础依赖可安全提取，禁止自动延期。

ParserMode 是资源类型策略的结果，不作为绕过基础契约的运行时自由开关。

## 资源策略扩展

资源类型通过显式策略注册扩展，不把未知类型交给通用解析器猜测：

```text
ResourceStrategyRegistry
  ├─ ResourceType
  ├─ StrategyVersion
  ├─ SupportedParserModes
  ├─ ParseBase
  ├─ ValidateBase
  ├─ CreateEnrichmentPlan
  └─ PublishEnrichment
```

新策略进入注册表前，必须提交并审查：

- BaseFacts 和构建必需引用的字段清单；
- `DependencyCompleteness=Complete` 的证明规则；
- 可延期字段及其不影响依赖闭包的理由；
- 未知结构、解析失败和取消的结果语义；
- ParserMode、基础 schema 和增强 schema 版本；
- 基础查询与完整查询的消费者要求；
- 是否允许后台增强、文件内部范围并行及其边界证据。

未注册资源类型、策略版本不兼容或能力声明缺失时，结果为 `Unsupported`，不得自动套用其他资源策略，也不得进入增强队列。策略升级必须通过新的版本和新的 schema 身份绑定；旧增强结果不能因为类型名称相同而跨版本继承。

策略注册只提供能力声明，不改变 FullBuild 的发布门槛。每个策略仍必须经过 `ParseBase → ValidateBase → CandidateSnapshot` 的完整流程，只有基础完整性通过后才能创建增强任务。

## 策略验证层级

资源策略采用分层验证，不把某一层的通过结果扩大解释为完整验收：

### 静态契约验证

检查策略注册、版本、ParserMode 能力、字段清单、失败状态和发布条件。它可以证明接口接线和声明一致，但不能证明真实 YAML 语义或性能。

### 生成数据验证

使用可控的最小输入覆盖：无引用、单引用、重复上下文键、未知结构、基础失败、增强失败、epoch/hash 漂移和取消。它可以验证状态转换、完整性判断和过期结果拒绝，但不能代表真实资源分布。

### 代表性资源验证

使用经过固定 hash 的真实 Animation、Material、Prefab/Scene 或超大 YAML，比较单段与候选分段结果、依赖闭包和增强结果。它可以验证资源语义边界，但不能自动证明全项目覆盖或 FullBuild 性能达标。

### FullBuild 验收

只在策略通过前三级验证后进行。它验证无旧成果完整重建、基础快照发布、依赖闭包、失败发布边界和真实阶段耗时。增强阶段耗时单独统计，不能从 FullBuild 计时中隐藏或反向抵扣。

每一层都保留自己的结果等级：`PASS`、`FAILED`、`INCONCLUSIVE` 或 `NOT_RUN`。静态或生成数据的 `PASS` 不能替代真实资源或 FullBuild 验收；任何层发现基础契约不足，都停止向后推进，保留失败证据并进入设计复核。

## 数据库与发布边界

基础和增强事实分开存储：

```text
asset_base
asset_dependency
base_manifest
base_snapshot_pointer

enrichment_job
enrichment_result
enrichment_snapshot_pointer
```

`asset_dependency` 保存 source GUID、target GUID、引用类型、字段上下文、source hash 和 BuildEpoch。目标 GUID 不强制全部成为 `assets` 外键，因为目标可能来自外部包、内置资源、尚未发现的资源或当前解析范围之外的对象。已知目标可以建立索引和校验，但未知目标不能阻断基础索引发布。

FullBuild 只有在 `base_manifest` 完整且依赖闭包通过后，才移动 `base_snapshot_pointer`。增强阶段按资源或小批次独立移动 `enrichment_snapshot_pointer`，不得回写基础依赖事实。

## 状态与查询语义

基础状态和增强状态分开：

```text
BaseStatus:
  Discovered → BaseIndexed → Published / BaseFailed

EnrichmentStatus:
  NotRequired / Pending / Running / Enriched / Failed / Obsolete / Cancelled
```

查询必须声明一致性要求：

```text
BaseOnly          → 依赖查询和基础构建
RequireEnriched   → 曲线、详细语义等完整功能
AllowPending      → 可接受等待的统计或展示功能
```

`BaseStatus=Published` 不代表增强语义已经完成。`EnrichmentFailed` 不回滚基础索引；需要完整语义的消费者不能把基础结果当作完整结果。

## 未知结构与解析失败

系统采用 fail-closed 规则：未知结构、无法判断引用语义的字段和基础解析失败，不能被增强阶段当作兜底路径。

- 基础解析遇到未知结构时，结果为 `Incomplete` 或 `Unsupported`；
- 基础解析失败时，结果为 `BaseFailed`；
- `Incomplete`、`Unsupported` 和 `BaseFailed` 均不得进入 `BaseSnapshot`；
- 不得把未知结构记录为“无引用”，也不得用历史结果、最近成功结果或增强结果补齐当前基础事实；
- 只有已经证明不影响依赖闭包的字段，才允许进入 `EnrichmentPlan`；
- 若增强阶段发现本应属于基础依赖的未知引用，记录 `BaseContractInsufficient`，停止该资源的增强发布并进入设计复核。

因此，增强阶段只能延后已知可延期语义，不能改变基础解析失败的结论，也不能通过“部分结果可用”绕过基础依赖完整性要求。

## 候选快照与发布边界

单个资源的基础解析失败时，系统区分“继续收集诊断信息”和“发布基础索引”：

```text
CandidateSnapshot
  ├─ Complete   → BaseSnapshot 发布
  ├─ Incomplete → QuarantineSnapshot
  └─ Invalid    → 丢弃候选结果，保留失败证据
```

FullBuild 可以在明确的诊断模式下继续收集其他资源的结果，但只要存在应纳入本次构建的 `BaseFailed`、`Incomplete` 或 `Unsupported`，本轮最终状态必须为 `FAILED_BASE_CONTRACT`，不得移动 `base_snapshot_pointer`。

`QuarantineSnapshot` 只用于失败定位、影响分析和下一次完整 FullBuild 的准备，不能被依赖查询、增强队列或生产消费者当作当前基础索引。失败资源也不能进入增强队列，避免增强阶段绕过基础契约。

正式发布条件为：所有应纳入本次 FullBuild 的资源均为 `BaseIndexed`，`DependencyCompleteness=Complete`，且整体依赖闭包校验通过。当前设计不采用“生产可用的部分发布”，避免引入第二套基础索引语义和误用风险。

## FullBuild 执行模式

基础错误的传播分为两个明确模式，不由同一个入口隐式切换：

### ReleaseBuild

默认 FullBuild 使用 `ReleaseBuild`：

- 首个 `BaseFailed`、`Incomplete` 或 `Unsupported` 立即停止；
- 保存资源身份、source hash、ParserMode、错误上下文和首失败位置；
- 不移动 `base_snapshot_pointer`；
- 不启动增强队列；
- 最终状态为失败，不产生可发布的 `BaseSnapshot`。

### DiagnosticScan

`DiagnosticScan` 是独立的只读诊断能力，用于收集项目中的失败分布：

- 必须有明确的资源数、时间或输出大小上限；
- 每个资源结果重新执行并记录，不能导入历史结果填充当前状态；
- 输出只能进入 `QuarantineSnapshot`，并标记 `diagnostic-only`；
- 不得移动基础快照指针，不得启动增强队列；
- 诊断扫描完成不代表 FullBuild 成功，也不改变生产发布标准。

默认路径保持 `ReleaseBuild`，避免“扫描继续”被误解为“基础索引完整”。

## Epoch、调度和失效

- FullBuild 活跃时，增强任务默认暂停或使用极低优先级；
- FullBuild 发布后才释放增强队列；
- 新 epoch 开始时，旧 epoch 的待执行任务标记为 `Obsolete` 或协作取消；
- 同一 epoch 内按 `(ResourceGuid, SourceHash, ParserMode, SchemaVersion)` 去重；
- 不从旧目录、最近成功结果或父 attempt 自动导入当前增强结果；
- 增强阶段独立记录 CPU、磁盘、内存和队列积压，不能隐藏在 FullBuild 耗时中；
- 不得强制终止外部进程；任务需要可取消、可恢复和可观测。

## 增强队列生命周期

增强队列只有在当前 `BaseSnapshot` 成功发布后才有资格创建任务：

```text
BaseSnapshot Published
        ↓
EnrichmentPending
        ↓
EnrichmentRunning
   ┌────┼──────────────┐
   ↓    ↓              ↓
Enriched Failed      Obsolete
```

- `BaseFailed`、`Incomplete`、`Unsupported` 的资源不生成增强任务；
- 任务身份固定为 `(BuildEpoch, ResourceGuid, SourceHash, ParserMode, SchemaVersion)`；
- FullBuild 活跃时，增强任务暂停或限流；
- 新 epoch 开始时，旧 epoch 待执行任务标记为 `Obsolete`，运行中任务只协作取消；
- 旧 epoch 已完成的增强结果也不能自动进入新 epoch；
- 结果发布前再次校验 epoch、source hash、ParserMode 和 schema，任一不匹配则丢弃为 `Obsolete`；
- 不默认跨 epoch 重试或自动 fallback；同一任务恢复必须保持相同身份和输入 hash。

增强结果采用临时结果加原子指针移动：

```text
EnrichmentRunning
  → 临时结果写入
  → 完整性与身份校验
  → enrichment_snapshot_pointer 原子移动
```

中断或失败不能产生可被消费者读取的半份增强结果。`Failed` 只表示当前增强任务失败，不回滚基础快照，也不改变基础发布状态。

消费者按一致性要求读取当前 epoch：

```text
BaseOnly        → BaseSnapshot
RequireEnriched → 同一 epoch 的 EnrichmentSnapshot
AllowPending    → BaseSnapshot + Pending 状态
```

## 超大文件规则

文件大本身不能成为延期理由。启用 `ChunkedBase` 前必须证明：

1. 对象和文档边界可确定；
2. 多行标量、嵌套结构和上下文依赖不会被分段切断；
3. 每段能完整发现其构建必需引用；
4. 分段结果可以无歧义合并并完成完整性校验。

普通资源级并行与同一文件内部的范围并行继续视为两种不同机制，不能混用并发参数或验收口径。

## 当前冻结范围

本结论仍处于架构讨论阶段。下一步只做资源契约表和状态/发布接口的设计审查，优先覆盖 Animation、Material 和一个具备安全边界候选的超大 YAML。未授权生产实现、数据库迁移、后台 worker、ParserMode 接入或新的 FullBuild/性能测试。
