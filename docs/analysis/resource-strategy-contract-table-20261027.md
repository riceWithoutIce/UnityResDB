# 资源策略契约表（Architecture Draft）

日期：2026-10-27。状态：架构设计草案，尚未授权生产实现、ParserMode 接入、数据库迁移或新的 FullBuild。本文把三类资源的基础事实和增强事实分开定义，作为后续策略审查输入。

## 共同契约

每个资源策略必须提供：

```text
Classify
ParseBase
ValidateBase
CreateEnrichmentPlan
PublishEnrichment
```

`ParseBase` 的逻辑结果为：

```text
BaseParseResult
├─ ResourceIdentity
├─ ObjectBoundaries
├─ DependencyFacts
├─ DependencyCompleteness
└─ DeferredSemanticDescriptor
```

`DependencyCompleteness` 只能取：

```text
Complete | Incomplete | Invalid | Unsupported
```

只有 `Complete` 才能进入 `BaseSnapshot`。`Incomplete`、`Invalid` 和 `Unsupported` 不得通过增强阶段转为基础成功，也不得生成增强任务。`DeferredSemanticDescriptor` 只是当前资源允许延期的字段声明，不能被执行器当成已准入任务；只有资源进入已发布的 `BaseSnapshot` 后，调度层才把它转换成带身份绑定的 `EnrichmentJob`。

每条基础引用事实至少绑定：

```text
source_guid
target_guid
relation
field_context
source_hash
build_epoch
```

目标 GUID 可以是外部包、内置资源、尚未发现的资源或当前范围之外的对象，不强制成为 `assets` 外键。引用事实成立不依赖目标当前已经解析；目标状态由后续 resolution 事实表达。

策略不能把未知结构记录为“无引用”。无法判断字段是否产生依赖时，必须返回 `Incomplete` 或 `Unsupported`。

## Animation

初始模式：`BaseThenEnrich`，前提是基础策略能够证明所有引用承载结构已经覆盖。

| 契约部分 | 内容 |
| --- | --- |
| ResourceIdentity | 资源 GUID、文件 hash、AnimationClip 对象身份和对象边界 |
| BaseFacts | 文档/对象边界、对象类型、引用承载字段的结构身份、最小资源元信息，以及所有潜在 PPtr 节点的上下文、fileID、GUID 和 document identity |
| RequiredReferences | `m_PPtrCurves` 中每个对象引用的 target GUID/fileID；`m_Events[*].objectReferenceParameter`；以及任意曲线或未知嵌套结构中实际出现、且通过 Unity PPtr 形状识别的引用 |
| Base completeness | 所有 AnimationClip 对象已遍历；`m_PPtrCurves` 的元素、fileID、target 和结构边界完整；`m_Events` 的对象引用参数已识别；所有曲线/嵌套区域都完成引用承载扫描；没有未分类的引用承载结构 |
| EnrichmentFacts | 已证明不含外部引用的数值关键帧 payload、绑定路径的详细语义、曲线属性和诊断统计 |
| Failure | 引用承载字段未知、PPtr 元素无法完整读取、对象边界不确定，或延期区域无法证明不含引用时为 `Incomplete`/`Unsupported`；语法或身份损坏为 `Invalid` |

`m_PPtrCurves` 和 `m_Events.objectReferenceParameter` 是 FullBuild 的明确引用边界。`m_FloatCurves`、四类数值曲线和其他曲线容器不能按字段名整体跳过：FullBuild 仍需遍历其结构并检查是否出现 PPtr-like 节点。只有在该区域通过结构扫描、证明没有引用后，数值关键帧和详细绑定语义才可进入增强阶段；一旦出现实际 PPtr，引用事实回到 BaseFacts，不能被增强阶段延后。

“跳过数值 payload”与“跳过引用扫描”是两个独立决定。当前 `UnityYamlAnimationSemantics` 的 shape guard 只证明候选数值形状，不构成完整资源引用策略；现有 `AnimationSubtreePolicyContractTests` 中曲线内部引用和未知嵌套引用的 golden 必须继续作为边界控制。对延期区域无法完成结构证明时，策略必须返回 `Incomplete` 或 `Unsupported`，不得把它记录成无引用并创建增强任务。

## Material

初始模式：`BaseThenEnrich`。

| 契约部分 | 内容 |
| --- | --- |
| ResourceIdentity | 资源 GUID、文件 hash、Material 对象身份和对象边界 |
| BaseFacts | 对象边界、Shader 引用、`m_TexEnvs` 结构和纹理引用 |
| RequiredReferences | Shader GUID/fileID；`m_TexEnvs` 中纹理和其他确认产生外部依赖的 PPtr |
| Base completeness | Shader 和纹理引用字段完整识别；值型集合与引用集合上下文边界明确；集合容器和元素结构完成最小校验；没有未知的引用承载字段 |
| EnrichmentFacts | `m_Colors`、`m_Floats`、`m_Ints` 和其他已证明不产生外部引用的值型属性 |
| Failure | 无法区分值型集合与引用集合、`m_TexEnvs` 结构不完整或对象边界不确定时为 `Incomplete`；语法/身份损坏为 `Invalid` |

