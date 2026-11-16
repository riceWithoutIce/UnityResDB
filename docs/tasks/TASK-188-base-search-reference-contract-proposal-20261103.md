# TASK-188：Base 搜索与一跳引用查询最小契约提案

日期：2026-11-03。提案原状态：`PROPOSAL_READY / NOT_FROZEN / NOT_IMPLEMENTED`。
用户随后批准冻结并实施；当前开发及隔离验证结果见
[执行卡](TASK-188-execution-card-20261103.md)。下文保留提案形成时的核查范围及设计基线。

承接 [TASK-187](TASK-187-base-consumer-entry-20261103.md) 的首个真实 Base 消费入口。
本轮只核对仓库源码、既有报告和响应，并形成产品范围建议。没有修改运行代码、调用
真实工程工具、访问真实数据库、重新 Index 或扩大 scope。具体消费者资源与身份保留
在忽略证据中。

## 1. 推荐用户流程

先通过文件名片段或路径定位已发布资源，取得 GUID；再查询该资源的一跳出向引用，
或用目标 GUID 查询哪些已覆盖资源引用了它。每条引用能回到原字段与行列证据。

第一批继续限定 Material / Animation 作为引用来源。Texture / Shader GUID 可以作为
反查目标，不因此宣称已实现 Texture / Shader 的 Base 策略或全工程资源搜索。

实施顺序建议为：A 搜索与公共分页；B 一跳出向/入向证据查询；C 正式协议及消费者
接线。此处是方案，不是已冻结执行卡；确认本契约后再冻结 DTO、协议版本和修改清单。

## 2. 源码已具备什么

| 当前实现 | 可以复用的职责 | 不能直接继承的行为 |
| --- | --- | --- |
| `FormalResourceBaseQuerySession` | 正式 active/manifest/数据库及身份校验、只读固定 generation、覆盖和单资源读取 | 目前仅支持 coverage/get_base，没有搜索或图查询方法 |
| `formal_base_expected` / `formal_base_results` | 已覆盖 GUID、logical_path、资源类型、完整身份与 Complete 结果 | 没有独立名称搜索列；路径中的文件名不等同 Unity 对象 `m_Name` |
| `formal_base_facts` | 来源 GUID、ordinal、目标 GUID/FileID、relation、原始字段及行列证据 | target_state 保留原始 unresolved；不是已解析目标目录或全工程图 |
| `FormalBaseQueryBudget` / dispatcher | 单次行数、输入/输出大小、时间、取消、排队及单活跃查询 | 新分页不能先读取全部结果再切页；不能无限扫描绕过时间预算 |
| 历史 `ExternalGenerationQuerySession` | 搜索、分页上下文校验、遍历控制可供源码参考 | 实际查询 assets/reference_edges/target_catalog，且有旧 freshness 和缺失目标推导，不能作为新 Base 后端 |
| 正式 MCP bridge | 两个已验收工具及共享 Service 通路 | 旧 search/get/dependencies/references 在正式 dispatcher 明确 operation_retired，不重新开放 |

正式 Base facts 的主键为 `(resource_guid, ordinal)`；当前建表没有 target_guid 索引。
只读反查可在预算内运行，但尚不能承诺规模性能。若之后需要新索引，应作为独立存储/
发布变更评估，不在已发布真实库上临时创建索引或静默修改 generation。

## 3. 三项最小能力

以下名称均为候选，避免沿用已退役工具名称隐式更换语义。

| 候选工具 | 输入与范围 | 输出语义 |
| --- | --- | --- |
| `res_search_base` | 非空 query，作用于 logical_path；可选精确 resource_type；分页 | 返回已覆盖且 Complete 的资源身份与路径，文件名片段也可匹配；不搜索源文件内容、对象 m_Name、未知类型或范围外目录 |
| `res_base_dependencies` | 已覆盖的精确资源 GUID；分页 | 返回来源资源的逐条一跳出向 Fact，附完整来源 identity；不是递归闭包，也不按目标 GUID 合并证据 |
| `res_base_references` | 合法精确目标 GUID；分页 | 返回当前覆盖内指向该 GUID 的逐条 Fact，并附来源 identity；目标本身不必存在于 formal_base_expected |

搜索建议采用区分大小写的字面子串匹配，不使用正则、通配符、模糊排序或隐式路径
规范化。`%`、`_`、引号等按普通字符处理，SQL 参数化。query 最大 512 个 UTF-16
代码单元，拒绝全空白及 NUL；保留合法输入原文，不偷偷 trim 或大小写转换。
类型参数只接受当前已支持的精确类型名；未知类型返回 invalid_arguments。

搜索结果不加载整个 get_base 明细；需要原始 Diagnostics/Deferred 时继续用 get_base。
出向/入向结果保留现有 Fact 的所有字段，来源 identity 随每项提供；ordinal 表示来源
资源内的原始位置，不改为当前页索引。不去重，不从 Diagnostics 的原始文本构造边，
不将 Deferred 当已有引用，不执行增强。

现有事实保留哪些引用种类，本切片就查询哪些已存储事实；例如对象内部引用或内建
标识仍保留原样，不把每一条 Fact 自动解释成一个可加载的外部资产。

## 4. 目标与空结果的含义

- 出向根不在已覆盖集合中：沿用 resource_not_in_scope，不伪造空依赖。
- 入向根是合法但未覆盖的 GUID：允许查询。可报告 `target_in_base=false`，只表示
  不在本次 Base 身份集合；不能据此判断文件不存在、被排除、包不可用或资源已损坏。
