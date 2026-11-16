# TASK-186：最小正式 Base 消费者契约草案

日期：2026-10-30。状态：`CONSUMER_CONTRACT_DRAFT_READY / INITIAL_TYPES_CONFIRMED`。

用户已明确首批限定Material / Animation，按类型声明覆盖范围。本文完成该范围内的契约提案；其余协议名、版本值、生产接入和分片为待确认设计，不表示已授权部署或运行。当前开发存储证据为5/18602、443文件source=`ffc101659c9df05343d579ba187e08a310f8b8f7d4a4c353fdfada048bf4f387`。本轮只读核对实现并编写文档，没有改源码、构建、启动服务或调用Provider。

## 1. 首次交付的用户行为

首个external消费者复用现有Sidecar `mcp-bridge` 与Project Service named pipe。提供单资源读取工具`res_get_base`，用户输入GUID；服务在选定generation内取得完整资源身份，返回该资源有序Facts、逐条诊断及延期字段。`resdb_status`说明Base是否可用、当前generation和覆盖范围。Unity后续提供相同能力的最小展示，不要求用户填写source hash、epoch或strategy。

首批支持Material（`.mat` / class 21 / root Material）与Animation（`.anim` / class 74 / root AnimationClip），均按已注册策略及其受支持形状准入。扩展名只是候选发现依据，实际类型/根节点不匹配不能按成功资源跳过。现有两个稀少Animation对象引用样本的暂缓状态保留，类型支持不表示所有Unity序列化形状已验收。

输出保持Provider事实语义：目标状态仍可为`unresolved`；延期字段是描述，不表示创建了增强任务。本期不提供Search/Dependencies/References、详细曲线/材质值增强、目标解析或工程依赖图完整性承诺。

## 2. 正式producer及发布来源

首期复用现有正式Full Rebuild命令与worker/单writer/publisher链，由用户显式启动建库。查询只打开已发布结果，不能隐式建库、调用Provider、修库或重试发布。现有开发selector、封存副本库及5/18602 active均不作为正式输入；正式普通编译的producer/reader/schema必须成套接入。

生产清单形成规则：在显式项目配置的资源根和排除规则内，发现全部`.mat`/`.anim`候选；冻结其GUID/path/source hash/策略及本次BuildEpoch后再产生结果。覆盖记录至少包含：`resource_types=[Material,Animation]`、实际逻辑资源根、排除规则身份、预期清单hash、预期/完成数量、显式排除的其他类型数量。根及规则使用逻辑路径和配置hash绑定，不暴露机器绝对路径。

类型之外的资产在选择覆盖清单时明确排除；已入选的Material/Animation若meta缺失、GUID冲突、源漂移、形状不支持或解析失败，整个候选拒绝发布，不缩减清单后声称全部成功。有效清单允许为空，状态必须明确`resource_count=0`，不能借此宣称查询到某个资源。空清单的正式行为需要在执行卡加入生成控制；开发18602非空约束不能直接沿用为已实现证据。

首次正式能力仅承诺冻结清单内两类型的Base完成，不承诺整个工程或磁盘当前内容已覆盖。首期watermark保持明确`not_observed`，不复用旧图的Fresh推导。`require_fresh=true`返回`freshness_required`；false允许读取最近合法发布generation，响应明确水位未观测。

本期增量更新暂不晋级：Base模式下旧增量/旧图发布入口应在副作用前明确拒绝，已有watcher事件不得触发旧writer重新覆盖Base active。只有已接入并通过新契约校验的Full Rebuild可以激活新generation。普通服务启动后遇到旧active只报告Base不可用，不自动迁移/建库。此规则需与producer同片验证，不能只改查询分派。

## 3. 正式版本及身份提案

| 层 | 提案 | 明确职责 |
| --- | --- | --- |
| SQLite原生格式 | `user_version=5`，本提案不新增原生格式升级 | 现有聚合器表布局；不能作为是否支持Base的唯一判据。 |
| 正式Base元数据 | `schema_version=1` | 与以下正式schema联合判断。开发18601/18602均拒绝，版本数字不作大小比较或自动升级。 |
| staging / coverage | `resdb-resource-base-v1` / `resdb-resource-scope-v1` | 标识正式Base候选及两类型覆盖契约。 |
| payload | `resdb-base-payload-v1` | 原始Base持久化载荷；诊断沿用无损字段契约。 |
| active / manifest | `resdb-base-active-generation-v1` / `resdb-base-generation-manifest-v1` | 绑定完整库hash/bytes、logical hash和generation，覆盖声明进入同一完整性保护。 |
| 查询结果 | `resdb-resource-base-query-v1` | 新单资源查询载荷，不复用旧query_schema_version 1～3。 |
| IPC envelope | `resdb-query-ipc-request-v2` / `resdb-query-ipc-response-v2` | 显式新协议；不把Base塞入旧严格v1 envelope或自动回退。 |
| Provider身份 | 既有strategy、`resdb-base-facts-v1`及`resdb-enrichment-facts-v1` | Provider语义版本独立于SQLite、Base载荷和IPC版本。 |

