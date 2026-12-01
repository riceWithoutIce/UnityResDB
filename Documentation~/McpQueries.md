# MCP v1 只读工具与查询适配合同

状态：2026-12-01，查询核心、SDK/HTTP 适配已实现并进入 preview.12，完整候选安装/首次建库及查询通过隔离 Unity 验证；真实 Codex 已完成小型索引状态、搜索、正反向关系、双聊天与启停/重开恢复。真实合成增量与旧视图拒绝/新视图分页已补充验证；更多状态分支及使用效果仍待补充。安装后服务仍需显式 Start，源码存在不代表服务在线。范围与验收矩阵见 [MCP v1](McpV1.md) 及[传输选型](McpTransportSelection.md)，本文仅随源码分发。

## 工具入口

| 名称 | 参数 | 行为 |
| --- | --- | --- |
| `resdb_status` | 无 | 返回服务与索引观察状态；没有索引是成功的状态结果，`can_query=false` |
| `resdb_search` | 可选 `text`、`types`、`sort`、`descending`、`offset`、`limit`、`view_id` | 查询已收录资源，包括作为依赖目标存在的范围外资源，复用现有窗口底层查询 |
| `resdb_get_asset` | `guid` 或 `path`，恰好一个；可选 `view_id` | 精确定位索引资源及其文件级关系计数，不调用 Unity API 搜索或修改资源 |
| `resdb_get_relations` | `guid` 或 `path`，恰好一个；必填 `direction`；可选 `text`、`types`、`offset`、`limit`、`view_id` | 查询已解析的直接依赖或直接引用者，不递归展开 |

传输层将工具名映射为查询操作，拒绝不支持的工具、未知字段、错误 JSON 类型和重复键；不接受数字字符串冒充整数或布尔值。上述四项之外的能力不注册。工具声明只读、非破坏性，不开放 SQL、数据库路径或任意文件参数。当前适配实现位于 `Editor/ResDbMcpTools.cs`，preview.11 随固定 SDK 依赖一起分发并编译，无需用户配置编译符号。

查询核心使用 C# DTO，不能单靠 DTO 的默认值发现非法或重复 JSON 字段。适配层在 SDK 生成 JsonNode 前对原始 HTTP JSON 做重复字段检查，并在工具调用中返回 structured content 和等价文本 JSON；生产服务源码已接入生命周期与调度，见[Editor 服务合同](McpService.md)。

## 参数语义与上限

- `guid`：32 个十六进制字符，大小写均可，查找前转为小写；全零和非法字符返回 `invalid_guid`。不将特定前缀当作内置资源证明。
- `path`：精确、区分大小写的工程相对索引路径，使用正斜杠，以 `Assets/` 或 `Packages/` 开头。不接受绝对路径、盘符、反斜杠、空路径段、`.`、`..` 或控制字符；最多 1024 个 UTF-16 代码单元。不通过磁盘路径猜测另一资源。
- `text`：名称或路径包含条件，最多 256 个 UTF-16 代码单元，无控制字符。沿用现有 SQLite `LIKE` 语义，`%` 和 `_` 是通配符；不悄悄改成正则或纯字面量匹配。省略或空字符串不限制文本。
- `types`：精确扩展名数组，最多 32 项，每项最多 64 个 UTF-16 代码单元，不带点、斜杠、冒号或控制字符，例如 `["mat", "prefab"]`。匹配不区分大小写。省略表示全部，空数组表示不匹配任何类型；空字符串项可匹配无扩展名资源。这里不是窗口中的资源类别显示名称。
- 搜索的 `sort`：`name`（默认）、`type`、`direct_dependencies`、`referenced_by`；`descending` 默认 false。同值继续按路径、GUID 稳定排序。关系结果沿用路径、GUID 顺序，不提供搜索排序参数。
- 分页 `offset` 默认 0，必须为非负 32 位整数；`limit` 默认 25，范围 1–100。超限明确拒绝，不静默放大、取模或钳位。
- `direction`：`dependencies` 或 `referenced_by`。范围外包资源可以作为定位及入向引用查询目标；出向依赖未建立完整索引时返回 `resource_not_in_scope`，不能将无记录解释成没有依赖。
- `view_id`：返回值中的不透明小写十六进制标识，64 字符。不自行生成或修改。分页 `offset>0` 必须携带，第一页也可以指定以约束视图。

