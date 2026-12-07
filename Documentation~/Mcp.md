# ResDB MCP 本机接入

支持 Windows x64、Unity Editor 2022.3。服务仅在目标工程的 Unity 开启时工作，多个 AI 客户端共享同一个工程端点，不需要为每个会话启动 MCP 服务或转发程序。安装用户无需预装 .NET、Python、SQLite 或 Git。

## 初始化与启动

1. 从发布页下载完整 `.tgz`，通过 Unity Package Manager 的 **Add package from tarball** 安装并等待编译完成。[GitHub Release](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.0)
2. 从 `Tools > Rice > ResDB` 打开窗口，默认进入 MCP。在 Codex 区点击 **Configure Codex**，为当前工程配置本地连接并自动选择端口。
3. 点击 **Start service**。ResDB 仅监听 `127.0.0.1`，首次启动时会自动避让被占用的候选端口。后续遇到固定端口冲突，可点击 **Change port and start**。成功后在已打开的 Codex 会话中重新加载该工程的 MCP 连接。
4. 若索引区提示处理索引，点击 **Open Resources**，在 Resources 中建库、重建或查看诊断。索引就绪时，在 Codex 区点击 **Copy test prompt**。
5. 在以该 Unity 工程为根目录的本机 Codex 项目中打开会话，信任项目配置并粘贴试用提示。客户端需要支持项目 `.codex/config.toml` 和 `http_headers_helper`。调用 `resdb_status` 可以核对工程、服务实例及索引状态。

使用 v0.1.0 安装包时，从 `Tools > ResDB` 打开窗口，配置和启动入口分别显示为 **Initialize Codex for this project** 和 **Start**。旧版本默认端口为 18766，换端口需重置连接并重新配置。

**一次初始化与启动服务分别操作。** 首次配置后服务保持 Stopped。第一次手动 Start 成功后，该工程启用 **Start with Unity**。后续打开交互式 Unity Editor 会自动启动服务，无需打开 ResDB 窗口。当前 Editor 内点击 Stop 后，程序集重载期间保持停止。关闭 **Start with Unity** 从下次打开工程时生效。

扫描器运行文件缺失不影响已有兼容索引的查询，但索引无法继续更新；点击 Build/Rebuild 时会明确提示需要恢复匹配运行文件，保留最近成功索引。已创建会话的启动异常记录在 `editor-result.json`，早期 stderr 保存在对应 `BuildSessions/<session>/scanner-stderr.log`（最多 32 KiB 原始输出，超出后附截断标记并继续消费管道）；窗口诊断入口可定位该 stderr 文件。扫描器正常写出的 `diagnostics.log` 仍用于资源诊断。

当前提供 Codex 的项目级配置入口。其他支持项目级 Streamable HTTP 的客户端可在 **Connection settings** 使用 **Start service without Codex setup** 启动服务，再查看 Endpoint 和 Show access token，手工配置 `Authorization: Bearer <token>`。请避免将令牌写入 URL、日志或版本库。

0.1.0 使用 2025-11-25 初始化/会话协议与本机 `/mcp` 端点。较新无握手协议、远程机器、浏览器 Origin 访问和旧 `/sse` 接口超出支持范围。实际 Codex 的基本接入与恢复流程见下述限定实测，其他客户端兼容性仍需单独验收。

## 项目配置与凭据

初始化只增加当前工程 `.codex/config.toml` 的 ResDB 管理段，保留其他内容；原配置备份保存在工程 `Library/ricewithoutice/ResDB/Mcp/` 内。遇到已有 ResDB 条目、被修改的管理段或不能安全追加的复杂 TOML 时，明确拒绝并要求先检查原配置，不覆盖已有条目。

访问凭据以 Windows DPAPI 当前用户加密形式保存为 `Library/ricewithoutice/ResDB/Mcp/credential.bin`，选定端口保存在同目录 `port.txt`。Codex 配置只包含本机端点及 `http_headers_helper` 命令，不含明文令牌。该命令使用 Windows 自带的 PowerShell 读取当前工程凭据，通过客户端私有标准输出返回认证头，执行完立即退出；它不监听端口、不转发 MCP、不常驻。`EncodedCommand` 编码的只是本地脚本路径，不是令牌或额外加密方式。

初始化在 `.codex/.gitignore` 中加入 `/config.toml`，并在 MCP 数据目录写入忽略规则；安装、初始化和使用不要求 Git。忽略规则不能取消已有文件的 Git 跟踪，若项目之前已跟踪本地 Codex 配置，需要由项目维护者自行处理，ResDB 不自动执行 Git 操作。

正常停止、程序集重载和退出只删除 `endpoint.json` 发现文件，保留凭据、端口、工程身份与索引。端点文件存在不等于服务在线。正常生命周期不轮换访问凭据；服务实例身份仍随每次启动更新。

停止服务后，可点击 **Reset connection...** 明确撤销旧凭据，删除本产品的项目配置管理段和凭据读取脚本；索引、工程身份及所选端口保留。再次使用 Codex 前重新初始化；重置不自动启动服务。清除 Library、移动工程目录或更换 Windows 用户不属于正常启停，需要检查项目配置并重新初始化；配置发生冲突时先按提示处理，不静默恢复或读取其他工程凭据。

同一 Windows 用户仍可访问自己的凭据；本机认证不隔离同用户恶意程序。

## 查询能力

