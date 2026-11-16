# TASK-189：正式 Base 更新与 freshness 分片提案

日期：2026-11-03。当前增量：用户已同意分片方案；
[A片执行卡](TASK-189-a-refresh-execution-card-20261103.md)已完成隔离验证与收口，
[B片契约](TASK-189-b-observation-confirmation-contract-20261103.md)已完成设计与文档收口，
[C核心](TASK-189-c-maintenance-execution-card-20261103.md)已完成产品接线及生成控制；
完整Service循环和真实现场仍待单独验收。下文保留提案形成时的源码核查、设计依据与范围。

承接 TASK-188 的有界交付。本次只核查仓库源码并形成方案，没有修改产品、运行测试、
访问真实工程、调用 MCP、触发 Index 或启动 Unity/Service/worker。下述分片是建议，
不表示已实现、已冻结 freshness 新协议或已授权真实工程变更。

## 1. 用户目标与建议顺序

让已覆盖的 Material / Animation 在修改、移动、新增、删除后得到正确的新 Base，
并能区分“完整旧代仍可读”和“变化已确认应用”。先验证更新正确性，再接观察与确认。

|分片|交付目标|完成后仍不能宣称|
|---|---|---|
|A：隔离完整候选替换|用现有正式 Full 路径，验证变化后的候选、发布与查询一致；失败保留旧代|自动增量、变化队列追平或 fresh|
|B：观察与应用确认契约|明确观察身份/水位、离线区间、确认顺序及查询所选 generation 的对应关系|只有契约或状态模型不等于运行接线通过|
|C：正式维护接线|按 B 冻结结果接入 Service 调度、发布后确认及查询；隔离验证后另做分发和现场卡|不直接外推整工程规模/性能或全部异常恢复|

推荐先做 A，继续沿用现有类型、范围、parser 并发1和发布机制。完整范围重建是第一片
的验证策略，每次只处理隔离 fixture 的已声明小范围；不增加真实工程自动全扫描，也
不把它称为按变化量工作的增量算法。是否做部分资源复用，应由后续工作量及预算决定。

## 2. 当前源码事实

|位置|已确认事实|对下一片的影响|
|---|---|---|
|ProductionProjectService.RunAsync / RunFormalAsync|formalBase 提前进入独立循环；该循环处理显式任务与查询，不走后面的 legacy watchers/import queue drain|不能从旧维护循环存在推导正式 Base 已自动维护|
|ProductionIndexJob.RunAsync / IndexWorkerFormalBaseHandoff.Validate|正式请求要求 Full plan、完整候选、Material/Animation 与并发1；非空 targeted/subtree 选择不被接受|首片复用 Full；不为测试绕开接纳规则|
|UnityResDBFormalImportCapture.Record|已有导入/删除/移动观察可写入项目绑定的队列|仅有持久观察不代表已应用到正式发布代|
|FullRebuildIncrementalProduction / FullRebuildImportQueueV2|已有历史 intent/outcome/确认链路；正式循环尚未接入该消费者|复用前逐项核对 payload、覆盖与代身份；不直接确认旧队列|
|FormalBaseQueryDispatcher、FormalBaseQueryService、FormalBasePageQueryService|require_fresh=true 在正式入口/服务中直接拒绝|不是少跑一次现场验收；还缺正式 freshness 生产与组合能力|
|FormalBaseCoverage.Validate|当前覆盖契约要求 watermark_state=not_observed|不能只改 UI 或去掉 require_fresh 拒绝来制造 fresh|
|FormalResourceBaseQuerySession / ImmutableGenerationPublisher|查询选不可变代，既有发布链验证候选并原子切换 active 指针|更新继续生成新完整代；不原地修改已发布库|
|UnityYamlFormalBaseProducer|当前上限为128资源、单源1MiB、源总量32MiB|第一片维持这些能力边界，不外推生产规模|

历史 Editor incremental-reconcile 契约读取 AssetDatabase 的最终依赖集；其去除 dangling
edges、delta sequence 和 freshness 规则不能直接覆盖正式 source-visible Facts 契约。
正式事实仍保留目标 GUID/FileID 和 unresolved 状态，不因目标出范围或删除而删去
仍存在的源引用。旧查询入口继续退出，不增加兼容迁移后端。

## 3. A 片拟定职责与实现边界

优先补充分组控制，复用已有 generated fixture、正式生产 scanner/worker、writer、
publisher 和只读查询入口。若发现问题，仅修本片直接触发的更新/替换回归，并保留
首失败和新 attempt；不扩为历史维护系统全面重构。

拟涉及：新增 `Task189FormalRefreshControls.cs`，既有 Program 测试 selector 和
Run-Contract-Tests 接线，以及确有失败证据时的 ProductionIndexJob、
IndexWorkerFormalBaseBuild、ResourceBaseStorageProfile、ImmutableGenerationPublisher、
FormalResourceBaseQuerySession / 页查询直接依赖。执行前按实际接线补齐具体文件清单。
不改默认 profile、正式 schema/wire、五工具目录或真实消费者配置。

每个场景使用生成源与 .meta、小范围独立目录和新 generation/build_epoch；通过正式
接纳校验，不手工写 SQLite 行来冒充更新，不预置新查询结果。比较新资源身份时应重算
新 build_epoch、source_hash 与 coverage hash；不能要求它们等于旧代，也不能忽略
这些字段。未变资源的新事实内容应保持，构建身份仍属于新候选。

