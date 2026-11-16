# Resource strategy implementation sequence (design only)

日期：2026-10-27。本文是 TASK-176 之后的实施拆分草案，不授权生产代码、数据库迁移、Unity 或 FullBuild。

## 现有接线事实

- `UnityYamlResourceProfileSelector` 是当前 Provider 的兼容 profile 选择器；它的 `Default` fallback 不能直接承担新契约中的“未注册策略 = Unsupported”。
- Provider 当前以 `FileStarted`、`FactBatchProduced`、`FileCompleted`/`FileFailed` 事件和 `ProviderAttemptEvidence` 传递生命周期与成本事实。
- Aggregator/Generation publisher 已有 candidate、coverage policy、immutable generation 和 active pointer 边界；新资源策略不能绕过这些发布门槛。
- 外部 query transport 已有严格 envelope 和 schema 校验；新的资源状态字段必须通过独立版本或明确兼容映射接入。

## 建议切片

### Slice A 当前结果

TASK-177 的 registry/identity focused contract 已通过 `4/4`。结果只证明显式注册、未知/歧义拒绝、身份漂移和取消语义；现有 profile selector 保持兼容。它没有接入 Provider 默认路由，也没有证明 BaseFacts、快照发布或 FullBuild。

### Slice B 当前结果

TASK-178 的 Provider BaseResult adapter focused contract 已通过 `5/5`。适配层保持现有 Provider Fact/lifecycle 结果，只映射基础状态和延期描述；失败、取消、未知策略和身份漂移均不可提交，且本切片不创建 EnrichmentJob。它没有实现 Animation/Material 语义策略，也没有接入快照、Query 或 FullBuild。

### 2026-10-28 更新：Slice C 完成及真实输入前置核对

TASK-179 Attempt B 已通过生成契约及原 finding 的限定只读复审：32案、58子控制，
executed=58、imported=0；默认路径恢复，显式候选隔离，逐案证据持久化。
该候选仍保留完整诊断节点/事件，不具备性能收益证据。

按本轮路线讨论，在生产 Snapshot/Query 接入前增加一小步真实资源形状/语义覆盖核对，
见 `docs/tasks/TASK-180-real-resource-semantic-coverage-preparation.md`。
这将下面 Slice E 的“输入覆盖核对”前置，不前置 FullBuild、ChunkedBase、增强执行或发布。
当前仅发现三份偏置真实 Animation 副本，Material 与真实引用型 Animation 仍有缺口；
尚未准入副本完整解析或原工程采集。

### Slice A — 显式策略注册与身份 DTO

只新增设计对应的 registry/result 类型和静态验证：

- `ResourceStrategyRegistry` 明确记录 resource type、strategy version、supported parser modes 和 schema identities；
- 未注册 class/root/extension 返回 `Unsupported`，不改变现有 profile selector 的兼容行为；
- 生成数据覆盖 registered、unknown、strategy-version drift 和 source-hash drift；
- 不接入 Provider 默认路径，不改变 FullBuild 或数据库。

通过条件：未知策略不会被 `Default` fallback 伪装成已注册策略，身份字段可稳定序列化和校验。

### Slice B — Provider BaseResult 适配层

在现有 Provider lifecycle 之上建立 `BaseParseResult`/`DeferredSemanticDescriptor` 的只读适配，不改变现有 Fact 顺序：

- 保留文档/对象边界、source hash、BuildEpoch 和基础引用事实；
- 将 Animation 的 PPtr/events 边界和 Material 的 Shader/TexEnv 边界映射到策略结果；
- 基础失败、未知结构和取消保持现有终态，不创建增强任务。

通过条件：默认 profile 与旧 Provider 结果等价；策略结果缺失或身份漂移时只能失败或进入 quarantine。

### Slice C — Animation/Material 语义边界验证

只使用生成数据和固定 fixture：

- Animation：`m_PPtrCurves`、`m_Events.objectReferenceParameter`、曲线内部 PPtr、未知嵌套和纯数值 payload；
- Material：Shader、TexEnv 引用、值集合重复 `data:`、同级 duplicate-key、未知值形状；
- 验证 BaseFacts、DeferredSemanticDescriptor、Incomplete/Unsupported/Invalid 状态和取消传播。

通过条件：任何基础引用都不会被延期；值密集优化不会改变 Fact、路径、文档身份或终态。