`m_Colors`、`m_Floats`、`m_Ints` 的完整值解析可以跳过或延期，但仍需完成足以证明集合上下文和合法值形状的最小结构识别；值型集合内部不产生引用 Fact。`m_TexEnvs.data[*].m_Texture` 仍属于 BaseFacts。集合内部重复的 `data:` 按资源上下文解释，不能套用全局映射键唯一规则；这不改变同级重复 `m_Colors`、`m_Floats`、`m_Ints` 或 `m_TexEnvs` 字段仍应按普通 duplicate-key 规则处理。若值型集合出现无法归类的 PPtr-like 结构或未知容器，不能静默当作值，必须以 `Incomplete`/`Unsupported`（或明确的结构 `Invalid`）结束。现有生成 fixture 中的嵌套 lookalike 只证明引用不会被错误投影为 Material 依赖，不能扩大为任意未知值结构均可忽略的发布承诺。

## 已知安全边界的超大 YAML

初始模式：只有通过边界证明后才可使用 `ChunkedBase`；文件大小本身不能触发延期。

| 契约部分 | 内容 |
| --- | --- |
| ResourceIdentity | GUID、文件 hash、资源类型、文件长度和对象/文档范围 |
| BoundaryFacts | 文档边界、对象边界、分段起止位置、前置上下文、跨段依赖说明 |
| RequiredReferences | 每个分段内完整的构建必需引用；跨段引用必须有明确合并规则 |
| Base completeness | 多行标量、嵌套映射/序列、锚点/上下文依赖不被切断；分段结果可无歧义合并；单段与分段的基础依赖结果一致 |
| EnrichmentFacts | 已证明不影响依赖闭包的深层字段、诊断信息和非关键值语义 |
| Failure | 无法证明边界或合并一致性为 `Unsupported`；边界已知但某段内容不完整为 `Incomplete`；语法/身份损坏为 `Invalid` |

`ChunkedBase` 的准入必须同时通过边界、引用完整性和合并一致性证明。普通资源文件级并行和单文件范围并行仍是两套机制，不能共用并发参数或验收结论。

当前决策是暂不准入任何真实超大 YAML 的 `ChunkedBase`。候选必须另建审查任务，并至少提供固定 hash 的代表性资源、边界切分规则、单段/分段的基础引用闭包等价性、失败与取消语义，以及查询发布结果。生成数据只能验证切分机制，不能单独证明真实资源安全。候选未通过前，既有 large-YAML deferred 路线继续保持显式不完整，不进入增强队列。

仓库中既有 `large_yaml_policy_disabled` 和 deferred large YAML 相关实现只作为现状和回归参考。本契约不自动批准其继续作为新两阶段架构的准入规则；是否保留、收紧或迁移需单独审查其基础依赖完整性和发布语义。

现有 deferred 路线与新 `ChunkedBase` 的关系必须显式区分：`large_yaml_policy_disabled` 表示当前版本对该资源的覆盖不完整，沿用查询不完整/显式 deferred 语义，不产生 `BaseSnapshot` 的完整依赖闭包，也不自动创建增强任务。它不能因为文件已被标记 deferred 就被解释为安全分块。只有新的边界证明、单段与分段结果比较以及发布语义审查全部通过后，某一资源类别才可单独申请 `ChunkedBase`；在此之前统一归为 legacy/unsupported 参考。

## 统一状态映射

资源策略结果映射到两组独立状态：

```text
BaseStatus:
  Discovered → BaseIndexed → Published
  BaseFailed / Incomplete / Unsupported

EnrichmentStatus:
  NotRequired / Pending / Running / Enriched / Failed / Obsolete / Cancelled
```

只有 `BaseStatus=Published` 且策略身份、source hash、BuildEpoch 和 schema 匹配时，才创建增强任务。增强失败不回滚基础索引；基础失败不进入增强队列。

当前契约判断如下：Animation 的绑定路径、曲线属性和详细数值语义不属于依赖闭包；除非消费者明确要求这些字段，否则 `BaseOnly` 查询不承诺它们。需要动画详细语义的消费者必须使用 `RequireEnriched`，在同一 `BuildEpoch` 的增强结果尚未发布时得到显式 `Pending`/`Failed`，不能静默降级成“完整结果”。

查询一致性约定：