这些值是待确认提案，当前实现常量仍18602/dev-v2。正式落地须新建明确的schema准入分支，抽取可复用实现并保留开发验证隔离，不能直接删`#if`后接现有开发库。

项目身份复用正式project配置：ProjectId为小写UUIDv4、InstanceId/ConfigHash为64位小写hex。资源身份保留ResourceGuid、LogicalPath、SourceHash、BuildEpoch、StrategyVersion、BaseSchemaVersion、EnrichmentSchemaVersion七项；本次真实UUID BuildEpoch原样贯通，不替换为generation或固定开发值。打开库后再次校验库内项目绑定，不能只信pipe名称。

## 4. 请求及单generation行为

v2仅识别`status`与`get_base`两个operation；未知schema/字段/operation明确拒绝。`status.requests=[]`；`get_base.requests`必须恰好一个对象，必填`guid`为32位小写hex，可选`expected_identity`必须是完整七项身份，拒绝部分身份对象。正常调用只传GUID。

请求沿用project identity、request_id、require_fresh。客户端只发送v2；服务识别旧v1请求时明确返回旧v1失败envelope及`operation_retired`，不会进入旧manager/session。无法取得合法request_id的无效frame按协议关闭连接。客户端收到未知/错误响应schema或旧成功载荷必须失败，禁止降级或重连到旧模式。

每次调用先选择一个合法active revision，随后全部结果固定于该generation；途中发布切换不会把G1身份与G2明细混合。下一次独立调用可选择新generation，本期不提供跨请求租约或游标。传入expected_identity与所选generation不匹配时明确返回`resource_identity_mismatch`。

GUID不在所选覆盖清单时返回`resource_not_in_scope`，不推断其已删除或不存在。仅凭GUID且库内没有它的类型证据，不能伪造`resource_type_unsupported`或空成功结果。

## 5. 成功载荷与保真

成功结果包含：`schema`、正式project identity、generation、publication_state=`published`、完整coverage声明、watermark_state、资源七项identity、Base status/reason、facts、diagnostics、deferred_fields及nullable descriptor_identity。`status`响应使用独立`resdb-resource-base-status-v1`载荷，包含available/unavailable、原因、支持类型；有合法active时附generation和覆盖声明，不返回虚假的Fresh。

三类数组按各资源ordinal从0连续排序，重复Fact保留；NULL、空字符串、空数组和不存在descriptor各自有明确意义。保留完整SourceDocument四字段、SourcePath/FieldPath/行列、Fact target/evidence/meta字段、诊断code/relation及三项raw；不在服务或bridge归一化raw文本。规范化字段不能覆盖原文。开发DTO仅是字段对照，正式响应不能直接依赖内部record默认JSON布局。

wire采用snake_case命名。所有Int64字段（如DocumentClassId/Anchor、FileId、source line/column及长计数）用规范十进制字符串或NULL，避免MCP后续JavaScript处理中丢整数精度；Int32 ordinal/document_index/serialized_type保持JSON整数，Stripped为boolean或Fact原有nullable boolean。raw字段始终保持Provider原字符串或NULL，包括正号及前导零。此wire表示提案需专门往返和边界控制，不能以既有内部JSON往返代替。

本期返回一个资源的完整载荷，无分页及静默截断。超出有界响应预算时返回`query_result_too_large`，不能返回成功加truncated、只返回前N条、隐藏diagnostics或把剩余数据算作已增强。

## 6. 预算、取消和错误

复用现有传输/调度预算作为首期上限提案：请求≤1MiB、完整响应frame payload≤8MiB（含envelope）、pipe clients≤8、监听器4、待调度调用≤32、排队≤5秒、活动查询≤10秒、连接≤2秒。本期每请求一资源，不增加无限batch或长期session租约。执行卡还需冻结生成输入规模、进程内存/总时间和精确RunId。

正式reader按GUID读取选定generation的资源及明细，不能照搬开发`ReadSnapshot()`每次将全库所有资源/明细装入内存。发布时全库验证与查询时generation完整性验证/单资源读取各有责任；保留hash/身份校验，但不能每个请求重复全库materialize。首次打开大库的验证也纳入时间/取消预算，未完成验证不能借用旧session返回成功。

读行、字段编码及响应组装全程检查取消/大小预算；包括超长单字段，不能先无限制分配完整JSON再判断8MiB。断开或取消后停止查询/编码、释放调用资源，不触发建库/发布。只对已组装且通过预算的完整响应开始写frame；若写入中途取消/断开，关闭该连接，客户端将不完整frame视为失败，不把部分字节解释成成功。

