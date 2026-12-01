# MCP v1 传输选型与有界验证

状态：2026-12-01 收口。本记录保留 2026-11-30 的初期选型和夹具证据；Editor 内共享 HTTP 方案已采用。preview.11 完成固定依赖和生产接入，preview.12 完整包的隔离安装/首次建库、真实 Codex 基本查询/双聊天及启停/重开恢复已验证。下文初期夹具不等于后续产品验证，当前任务及验收状态以 [MCP v1 合同](McpV1.md) 为准。本文只随源码分发。

## 问题与基线

现有 Editor 窗口是资源查询的正确性基线，但没有 MCP 接入。目标是多个 AI 会话共享当前工程的查询服务，服务进程数不随会话增长；Unity 关闭后不承担服务责任。

查阅了官方 C# SDK 的目标框架、公开传输 API、发布包依赖元数据、Unity 2022.3 的 .NET 兼容说明及 Codex MCP 接入文档。公开源码分支与发布包分别固定身份，不把分支快照视为已发布包。

## 候选比较与决定

| 候选 | 环境与分发 | 成本、边界及结论 |
| --- | --- | --- |
| 仅保留 Editor 窗口 | 已有实现，无新依赖 | 保留为基线，但不能满足 AI 接入 |
| 每会话 stdio 或转发器 | 通常由客户端启动进程 | 进程数随会话增长，不采用 |
| 官方 ASP.NET Core HTTP 层直接装入 Editor | 所查 2.4.0 包要求 .NET 8/9/10 和 `Microsoft.AspNetCore.App`；不是 Unity 的 .NET Standard/Framework 环境 | 目标环境不符，不采用这种直接安装方式 |
| 官方 Core SDK + Editor 内 HTTP 适配 | 2.4.0 提供 .NET Standard 2.0；协议处理交给 SDK，HTTP 路由、访问控制、生命周期与资源限制由 ResDB 负责 | 隔离 Unity 验证通过，选为集成规划方向；新增依赖和维护成本须保留评估 |
| Unity 管理一个自包含桥接进程 | 可以隔离现代 .NET 服务，但增加构建、进程回收、IPC 与分发责任 | 保留备选，本轮未实现或验证 |
| 完全自研 MCP 协议层 | 可以减少外部依赖，但需自行维护协商、消息、取消与协议兼容 | 暂不选择，不能只凭 DLL 数量少认定成本更低 |

决定：优先沿用 **Core SDK + Editor 内共享 HTTP 适配层**，不引入桥接进程，也不照搬 unity-mcp 的 Python/WebSocket 拓扑。`HttpListener` 是本轮成功验证的适配候选，夹具不能直接作为生产服务使用。

## 固定的验证身份

- Editor：Windows x64 / Unity 2022.3.62f3，实际 Editor 进程报告指针大小为 8 字节。验证工程使用默认 .NET Standard API 配置。
- SDK：官方 NuGet `ModelContextProtocol.Core` **2.4.0**，选择 .NET Standard 2.0 运行资产。19 个 DLL 现已纳入源码白名单和候选包验证，逐文件身份见 `Build~/McpDependencies.json`；正式候选仍需完成包导入验收。
- 发布包声明的源码提交：`4cbf42ef107763f0bc75c358af8cb2dfe47a769a`；另查阅的 main 分支快照为 `90476daf1dea358e5d689293afafdbf94d306ed7`。
- 协议：本轮显式使用 **2025-11-25** 的初始化与会话路径。所查 SDK 还包含更新的无初始化握手路径，不能据此声称本夹具支持新协议或所有客户端默认行为；最终兼容范围须由实际客户端验证。
- 源码构建工具：SDK 10.0.300。独立命令行 Mono 来自同一 Editor 分发，但为 x86；其加载与网络结果单独记录，不作为 Editor x64 证据。

## 依赖与兼容性发现