- 原始 target_state 始终原样返回；即使目标恰在已覆盖集合中，也不悄悄改成 resolved。
- 无匹配结果返回成功空页及完整 coverage/generation。入向空页只能说明当前覆盖的
  Material / Animation 中未发现已存储引用，不能输出“全工程无人使用”或“可安全删除”。
- 无引用 Animation 返回空出向列表是合法结果。非空动画引用仍需此前封存样本或
  生成控制验证，不把本次真实无引用样本当作全部动画引用形状验收。

## 5. 统一范围、分页与预算建议

每次响应携带 project_id、instance_id、config_hash、generation、mode=BaseOnly、
coverage、watermark_state，新增能力明确是 `stored_base_facts` 视图；全量与当前页
含义分开。建议 `items`、`returned_count`、`has_more`、`next_cursor`，不提供可能需要
另做全扫描的 total_count，也不把 returned_count 当成总资源数。

建议 limit 默认 50、范围 1～200。搜索按 SQLite BINARY 的 `(logical_path, resource_guid)`
排序；出向按 ordinal，入向按 `(resource_guid, ordinal)` 排序，使用键集分页。
字符串排序规则以明确的数据库规则为准，不假定与 .NET Ordinal 对全部 Unicode 相同。
页内最多读取 limit+1 条结果来判断 has_more，仍须对扫描工作和取消执行时间预算；
不存在“因为返回行少，所以扫描便宜”的推论。

cursor 是长度受限、严格解析的上下文令牌，绑定操作、项目/实例/config、generation、
全部查询条件、limit、排序规则版本及上页最后键。后续页所有条件必须一致；不接受
其他操作或工程的 cursor。畸形/上下文不符与 generation 变化应明确拒绝，建议分别为
invalid_cursor、generation_changed。不跨 generation 拼页，也不自动回退旧查询或
静默重启第一页。客户端令牌不是权限凭证；具体编码与校验在执行卡冻结。

不跨页保存客户端专属长期 session。后续页若 active 已改变则拒绝续页；读取一次响应
仍绑定该次选定的不可变 generation，不混读。原 status/get_base 契约不因新增分页更改。

复用现有 8 MiB 上限、4096 行总预算、10 秒活跃/5 秒排队、队列最多32项及单活跃查询
边界。分页只是有界集合接口，不允许截断一个 Fact 的字段；单页超过字节预算则明确
query_result_too_large，不交付一半编码。require_fresh=true 继续 freshness_required。
新查询预算包含打开、完整性校验、执行及编码成本；不在本片顺带绕过现有数据库验证。

## 6. 接线与退出边界

复用正式只读 session、Service、dispatcher、codec 和轻量 bridge，新增明确的操作及
载荷类型；不启动第二个查询后端，不用旧 assets/reference_edges 来补全 Base。
旧操作继续 operation_retired，旧工具不重新注册。

现有请求/载荷验证是严格的，新增分页字段和操作不能直接塞进旧 DTO。执行卡需确认
请求/响应版本、能力拒绝及跨版本测试，旧客户端不能误接新语义；不做静默降级。
具体 schema 字符串和候选工具名称在接口冻结时一并定稿。

实施切片先用隔离生成输入验证 A/B；正式协议、Unity UI 与 MCP 注册属于 C 的显式
改动范围。真实工程分发/安装及现场调用另行安排，不由本提案触发。现有两资源库
可用于后续有界搜索/反查验收，但本轮没有打开数据库或追加调用。

## 7. 验证门槛

1. 搜索：路径/文件名片段、类型、Unicode、大小写、字面特殊字符、空页；排序及跨页
   无漏无重，响应身份/覆盖准确，不包含未支持类型。
2. 出向/入向：多字段引用同一目标、同一目标被多个来源引用、FileID差异、内部/内建
   引用、无引用资源；原 Fact 顺序/明细保真，范围外目标入向可查，范围外出向拒绝。
3. 分页和预算：换操作/条件/limit/工程、损坏cursor、generation切换、过大单条/单页、
   取消/超时及队列边界。旧查询仍拒绝，原 status/get_base 必要回归通过。
4. 协议/注册/真实AI调用分别验收；真实现场沿用已发布 generation，核对保护文件及
   原进程身份，不重建或扩大范围。生成结果不替代真实工程或规模性能证据。

## 8. 本次对齐需要确认的产品决定

推荐接受以上“三能力、一跳证据、当前两类型来源、范围外目标可反查”的范围。
先 A 再 B 最后 C，第一轮不要求新增类型或递归图；名称查找第一版是逻辑路径的字面
片段检索，独立对象名称检索与全工程未使用判定不在本契约内。

本提案尚未冻结，没有运行代码交付或新增现场验收。确认范围后再形成具体执行卡，
不将本页视为真实工程变更指令。

## 源码依据

- [正式只读 session](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FormalResourceBaseQuerySession.cs)
- [正式存储与发布](../../Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ResourceBaseStorageProfile.cs)
- [有界 DTO](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FormalBaseQueryContracts.cs)、[严格编码](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FormalBaseQueryCodec.cs)、[调度与旧入口拒绝](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FormalBaseQueryDispatcher.cs)
- [当前 MCP 两工具](../../Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/ExternalMcpBridge.cs)、[历史查询参考](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalGenerationQuerySession.cs)