| 条件 | 对外行为 |
| --- | --- |
| 请求/project不合法 | `invalid_arguments`；协议结构无法恢复时关闭连接。 |
| 无Base active/只有旧或开发库/损坏发布 | `query_unavailable`，status给有界原因；不读旧图或自动修复。 |
| GUID不在清单 / expected不符 | `resource_not_in_scope` / `resource_identity_mismatch`。 |
| 请求Fresh | `freshness_required`；水位未观测不能成功。 |
| 队列满 / 排队或活动预算耗尽 | `server_busy` / `query_budget_exceeded`，资源闭合。 |
| 完整响应超预算 | `query_result_too_large`；结果不截断，active不受影响。 |
| 旧操作 / 旧独立mcp模式 | `operation_retired` / 启动前明确失败；不调用旧查询后端。 |
| 客户端取消/断开 | 保持取消语义并关闭该调用，不伪造业务成功。 |

内部异常不泄漏绝对文件路径或堆栈；日志保留具体原因及request/generation绑定，公开错误不能混为“资源不存在”。

## 7. 旧入口退出与交付顺序

采用一次明确切换，不增加长期old/Base兼容路由。新producer、服务v2、bridge及Unity入口处置在切换前成套就绪；普通源码/生成闭环先验收，再单独准入实际项目切换。新链路未就绪时不提前让用户界面指向半接通服务。

| 片 | 最小产物及验收边界 |
| --- | --- |
| C1 正式契约与schema/存储核心 | 冻结本文提案、覆盖元数据与空清单行为，抽取正式可复用存储/发布/单资源reader；仅生成输入及普通/Harness构建，不接真实host。开发/正式schema互拒、无损字段、身份/完整性通过。 |
| C2 正式producer与服务通路 | 在既有Full Rebuild worker和broker接完整链路；普通构建生成fixture经实际pipe读取。失败不发布、G1保持、v2/schema/范围/预算/取消通过；旧writer/增量/operations不得反向覆盖。 |
| C3 首个消费者及入口切换准备 | `mcp-bridge`注册`res_get_base`和Base状态，旧res_search/res_get/res_dependencies/res_references从工具列表退役、已缓存调用明确拒绝；Unity旧Query按钮同步禁用并说明退出，新最小展示按同一契约接入。独立Sidecar `mcp`旧模式在启动副作用前明确失败，引导`mcp-bridge`。 |
| C4 实际切换与归档 | 另行准入一次受控正式项目验证；确认全部保留调用点后归档旧manager/session/consumer专属实现及测试。既有数据库/配置/封存证据保留，不删除、不迁移、不停止外部进程。 |

C1～C4是实施划分提案，不是本轮执行许可或PASS。C2的“服务接入”指生成闭环，C4才是实际工程切换。E1需本文提案确认才可标完成；E2～E4保持未执行。

## 8. 执行卡必须覆盖的控制及本轮交付

后续各片按最邻近职责冻结控制：正式普通构建可达/开发隔离；两类型/空清单/错误形状覆盖；项目及七身份绑定；无损字段及Int64 wire边界；同generation完整数组；候选失败/G1保护；schema/文件hash/logical hash拒绝；旧v1及cached旧工具拒绝；8MiB临界和超长字段；队列/活动超时、取消/断开资源闭合；reader不全库装载；增量/旧publisher无副作用拒绝。精确分组、控制ID、调用次数、文件清单、预算及RunId须随各片执行卡冻结，不在本文编造运行数字。

本轮交付本草案与原三份状态文档索引，实施源码保持443文件无漂移。证据根=`.codex-artifacts/task186-consumer-contract/task186consumercontract20261030a/`，保存修改前文档/dirty状态、源码manifest及收口只读回执。本轮无构建、新控制、真实资源读取、F:扫描、Provider调用、服务/Unity启动、子agent、commit/push/部署。

## 9. C1具体实施卡已准备

用户继续后已形成[C1正式Base存储核心执行卡](../tasks/TASK-186-c1-formal-base-storage-execution-card-20261030.md)，状态`EXECUTION_CARD_READY / IMPLEMENTATION_NOT_STARTED`。卡内明确正式schema_version=1与开发18602显式profile隔离、普通共用核心、两类型覆盖/空清单、有界单资源reader和既有发布链复用；允许文件、8项固定新控制、DG紧邻回归、普通binary独立调用、唯一RunId/预算/首失败停止均已列清。

C1卡等待确认后实施，不能视用户仅确认首批类型即批准全部wire/消费者草案。C1只冻结其存储/发布/内部reader部分，v2 IPC、wire编码、正式producer/host/增量退出和消费者C2～C4仍待后续阶段。本轮准备不修改443个实施源码或产生新运行PASS。