### Slice D — Snapshot/Query 接入

单独设计和实现基础/增强事实的存储、epoch 绑定、原子发布和 query wire mapping。该切片必须在 A-C 稳定后另行授权：

- `BaseSnapshot` 发布先于 `EnrichmentJob`；
- `RequireEnriched` 只接受同 epoch、同 hash、同策略和 schema 的增强结果；
- 旧 query schema、分页和批量 envelope 的兼容映射单独验收；
- 不从历史结果或旧 epoch 导入当前增强事实。

### Slice E — 代表性资源与 FullBuild

真实 Animation/Material 的小范围输入覆盖核对按上述 TASK-180 前置。只有 A-D 及所需
代表性输入验证通过后，才准入集成验收；大 YAML 候选仍单独审查。FullBuild 使用无旧成果
完整重建，基础发布、增强发布和阶段耗时分别记录；不把生成数据或单 Provider 时序当作项目性能结论。

## 总体停止条件

- 任何基础引用边界无法证明时停止，不用增强阶段兜底；
- 任何策略身份、source hash、epoch 或 schema 漂移时停止发布；
- 任何旧 profile fallback 与新 registry 语义混淆时停止实现；
- 任一切片首个必要检查失败时保留原证据，不自动重试或扩大范围。

## 2026-10-28 当前进度与下一步顺序

上文保留各切片的原设计与当时状态；以下为当前更新，不授权下一切片执行。

- [TASK-181 Animation 外壳契约](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-181-animation-shell-contract.md)
  Attempt D：16/16 主案例、43/43 生成控制通过，executed=43、imported=0；
  [原只读复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task181-animation-shell/attempt-d/verifier-review.md)
  通过。只覆盖生成契约和默认隔离，不替代真实资源覆盖。
- [TASK-182 当前收尾](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-182-sealed-animation-semantic-comparison.md)：
  正式50/50控制、10 helpers，真实 Provider=0；随后独立清点492条延期路径，最后对唯一封存
  Animation 执行默认/候选各一次并得到 PASS/match。该样本两边均0条外部 Fact、496条
  `null_reference` 诊断，不能补足真实引用型 Animation 或 Material。清点与真实对照的只读
  Verifier 均向主会话返回限定 PASS、无 BLOCKER；正式控制复核通过的交接口径及证据限制
  见 TASK-182 文末。C3.09 path 独立负控、C5.05 未实际 Export 保持 FOLLOW-UP。

下一步按以下门槛推进，不能从本次 PASS 直接跳到 Slice D：

1. 先讨论并冻结 [TASK-183 输入覆盖准备](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-183-reference-bearing-resource-coverage-preparation.md)。
   用户当前尚无副本，先对齐采集范围；尚缺准确目录/文件路径，不在本轮搜索、读取或采集。
2. 用户提供有来源证明的最小副本，或另行明确授权精确采集路径、文件数/字节/时间预算后，
   才冻结最小采集与准入执行卡；原工程 `F:\work\ZT\Client` 当前仍禁止访问。
   若不知道文件名，候选发现还需单独限定目录、扩展名、候选上限与读取预算，不混入复制阶段。
3. 输入准入后，独立清点真实引用与候选延期预期，确认支持边界；未知/不支持形状先记录并停止。
   需变更候选规则时另行讨论，不能将 Unsupported 当作 PASS。
4. 每个单样本真实差分须另行冻结唯一输入、独立预期、默认/候选2次调用、时间/内存/闭合护栏
   和首失败停止规则，并单独授权；不能沿用 TASK-182 授权。覆盖项可来自不同最小样本。
5. 所需真实引用与 Material 覆盖门槛关闭后，才讨论 Slice D 的 Snapshot/Query 独立设计与授权。
   集成、Unity、FullBuild、性能及发布仍各自验收，生成控制、词法清点和单样本差分均不替代它们。

## 2026-10-29 当前结果与最小后续准备

上文2026-10-28的“尚无副本／尚未准入”等表述保留为历史阶段；当前状态以下列更新为准。