依赖解析得到 21 个 NuGet 包，其中 19 个运行 DLL，总计 4,210,264 字节（约 4.0 MiB），包含 Core SDK、JSON、异步接口、Channels、Pipelines、日志抽象等。传递依赖已写入本地锁文件，并保存运行文件的逐文件哈希；`Build~/McpDependencies.json` 是源码分发中的固定身份清单。Unity 包候选将携带这些 DLL 的 Editor-only 导入副本，仍需检查与实际工程程序集的冲突。

运行 DLL 对应的包元数据声明 MIT 或 Apache-2.0 许可，未发现缺失许可声明；这不替代正式分发前的许可正文、NOTICE、文件身份、依赖冲突与脱敏检查。项目自身仍为 UNLICENSED，不因引用 SDK 改变源码许可。

编译验证发现两点需要在实现中处理：

1. SDK 部分模型使用 C# 11 `required` 成员构造约束，而本轮夹具按 C# 9 编译。夹具通过 JSON 反序列化构造协议模型，避免直接调用受约束构造器；后续适配层不能照抄要求较新 C# 版本的示例。
2. 独立 Mono 编译器的默认运行库引用产生 `ValueTask` 重复定义；显式使用随 Editor 提供的 Framework 4.8 编译参考集后通过。实际 Unity 默认配置下的源码与 DLL 导入、编译也通过，但这不证明在含有其他版本同名依赖的工程中没有冲突。

## 初期有界验证（历史快照）

所有夹具、下载、缓存、临时工程、日志和报告均位于仓库 `Temp~/McpFeasibility/`，由当次目录区分。不安装真实 ResDB 包、不接入真实索引、不注册 AI 客户端。Unity 使用隔离工程以 `-batchmode -nographics` 运行，不占用共享桌面输入或切换前台。

| 层级 | 已观察结果 | 边界 |
| --- | --- | --- |
| 元数据与源码检查 | Core 提供兼容目标，ASP.NET Core 层不适合直接装入 Editor；Codex 官方文档支持直接 Streamable HTTP、Bearer token 和自定义请求头 | 文档能力不等于当前安装客户端实测 |
| 独立 Mono 加载 | SDK 公开类型加载、HTTP 传输对象创建与释放通过 | x86 命令行运行时，不能替代 Editor |
| 独立 Mono 协议夹具 | 同一端点两个独立协议会话完成初始化、工具发现和并发 echo；同号请求结果正确；缺凭据 401、不允许的 Origin 403、GET 405、未知会话 404；正常停止并释放端口 | 合成协议客户端，无真实资产或查询 |
| Unity x64 批处理夹具 | 导入 SDK 和依赖、编译 C# 适配代码，两个独立协议会话共享同一 Editor 内端点，初始化、工具发现及同号并发 echo 通过 | 两个测试协议会话，不是两个实际 AI 聊天 |
| Unity 程序集重载 | 一次脚本变更触发重载，旧服务正常结束，新服务在原端口启动；重载后再次完成两会话查询，生成的新会话 ID 与原会话不重合 | 未覆盖所有重载原因、频繁重载或无域重载配置；未测试旧会话请求重放 |
| Unity 正常退出 | 服务正常停止，Editor 退出码 0，无强制终止，端口关闭；按夹具路径复核无残留进程 | 不证明线程/句柄长期稳定或异常终止后的全部行为 |

Editor 启动日志存在 Unity 许可握手及更新诊断，随后完成启动和上述测试。未修改许可设置，不将夹具结果表述为 Editor 日志完全无错误。

## 初期开发前检查结果（历史快照）