| 工具 | 用途 |
| --- | --- |
| `resdb_status` | 当前工程、服务实例和已提交索引状态；无索引时明确显示不可查询 |
| `resdb_search` | 名称/路径、精确扩展名过滤及排序，分页大小最多 100；`%`、`_` 沿用 SQLite LIKE 通配语义 |
| `resdb_get_asset` | 通过 GUID 或精确工程相对路径定位资源，查看已解析关系计数及未解析引用数量 |
| `resdb_get_relations` | 文件级直接依赖或直接引用者，区分包目标、范围外查询及未解析引用 |

全部工具只读，不提供任意 SQL、文件读写或 Unity 远程执行。结果反映已提交索引与 Editor 已知状态，不承诺完整 Unity 语义引用或全文件系统实时一致。更新期间可以查询最近成功索引，结果会标记更新、失败或重建要求。分页继续携带返回的 `view_id`；视图变化收到 `invalid_view` 后从第一页重新查询。

当前目录删除、移动保留重建边界。若状态报告 `needs_rebuild` 或 `has_error`，即使 `can_query=true`，结果也可能来自变化前的索引；请检查 ResDB Window 的状态和诊断，在 `Resources` Tab 显式执行 **Rebuild Index**，完成后再次查询状态。重建索引不要求重新初始化 MCP 连接；不要通过反复查询或 Reset connection 代替索引恢复。

## 多会话与停止

每工程一个查询 worker，协议会话上限 16，全局等待队列 32、每会话 4。请求自入队起 10 秒期限；空闲会话 5 分钟后回收。超载、超时和取消明确返回，客户端应避免紧密自动重试。协议会话不一定等于 AI 聊天，复用同一协议会话的客户端共享该会话配额。

服务只在目标 Unity 工程开启时可查询。**Reset connection** 会清除自动启动选择，重新配置并手动 Start 成功后再次启用。

## 验收边界

0.1.0 已作为首个正常发行版本通过 [GitHub Release](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.0) 发布，访问权限沿用仓库设置。运行实现和固定依赖沿用 preview.13，本轮调整发布版本、MIT 许可和使用文档；下述运行证据仍绑定原预览版本，不写成 0.1.0 已重跑 Unity。

preview.13 候选包含扫描器缺失时保留兼容索引读取、启动分阶段错误说明及早期 stderr 诊断。完整 tarball 已在全新 Unity 2022.3.62f3 x64 工程完成一次限定后台冒烟：首次建库、资源和直接关系、一个合成协议会话的 status/search，以及上述失败反馈入口检查。索引及连接数据保留，Editor 退出码 0、端口关闭。启动许可和退出原生诊断另行保留，监控未在首次原生错误时停止属于执行偏差，不声称整份日志无错误；真实 AI 和历史矩阵未重跑。以下 preview.12 结果仍只代表原版本范围。

后补人工检查已通过版本/Resources 搜索、详情及关系导航、Ping、MCP 启停状态显示和诊断日志定位。连接页面显示未初始化符合本轮未执行 Codex 配置初始化的范围；人工 Start 不要求先初始化该客户端配置。上述结论来自用户截图和明确反馈，不扩展为复制路径、故障 HelpBox 实际显示或客户端连接验收。

此前已交付的 preview.12 不是正式发行。其完整 tarball 在 Windows x64 / Unity Editor 2022.3.62f3 全新隔离工程通过安装、编译、首次建库及 19 类检查、34 个 HTTP 信封；29 项脱敏合成回归通过。preview.11 的独立窗口和启动时凭据轮换仅为历史行为，不作为 preview.12 的目标或验收依据。

交付后的真实 Codex 验证覆盖项目初始化、搜索和正反向直接关系、两个独立 AI 聊天共享服务、Stop/Start 后两个原会话恢复，以及重开 Unity 后默认停止、手动 Start 后两个原会话恢复。配置与加密凭据等持久连接文件哈希不变，未要求重新初始化或手动重连。窗口中的版本、MCP Tab、初始化和启停状态有用户截图及无报错反馈支持；完整界面交互不因此一并通过。

上述基本客户端结果来自 3 个资源、2 条依赖的小索引。交付后另补充了一次真实编译重载后原会话恢复、合成资源新增/修改/移动/删除及分页视图变化；有界合成协议验证覆盖 24 次显式关闭和 6 个生产租期自然过期，不推断真实 AI 客户端的协议会话生命周期或长期资源趋势。

受控使用测量另生成 500 个临时资源，两个 Codex 聊天共完成六条正确的两调用任务，另保留一次错误查询条件导致的空结果，共记录 13 次原生调用及客户端调用/整轮耗时和结果字节数。临时目录删除触发既有重建边界，经用户授权一次显式全量重建及原生状态调用后恢复 ready 的 3/2 索引，原有资源与持久配置校验值不变。耗时仅作观测，没有时长门槛，也没有与既有工作流比较或证明加速。

上述小型基线不代表实际客户端同时在途、长期使用、压力或任意工程的同名依赖组合均已验收。后续受控依赖组合和代表性工程的限定记录另见源码 ROADMAP；它们也不构成任意组合的兼容承诺。遇到同名托管程序集冲突时停止使用 MCP 并报告，不改写其他包或第三方 DLL 来强行兼容。

本源码文档已补充后续验收记录，原始记录只保存在仓库被忽略的 `Temp~/`。preview.12 及本次验证的 preview.13 tarball 均保持原样；包内文档为各自构建时快照，不用源码后补记录改写候选哈希。

已有窗口、扫描器和工程数据约定见[使用说明](../README.md)与[构建说明](Building.md)。