| 一致性要求 | 基础已发布、增强未完成 | 增强已发布 | 基础未发布或基础失败 |
| --- | --- | --- | --- |
| `BaseOnly` | 返回基础结果 | 返回基础结果 | 返回基础状态和失败原因，不返回伪造结果 |
| `AllowPending` | 返回基础结果并带 `EnrichmentStatus=Pending` | 返回基础结果和增强状态 | 返回不可用/失败状态 |
| `RequireEnriched` | 返回 `Pending` | 返回同一 epoch 的增强结果 | 返回 `BaseFailed`/`Unsupported`/`EnrichmentFailed` |

### 查询线协议草案（非生产）

为关闭 F176-4 的设计歧义，资源结果统一使用以下字段名。这里冻结的是契约草案，不代表已经修改查询实现或兼容旧协议：

```json
{
  "contract": "resource_strategy_v1",
  "consistency": "BaseOnly | AllowPending | RequireEnriched",
  "resource_guid": "<guid>",
  "source_hash": "<sha256>",
  "build_epoch": "<epoch>",
  "strategy_version": "<registry strategy identity>",
  "base_schema_version": "resdb-base-facts-v1",
  "enrichment_schema_version": "resdb-enrichment-facts-v1",
  "base_status": "Published | BaseFailed | Incomplete | Unsupported",
  "enrichment_status": "NotRequired | Pending | Running | Enriched | Failed | Obsolete | Cancelled",
  "error": null
}
```

状态和错误的线协议约束如下：

- `base_status=Published` 才允许返回基础事实；其他基础状态必须带 `error.code`，不得返回伪造的空依赖集合。
- `RequireEnriched` 只有在同一 `build_epoch`、`source_hash`、`strategy_version`、两个 schema 版本都匹配且 `enrichment_status=Enriched` 时才返回增强事实。
- 等待增强时使用 `error.code=enrichment_pending`；增强失败使用 `error.code=enrichment_failed`；身份漂移或旧 epoch 使用 `error.code=enrichment_obsolete`。
- `Unsupported` 和 `Incomplete` 使用基础错误码，不得通过 `enrichment_pending` 掩盖基础不完整。
- `AllowPending` 可以返回基础事实，但必须原样返回 `enrichment_status` 和身份字段，消费者不得把它解释为完整结果。

这组字段只冻结语义和身份关系。具体分页、批量 envelope、HTTP/IPC 包装和旧 query schema 的兼容映射另列实现任务；在实现前不得把这些草案字段写入生产数据库或 API。

## 验证要求

每个策略至少经过四层验证：

1. 静态契约：注册、版本、字段清单和失败状态；
2. 生成数据：零引用、单引用、重复上下文键、未知结构、hash/epoch 漂移和取消；
3. 代表性资源：真实资源的基础引用闭包、单段/分段一致性和增强结果身份；
4. FullBuild：无旧成果完整重建、基础快照发布和真实阶段耗时。

低层 `PASS` 不替代高层验收；任何基础契约不足都停止向后推进，保留失败证据。

## 尚未定案

- 一个真实超大 YAML 候选的边界证明和单段/分段比较方案；
- 三类策略的具体 `BaseSchemaVersion`、`EnrichmentSchemaVersion` 和注册表版本；
- FullBuild 基础查询与旧 query schema 的兼容映射，以及分页/批量 envelope。

已收敛的实现归属：通用 collection reader 负责事件平衡、集合元素遍历、重复键上下文和取消传播；Material 策略负责判断 `m_Colors/m_Floats/m_Ints/m_TexEnvs` 的资源语义及合法形状。Animation 同理由通用结构扫描提供节点流，Animation 策略负责识别曲线/事件/PPtr 边界；两者都不能把通用 reader 的“成功遍历”直接解释为资源语义完整。

版本字段采用上述设计占位，不代表已批准的运行时值：`StrategyRegistryVersion`、`BaseSchemaVersion`、`EnrichmentSchemaVersion` 三者必须独立递增并参与任务身份绑定；只改增强字段时不得复用旧增强结果，基础字段变化时必须触发新的 FullBuild。

## 历史证据复用边界

历史结果默认只能作为设计参考，不能直接填充当前 FullBuild、当前增强任务或当前发布快照。只有在以下身份全部匹配时，历史证据才可作为当前契约检查的可复用输入：

- 生产源码/依赖锁定和 `SourceSnapshot` 完全匹配；
- ParserMode、策略版本、Base/Enrichment schema 和语义规则完全匹配；
- 资源 GUID、source hash、对象/文档身份和输入边界完全匹配；
- 结果归属于当前明确的 BuildEpoch 或被单独批准为只读对照；
- 证据目录、生成器和校验工具的版本与身份可重算。

任一项无法证明时，历史内容只能标为 `reference-only`，不得导入当前事实、跳过当前解析或减少当前检查次数。版本改动较大时默认建立新的 RunId 和新证据；是否复用某一条旧证据必须在任务记录中给出具体匹配理由，不能用“看起来相同”、目录名称或上一次 PASS 作为兜底。这样可以收敛历史依赖，避免绑定身份验证扩散成无限的兼容层。