上述为查询核心限额；完整 HTTP 输入字节、返回字节、全局并发、会话和队列上限由 MCP-04 确定，不能将每页 100 项视为完整的资源控制。

## 响应

网络工具返回采用 snake_case 字段：

| 字段 | 含义 |
| --- | --- |
| `ok`、`error_code` | 业务查询是否成功及稳定错误类别；不返回原始异常消息 |
| `status` | 工程身份、服务实例身份、视图、可查询性及索引状态，随每次结果一起返回 |
| `assets` | 本次资源结果；错误时为空，不能将其单独解释为成功空结果 |
| `total`、`next_offset` | 搜索或关系查询过滤后的已解析结果总数、下一页起点；没有下一页时为 null |
| `unresolved_reference_count` | 与定位目标相关的未解析记录数量，见下文；不混入已解析关系总数 |
| `relation_direction` | 关系查询方向；其他操作为 null |
| `coverage` | 固定为 `indexed_file_direct_relations`，不代表完整 Unity 语义引用或递归闭包 |

`status` 包含 `project_id`、`service_instance_id`、`view_id`、`has_index`、`can_query`、`index_state`、`updating`、`incremental_pending`、`needs_rebuild`、`has_error`、`updated_utc`、`asset_count`、`dependency_count`。身份已由服务生命周期模块提供不含机器路径的不透明值。更新时间是索引成功提交时间，规范化为 UTC，不是请求时间。

`asset_count` 沿用既有摘要，只计 `in_scope=1` 的资源；搜索可以返回包含包目标的全部索引行，因此搜索总数可能大于该值。`dependency_count` 是已解析的文件级直接关系数。

单项资源包含 `guid`、`path`、`name`、`type`、`in_scope`，以及可空的 `direct_dependency_count`、`referenced_by_count`。搜索和精确定位提供计数；关系列表不额外计算每行计数，以 null 表示未计算。范围外资源的出向计数始终为 null，不将未知写成 0。

精确定位及出向关系查询的 `unresolved_reference_count` 统计该源资源的全部未解析目标；入向关系查询统计指向该 GUID 的未解析记录。该数字不随当前文本或类型过滤变化。定位范围外资源时，出向未解析数量未知，返回 null。GUID 没有资源行但存在未解析入向记录时返回 `missing_reference` 及数量，不伪造目标路径或资源行。

网络适配层同时返回可供机器读取的 structured content 和等价的文本 JSON，失败工具调用标记 `isError=true`；未知工具、JSON 参数结构问题返回 JSON-RPC `InvalidParams`，与查询业务失败分别处理。此映射已在 SDK 和隔离 HTTP 中验证，服务入口见[Editor 服务合同](McpService.md)，已进入 preview.11 最小安装包。

## 状态与错误

独立标志保留，不把更新、需重建、历史失败压缩成单个互斥真相。主状态用于摘要：`service_unavailable`、`not_observed`、`index_missing`、`index_incompatible`、`index_unavailable`、`updating`、`update_pending`、`needs_rebuild`、`update_failed`、`ready`。

- `not_observed` 用于参数校验已失败、尚未访问索引的响应，不把未查到状态说成服务离线。
- 更新中/待增量/需重建/失败但旧索引仍兼容时，保留可查询性及全部已捕获标志。摘要优先更新中，其次待增量、需重建、失败、就绪。
- 旧扫描策略索引仍能安全读取时标记需要重建；结构或 scope 不匹配返回 `index_incompatible`，不改写数据库。
- `index_unavailable` 是本次读取失败的状态；业务错误码为 `query_failed`。原始 IO、SQLite 或服务错误消息可能带机器路径，不出现在结果中。

| `error_code` | 触发条件 |
| --- | --- |
| `invalid_arguments` | 参数组合、长度、枚举或数值范围无效；传输层另行处理 JSON 类型/未知字段等 |
| `invalid_guid` / `invalid_path` | 定位标识不合法 |
| `invalid_view` | 后续页没有视图标识，或请求视图与本次捕获的索引不一致 |
| `service_unavailable` | 服务查询上下文尚未配置 |
| `index_missing` | 资源查询尚无已提交索引；状态查询本身仍可成功 |
| `index_incompatible` | 实际索引结构或 scope 不兼容 |
| `resource_not_found` | 索引中未找到资源，且没有证明该 GUID 为缺失目标的记录 |
| `missing_reference` | 无资源行，但存在指向该 GUID 的未解析记录 |
| `resource_not_in_scope` | 请求范围外目标的出向依赖 |
| `cancelled` | 查询边界观察到取消信号 |
| `query_failed` | 无法安全读取/投影结果；不使用成功空结果兜底 |