| 检查项 | 结果 | 依据或剩余事项 |
| --- | --- | --- |
| 目标环境 | pass（限定夹具） | Unity 2022.3.62f3 x64 实际导入、编译、协议查询、重载和退出通过 |
| 官方构建与分发路径 | pass（候选） | 官方 NuGet、明确版本与目标框架、已解析的完整依赖；正式包仍需固定依赖、许可正文和白名单 |
| 生成数据边界 | pass（夹具） | 全部研发输出位于 Temp~；产品数据继续按合同写入所属工程 Library |
| 忽略与隔离 | pass（夹具） | Temp~ 已忽略；未修改现有测试工程或客户端配置 |
| 网络与凭据 | pass（夹具）/ unknown（产品） | 单回环监听、内存临时 Bearer token、拒绝所有带 Origin 请求；产品凭据保存、轮换及允许 Origin 规则待实现 |
| 可重复设置、验证与移除 | pass（夹具） | 已保存依赖锁文件、源码、运行脚本、原始消息和报告；脚本仅清理其创建的进程及监听器；产品启停和卸载尚未验证 |
| 集成边界 | pass（设计与夹具） | Editor 内协议和 HTTP，不需要桥接进程；生产只读查询适配尚未实现 |
| 相对基线的价值 | pass（可行性） | 多客户端共享一个 Editor 内端点成立；查询收益和系统资源成本未作性能结论 |
| 实际 AI 客户端 | unknown | 当前以 Codex 文档为候选支持依据，未配置或启动实际 AI 客户端验证 |

## 初期后续项与当前落点

初期列出的生产前置事项已分别落实，不能继续用历史表中的 unknown 描述当前实现；也不能将前置项落实等同 A01–A12 全部通过。

| 初期后续项 | 截至 preview.12 的落点 | 剩余验证 |
| --- | --- | --- |
| 工程/实例身份、端口和凭据 | 稳定工程身份、每次启动实例、固定回环端口、DPAPI 持久凭据、显式启停/重置，已入包 | 真实客户端编译重载与其他异常组合 |
| 依赖集成和分发 | 19 个固定 netstandard2.0 DLL、Editor 显式引用、许可/声明/锁文件/白名单和脱敏检查通过 | 其他包同名依赖冲突及 MCP 版卸载路径 |
| 客户端原生 HTTP | Codex 项目一次初始化及真实双聊天共享、启停和重开恢复已验证，未增加每会话转发进程 | 协议会话不等于聊天，未在真实客户端中观察同号请求/独立协议会话或同时在途 |
| 生产查询和资源限额 | 四工具、独立只读事务、视图拒绝、取消/期限、轮转/过载/回收实现及离线/隔离 Unity 验证完成 | 真实增量分页、资源趋势、实际客户端压力/取消 |
| 使用价值 | 小型索引正确性及基本恢复成立 | 代表性规模、端到端耗时/调用数/返回量比较，未承诺加速比例 |

后续专项任务见[路线图](../ROADMAP.md)；不恢复被放弃的每会话 stdio 或桥接进程路线，不扩大到全局注册和关闭 Unity 后服务。

## 公开依据

- [Unity 2022.3 .NET profile support](https://docs.unity3d.com/2022.3/Documentation/Manual/dotnetProfileSupport.html)
- [官方 Core SDK 2.4.0 包元数据](https://api.nuget.org/v3-flatcontainer/modelcontextprotocol.core/2.4.0/modelcontextprotocol.core.nuspec)
- [官方 ASP.NET Core SDK 2.4.0 包元数据](https://api.nuget.org/v3-flatcontainer/modelcontextprotocol.aspnetcore/2.4.0/modelcontextprotocol.aspnetcore.nuspec)
- [发布版 Core HTTP 传输实现](https://github.com/modelcontextprotocol/csharp-sdk/blob/4cbf42ef107763f0bc75c358af8cb2dfe47a769a/src/ModelContextProtocol.Core/Server/StreamableHttpServerTransport.cs)
- [发布版协议版本实现](https://github.com/modelcontextprotocol/csharp-sdk/blob/4cbf42ef107763f0bc75c358af8cb2dfe47a769a/src/Common/McpProtocolVersions.cs)
- [Codex MCP 接入文档](https://developers.openai.com/codex/mcp)