## 4. A 片验收矩阵

|场景|必要结果|
|---|---|
|修改 Material 引用|get_base/出向/反查同时反映新 Fact；旧目标反查不残留该源旧 Fact；诊断/延期逐项正确|
|修改 Animation|按同一动画策略更新支持形状及 source_hash；可生成非空支持引用，不宣称补齐延期真实样本|
|新增支持资源|search/coverage/expected 集新增该 GUID；不丢未变资源|
|同 GUID 移动及移出/移入 scope|identity 与 Fact/diagnostic 的 source_path 正确变化；不残留旧路径；移出不等同删除目标引用|
|删除源资源|新代删除其 identity/result/出向 Facts/diagnostics/deferred；其余资源逐项保持|
|删除被引用目标|删除目标作为源的记录；存活来源中的原引用仍保留，目标可在 Base 外，不伪造全工程解析成功|
|同路径换 GUID / 重复 GUID|合法替换清除旧源；重复身份拒绝整个候选，旧代保持|
|最后一个支持资源被删除|验证空 expected/complete 的正式候选、发布与空搜索；若当前能力不支持，应明确错误并保留旧代，不能伪报成功；具体产品行为需在 A 执行卡冻结|
|无语义变化 / 同大小同时间内容变化|不累积重复 Fact；相同 length/mtime 不能代替 source_hash 或被用作唯一变更依据|
|读取期间发布 / 旧 cursor|单次读取绑定一代，禁止混代；换代后旧 cursor 精确拒绝；已经打开的旧 reader 可读性按既有锁/持有契约核查|
|候选失败、取消、发布故障|按已有发布故障点核对 active 原子性：切换前保留旧代；若切换已发生须如实报告已发布状态，不伪报未发布或自动回滚|
|schema/覆盖/预算回归|原版本职责及上限保持；require_fresh 继续拒绝；不确认变化队列、不创建增强任务|

普通构建与相关控制通过后停止扩测。控制须检查完整 identity、Facts、diagnostics、
deferred、coverage、active 指针及旧代摘要，不只比较资源数量或 published=true。
本片不测真实 Unity/MCP，不引用 TASK-188 的两资源时序作为性能结果。

## 5. B 片必须解决的契约问题

下面是设计约束，不是已冻结的新字段/状态或版本号：

1. 观察必须绑定 project/instance/config、生产者会话/启动身份和单调水位；离线区间、
   queue 缺失/损坏/overflow、域重载和生产者身份变化不能按“没有待处理文件”当作追平。
2. 观察只是候选变化证据。完整候选发布结果需绑定所消费 fence、水位及源/.meta 身份；
   构建中再有变化不能被一次确认吞掉。相同 length/mtime 不足以证明当前内容一致。
3. 持久的 applied 确认只能在验证发布结果及 generation 身份后发生。发布后确认前崩溃
   必须可核验恢复；不得先删队列再发布，或把旧 payload 的 outcome 当作正式 Base 成功。
4. 查询选择的 generation 与实时观察状态需一致核对；响应组装期间变化必须阻止 fresh。
   明确 freshness 是相对于已确认观察 fence 的证据，不承诺原子感知所有文件系统修改。
   要声明在线 fresh，需另外定义生产者在线性、观察覆盖和离线补查前提。
5. 不可变 generation 中的 coverage 与实时观察状态职责分开；不能原地改旧库 watermark。
   新响应字段/版本、严格 decoder、MCP/Unity 呈现及 require_fresh 的放行条件需一起冻结。
   是否用独立实时证明或新版本 generation 证据，在 B 中比较实际接线后确定。
6. 自动调度仍由单个 Service/worker 所有权控制，合并积压并保留取消/预算；查询不触发
   构建、扫描或修复。观察失败时旧完整代可按明确边界读取，不能称 fresh。

## 6. 本次准备结果与下一步

推荐下一执行片为 A：先冻结上述更新/替换语义和小范围控制，再实施隔离验证。
最末资源删除建议定义为可发布空的已声明覆盖，以免旧资源永远残留；源码覆盖计数允许0，
worker/writer/publisher 的整条空候选能力仍待 A 验证。A 不改变 require_fresh 契约。

后续A片已冻结并验证“允许发布空Base”：完整scanner/实际worker/正式reader链路通过，
无须修改现有产品实现。更新、失败保持、空候选和已有版本职责的开发控制已收口；
后续B已形成[观察与freshness契约](../contracts/formal-base-observation-and-freshness-v1.md)：
新正式观察epoch、外置应用凭据、A/B稳定性和显式v4协议。当前仅设计完成，
后续C核心已实现显式v4证明并通过生成控制；v2/v3仍固定拒绝freshness。
未接真实工程维护，完整Service循环与现场仍按后续验收范围处理。

只有后续需要安装、真实输入修改、重新 Index 或现场维护运行时，才按可审阅产物明确
新增真实工程操作范围。本次无需用户关闭或重开 Unity，也无需继续现场查询。

源码依据位于同包的 `Editor/Watch`、`Tools~/project-service-poc`、
`Tools~/fact-aggregator-poc`、`Tools~/unity-yaml-provider-poc` 上述同名文件；
本次检查摘要与文件 SHA256 另存忽略的 TASK-189 准备证据，避免把具体消费者身份写入版本化文档。