- [TASK-184](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-184-sealed-material-comparison-preparation.md)
  已完成最小 Material 空根字段支持修复及生成控制；随后单份封存 Material 真实对照 PASS/match，
  default=1、candidate=1、executed=2、imported=0、pending=0。两边各2条 external Facts、
  3条 diagnostics，候选2条 DeferredFields 与事前独立预期一致。稳定封存后限定只读 Verifier
  复核 PASS；测试路径/历史门槛表述的非阻塞 FOLLOW-UP 已在活文档澄清，旧 artifact/seal 不改。
- [TASK-183](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-183-reference-bearing-resource-coverage-preparation.md)
  的事件非空 external 对象参数真实样本验证为 `DEFERRED_BY_USER / NOT_VALIDATED`；PPtrCurve
  external 缺口仍独立 `OPEN`。Role 内容扫描仅部分完成：已扫3214份 anim、226个事件对象参数
  均null，4846个eligible资产未读，另3份超大anim跳过；这不是整个项目的使用频率统计。
- 已发现的 `genericBindings[93].script` external 词法线索可另行提出真实 binding 覆盖，见
  [TASK-185 最小提案](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-185-binding-reference-animation-comparison-proposal.md)。
  当前只准备文档，不授权读取源、复制或运行；不回写旧发现推荐，不替代 PPtrCurve/events 缺口。

下一步先对齐 TASK-185 的精确两文件复制身份准入，再分别准入独立形状清点、必要入口控制和
单份封存副本对照。Slice D 的 Snapshot/Query 仍须独立设计与授权，本轮不启动；Unity、FullBuild、
target 解析、性能和发布验收也不由这些结果代替。

## 2026-10-29 最新接续：进入 Slice D 设计准备

TASK-185 已完成 binding external Animation 的封存准入、独立清点及 Infinity 窄修复后的真实对照，`task185-comparison-20261029T065100Z` 为 PASS/match。default/candidate 各一次，均270 occurrences、2 external Facts、268 diagnostics；candidate 的265条有序 DeferredFields 匹配独立预期。新增 Infinity 生成控制目前仅有编译证据，不能视为实际运行通过。

依最新用户决定，PPtrCurve external 与非空事件对象 external 的真实样本覆盖均记为 `DEFERRED_BY_USER / NOT_VALIDATED`，暂不作为当前后续推进的前置阻塞；保留已有生成契约和未验证边界。本次补扫的1451条路径全与旧清单重合，新增覆盖0，“使用中可能较少见”仅为工作判断。

下一步进入 [TASK-186 Snapshot/Query 设计准备](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-186-snapshot-query-design-preparation.md) 的 D1：对齐 Base 发布门槛、资源身份/generation 绑定、增强能力与无执行器状态、查询完整性及版本兼容。先设计并冻结，再单独准入隔离存储/查询 POC；不直接切换生产 Provider、改数据库或启动 FullBuild。真实增强消费者与性能收益仍无交付证据。

### TASK-186 第一阶段具体接线准备

用户已同意第一阶段职责为“基础结果存储 → 基础快照发布 → 基础查询的隔离验证”。现已形成 [具体接线设计与执行卡](task186-base-snapshot-wiring-design-20261029.md)，明确harness开发schema、全身份/有序Base明细的hash覆盖、复用发布链、固定generation内部只读入口、32项主控制及允许文件/预算。本轮仍为设计待确认，未进入源码实现。

相邻Infinity生成控制需先对齐测试报告16组/48入口与旧launcher Export清单；拟窄修后独立运行，当前仍无新增A16执行PASS。真实输入接线、增强、旧IPC变更、生产迁移、Unity/FullBuild与性能仍不在本阶段范围。

### TASK-186 最新执行状态：基线PASS，实现偏离已撤回

2026-10-29独立基线 `task186-baseline-20261029T083203Z-5e051053` 为PASS_BASELINE_ONLY：普通aggregator locked restore/build及2资源生成库的关闭重开采集成功，逻辑hash=`2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52`。

随后实现错误地转向独立store/publisher，并在前置未运行及首次失败后继续尝试。主会话已停止并封存、撤下草稿及selector；仅保留报告/Export计数修正和旧查询harness拒绝分支，当前源码未重新编译。草稿6项输出不纳入正式结果；Infinity/Export未执行，正式主控制0/32。原基线证据不变，详情见执行卡第12节；后续仍必须复用既有单写入器和发布链。旧入口记为DEPRECATED/EXIT_REQUIRED，退出项OPEN，不新增兼容能力或无条件保留。

