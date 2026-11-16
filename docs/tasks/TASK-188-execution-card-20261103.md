# TASK-188：搜索、分页与一跳引用执行卡

日期：2026-11-03。状态：`DEVELOPMENT_ISOLATED_VALIDATION_PASS`。用户已同意
[最小契约](TASK-188-base-search-reference-contract-proposal-20261103.md)并授权继续。

## 范围与交付

A 搜索/公共分页 → B 一跳正反引用 → C 正式协议、MCP 与 Unity 查询入口源码接线。
实现、自检和直接回归修复在本轮授权内；隔离生成数据用于验证，不访问或变更真实工程。
本卡不包含真实分发/安装、现场运行、scope调整、Index、扩类型、递归图及存储迁移。
现有 dirty 状态和旧失败证据全部保留，不 commit/push/reset/delete。

冻结工具名为 `res_search_base`、`res_base_dependencies`、`res_base_references`；
操作名分别为 `search_base`、`base_dependencies`、`base_references`。
status/get_base 继续原 v2；新分页查询使用 `resdb-query-ipc-request-v3` 与
`resdb-query-ipc-response-v3`，共享正式 Service/调度/session，不恢复旧图后端。
旧操作及旧协议拒绝规则保持，v3不静默降级。

分页载荷 schema 为 `resdb-resource-base-page-v1`，包含 operation、mode、发布及运行
身份、coverage、generation、view=`stored_base_facts`、query/resource_type/guid、limit、
items、returned_count、has_more、next_cursor、target_in_base、watermark_state。
每项提供完整来源 identity 与可空 fact（搜索项 fact=null）；图项 fact 原字段保真。
搜索 target_in_base=null；出向根必须在Base内；反向目标不必在Base内。

query/type/limit/字面搜索、BINARY排序及键集分页沿用已确认契约。cursor最大4096字符，
采用有版本的有界Base64URL JSON，严格键集及UTF-8检查，绑定操作/条件/limit/身份/
generation/排序规则与最后键。它不是权限凭证。上下文不符 invalid_cursor；当前选定
generation不符 generation_changed。校验先检查上下文，再检查generation，不跨代续页。
原8MiB/4096行、活跃10秒、排队5秒、32项队列和单活跃边界保持。

## 修改清单

- 正式查询：`FormalResourceBaseQuerySession.cs`（允许拆partial）、
  `FormalBaseQueryContracts.cs`、`FormalBaseQueryCodec.cs`、`FormalBaseQueryDispatcher.cs`、
  `ExternalQueryPipeBroker.cs`、`ProductionProjectService.cs`；新增分页contracts/cursor/
  reader/service文件，复用现有formal表，不修改存储表和发布库。
- 协议：共享 `Tools~/query-transport/ExternalQueryWireProtocol.cs` 及必要新增v3文件。
- MCP：`ExternalMcpBridge.cs` 与直接参数/契约验证依赖；工具注册列表。
- Unity：formal query adapter、ProjectWindow Query页、注册器及直接受影响测试。
- 验证：新增 TASK-188 生成控制、Program selector及有界runner的直接接线，必要普通
  构建/Editor静态编译验证脚本。只新增隔离证据，不扫描或改变真实工程。
- 文档：本任务、提案、PROJECT_STATUS、ROADMAP；忽略目录保存源码快照和原始输出。

## 验证与收口

按提案第7节覆盖搜索、分页、正反引用、cursor拒绝、空结果和字节/时间/取消边界；
验证v2原行为、v3严格请求/响应、旧操作拒绝，以及MCP/Unity源码接线。使用新RunId，
保留首次失败后在新attempt修复重跑，不覆写旧结果。开发自检与独立只读核验分开；
独立核验绑定完成后的文件摘要，不派发额外开发或扩大审核。

隔离/静态通过不宣称真实Unity、目标AI、全工程、性能或发布验收。真实安装与现场
衔接必须先有可复核产物，再按该阶段范围安排。

## 开发交付结果

已实现 A/B/C：逻辑路径区分大小写的字面子串搜索、BINARY 键集分页、一跳出向/入向
查询；公共 reader、pipe、MCP 三工具与 Unity Query 模式均接线。图查询保留逐条原 Fact，
没有去重、递归或增强。v2 status/get_base 与旧入口拒绝规则保持。

- 核心新 attempt 通过 6 组生成控制及 27 项 transport 检查，harness/production 构建
  均为 0 warning / 0 error；覆盖 cursor 上下文/换代拒绝、字面搜索、类型、Unicode 排序、
  引用多重性、Int64、范围外/内建目标、空结果、字节/时间/取消及 v2 回归。
- MCP 使用真实 SDK stdio 和产品 bridge，显式 fake pipe responder 完成 3 次成功页查询、
  10 次非法参数拦截及 1 次 freshness 拒绝；它不替代正式数据库控制或目标 AI 验收。
- 62 个 Editor 源文件与两份受影响测试静态编译通过；隔离 .NET adapter 运行 3 项控制
  通过。未启动 Unity Editor 测试或 UI 现场验收。
- 独立只读核查覆盖 core、transport 和入口接线；具体结论和摘要保存在忽略证据目录。
  core/入口有起止摘要，transport 未记录开始摘要，只绑定结束快照；不将源码核查视为运行验收。
  core 发现的无序终页接收问题已补严格 BINARY/ordinal 顺序校验，新增 4 项负控并在新 attempt 通过。

开发失败均保留：MCP 参数字典编译签名、空引用生成 fixture、Editor 缺 using 已修复；
MCP 测试脚本两次锁文件/RID 配置错误在新 attempt 调整通过，未改锁文件。未访问/修改
真实工程，未安装新包、操作真实服务、Index 或改变 scope/profile。

开发阶段当时未验收的真实分发/安装及 Unity/目标 AI 现场分页消费，后续已按
[现场执行卡](TASK-188-distribution-and-live-acceptance-20261103.md)完成有界验收；该结果
独立于本开发阶段的隔离控制。代表性规模性能与 freshness 仍未验收。
反查当前没有 target_guid 索引，不能外推整工程性能；Unity adapter 对 cursor
做词法及换代检查，完整上下文由服务端/public reader 校验，畸形词法合法令牌的提前拒绝
作为非阻塞 follow-up 保留。