## 快照、线程与分页

`ResDbService.CaptureReadOnlyQueryState()` 已由生产服务的有界主线程派发在 Editor 线程上为每个调度到执行的请求调用，复制当前数据库路径、发布修订和状态标志。查询核心不读取 Unity API 或窗口状态。主线程不执行可能耗时的搜索。

每个查询独占一个新建的只读连接，开启 `query_only` 和 deferred read transaction，摘要、过滤计数、资源与关系结果在同一事务内读取，结束即释放。没有索引时不创建数据库或数据目录。不复用 Editor 窗口连接，不修改已有扫描和发布逻辑。

现有发布过程为每次成功索引使用独立数据库文件。已捕获请求可以完成对旧已提交文件的读取；响应状态是捕获时的观察，不表示返回瞬间仍是最新视图。视图标识绑定工程、服务实例、已捕获发布修订、数据库身份及提交信息，不暴露机器路径。后续请求必须重新捕获当前上下文，旧 `view_id` 不能驱使服务重新打开另一数据库。

分页采用“视图改变则拒绝”，不保留每会话长期 SQLite 快照。服务重启、发布或重新配置后，客户端收到 `invalid_view` 应从第一页重新查询。查询参数不保存在全局“当前查询”中；客户端在每页重复传入相同过滤和排序，若自行改变参数则视为另一查询，不保证与前一页拼接。

查询专用原生连接安装 SQLite progress callback，在执行中观察取消；参数、事务边界也检查 token。调度核心支持入队起算的截止时间、轮转、超时与会话回收，见[调度合同](McpScheduling.md)。这不保证中断 OS I/O 或任意不合作任务。生产 HTTP 与 Editor 生命周期已完成隔离验证；真实 Codex 的查询/恢复已取得限定证据，真实客户端取消、过载及长期回收另行验证。

## 验证入口与当前边界

开发验证入口：`pwsh -NoProfile -File ./Build~/TestReadOnlyQueries.ps1`。使用固定构建 SDK 和固定 Windows x64 SQLite；输出、构建缓存和合成数据库均在 `Temp~/`。安装用户无需使用这个入口或安装 SDK。

覆盖与既有 Store 的排序/查询比对、包目标、非法输入、错误与空结果区分、分页视图变化、并发独立连接、原始错误隔离、旧策略和不兼容结构，以及 WAL 写入在请求中途提交时的单事务一致性。检查稳定查询前后数据库字节不变。

此入口属于合成数据上的离线原生查询验证，不证明 HTTP/MCP 注册、实际 AI 客户端、真实 Unity 资产回调或完整安装包验收。Unity 编译、元数据及限定查询验证另行记录，不扩大为完整 A01–A12 验收。

SDK 适配回归入口：`pwsh -NoProfile -File ./Build~/TestMcpTools.ps1`；追加 `-Http` 会启动一次仅监听 `127.0.0.1` 的合成 Streamable HTTP 端点，开发环境需 Python 3.13。两项入口均将构建、数据库、包缓存、原始响应和日志写入 `Temp~/`，并在结束时回收自有进程。SDK 测试锁文件仅固定 net10.0 测试依赖，不作为 Unity netstandard2.0 正式分发锁文件。当前使用 `ModelContextProtocol.Core` 2.4.0 和 2025-11-25 协议夹具，73 项适配检查及 29 个 HTTP 信封通过，服务退出码 0、无强制终止、端口已关闭；其中包括 SDK 空闲会话回收及重新初始化。

Unity 2022.3.62f3 x64 隔离工程显式启用 `RESDB_MCP_SDK` 并引用此前验证的 .NET Standard 2.0 SDK 依赖，完整 Editor 源码编译、工作线程调用适配层、原生 SQLite 查询、structured/text 等价及重复键拒绝通过；这不是仅验证条件编译关闭。早期夹具的临时编译选项不回写源码；preview.11 随后已将固定 SDK DLL 和服务纳入包，并在隔离工程中验证完整 UPM 安装及首次建库，实际 AI 客户端仍未验收。
