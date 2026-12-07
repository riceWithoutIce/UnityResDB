# ResDB

Unity Editor 资源索引与直接依赖查询工具。独立文件扫描器读取资源与 `.meta` 文件，查询使用工程本地 SQLite 索引。

## 当前交付范围

- Windows x64 Editor，Unity 2022.3；其他系统、架构和 Unity 版本尚未验收。
- Editor 工具，不向游戏 Player 提供运行时功能。
- 固定 SQLite 3.54.1；扫描器随包携带 .NET 10 运行时，用户无需安装 .NET、SQLite 插件或版本管理工具。
- 当前正常发行版本为 `0.1.0`，许可为 MIT，已通过 [GitHub Release](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.0) 分发完整 `.tgz`，访问权限沿用仓库设置。功能基线为已测 `0.1.0-preview.13`，本次只调整发布版本、许可和文档，运行逻辑与依赖不变。preview.13 的限定 Unity 安装、建库、查询、失败反馈及核心人工检查，以及 preview.12 的真实 Codex 结果，均保留原版本范围；本轮不冒充 0.1.0 已经重新执行 Unity 验收。详细证据与偏差见 [MCP 验收边界](Documentation~/Mcp.md#验收边界)。

支持范围描述已验证的环境，不新增 Unity 发布版本、Git、提交号或工作区状态检测。其他环境没有兼容承诺；当前包只携带 Windows x64 运行文件，实际依赖加载、索引兼容或操作失败仍会明确报错。

## 安装与使用

以下步骤对应当前候选包。使用 0.1.0 正式发行版时，从 `Tools > ResDB` 打开窗口。

1. 在 Unity Package Manager 选择 **Add package from tarball**，打开完整 ResDB `.tgz`，等待编译结束。Git 源码根目录和 GitHub 自动生成的源码 ZIP 不含已构建扫描器，不作为直接安装包。
2. 从 `Tools > Rice > ResDB` 打开窗口，在 `Resources` 中点击 **Build Index** 建立首个索引。已有兼容索引可直接使用；不要因为更新发布版本就例行重建。
3. 等待构建完成，输入资源名称或工程相对路径，点击 **Search**。只打开窗口不会自动提交一次搜索。
4. 选择结果查看 **Direct Dependencies** / **Referenced By**。双击关系记录进入目标详情，点击 **Ping** 在 Unity Project 中定位。

扫描期间可以继续查询最近成功提交的索引。首次建库尚未完成时没有可查询数据。AI 接入另按下文初始化；不需要 AI 的用户可以只使用 Resources。

当前包身份为 `com.ricewithoutice.resdb`，作者为 `ricewithoutice`。从旧身份测试包切换时，先在 Package Manager 卸载旧包，再安装新候选，避免两套代码和相同 GUID 同时导入。旧数据目录保留，新身份不自动迁移或复用旧索引；安装后显式首次建库。相同身份下普通发布版本更新不会自动迁移、删除索引或触发全量重建；实际结构或扫描规则不兼容时按提示处理。

窗口顶部默认只显示 `ResDB · <version>`；点击标题可查看 Version、Author、Package，点击外部关闭。包信息来自当前安装根的 `package.json`，缺失时只降级显示，不阻断查询和建库。

索引范围为当前工程的 `Assets/`，包资源可以作为只读跨目录依赖目标。工程本地索引、缓存、会话和窗口状态写入 `Library/ricewithoutice/ResDB/`，安装目录不写入生成数据。自动增量使用 Unity 资源回调，不能完整处理的变化会要求重建。当前目录删除、移动保留重建边界；出现 Rebuild needed 时，最近成功索引仍可查，但不能当作更新完成，请在 Resources 中显式 Rebuild Index。

搜索支持名称、路径、资源类别、依赖/引用数量及排序；资源详情展示直接依赖、直接引用者和 Ping。引用计数是文件级资源关系数，存在未解析或不支持解析的内容时不能当作完整语义引用结论。

使用细节见 [Editor Window](Documentation~/EditorWindow.md)、[初始化](Documentation~/Initialization.md) 和 [SQLite](Documentation~/SQLite.md)。源码构建入口见 [构建说明](Documentation~/Building.md)。版本显示及管理约定见 [版本号管理合同](Documentation~/Versioning.md)。项目自有源码采用 [MIT 许可](LICENSE.md)，随包第三方许可单独保留。

Unity 内置引用的 Editor 核实、标记及样例统计范围见 [内置引用合同](Documentation~/BuiltinReferences.md)。

## MCP 接入

以下按钮名称对应当前开发源码。0.1.0 安装包的入口见[首发版接入说明](https://github.com/riceWithoutIce/UnityResDB/blob/v0.1.0/Documentation~/Mcp.md)。

1. 从 `Tools > Rice > ResDB` 打开窗口，默认进入 **MCP**。点击 **Configure Codex**，每个工程配置一次。
2. 点击 **Start service**。若页面提示检查索引，点击 **Open Resources**，在 Resources 使用现有建库或重建入口。
3. 索引就绪时在 Codex 区点击 **Copy test prompt**。在当前 Unity 工程的 Codex 会话中信任项目配置，再粘贴提示核对索引状态。
4. 用完后可点击 **Stop service**。端口、连接配置和手动接入入口位于 Codex 区的 **Connection settings**。

连接只注册到当前工程，不写用户全局配置。凭据以 Windows 当前用户 DPAPI 加密保存在工程 Library，配置不含明文令牌；不要将访问令牌、认证头或凭据文件上传到版本库或问题报告。多个 AI 会话共享同一工程端点，服务只在目标 Unity 开启时工作。

首次配置后服务保持停止。第一次手动 Start 成功后，该工程会在后续打开交互式 Unity Editor 时自动启动服务。点击 **Stop service** 暂停本次 Editor 会话，关闭 **Start with Unity** 则从下次打开工程时生效。详见 [MCP 接入说明](Documentation~/Mcp.md)。

## 失败时怎么处理

先查看窗口错误说明和 Unity Console，再按问题类型处理。保留现有工程数据；不要通过删除整个 Library 或重复 Reset 代替诊断。

| 现象 | 处理方法 |
| --- | --- |
| 无索引、无法查询 | 首次显式 Build Index，等待成功；MCP Start 不会建库。 |
| Rebuild needed / needs_rebuild | 旧结果可能仍可查；检查变化及诊断后显式 Rebuild Index，完成后再核对状态。当前目录移动/删除可能触发此边界。 |
| scanner runtime 缺失 | 已有兼容索引仍可读，但无法更新。恢复完整包的匹配运行文件，再尝试 Build/Rebuild。 |
| 初始化、SQLite 或数据库读取失败 | 保留/备份数据，按 Console 和窗口原因修复安装、权限或具体索引问题；修复后重新加载程序集或重开 Editor。不要更换工程侧 SQLite 充当回退。 |
| 扫描失败或在结果生成前退出 | 使用 Reveal Diagnostic Log 或 Reveal Scanner Stderr 查看日志；会话位于 `Library/ricewithoutice/ResDB/BuildSessions/`。失败保留最近成功索引。 |
| MCP Start 失败 | 首次启动会自动避让候选端口冲突。已固定的端口被占用时，使用 **Change port and start**。其他错误按窗口提示检查配置、凭据或权限。 |
| 视图变更 invalid_view | 用返回的新视图从第一页重新查询；不要继续旧分页。 |
| 缺失引用 missing_reference | 检查目标资源和未解析引用说明；不要把失败结果视为成功的空关系。 |
| 同名托管程序集冲突 | 保留 Console 记录并报告冲突文件/版本；不要改写其他包或第三方 DLL 强行兼容。 |

反馈问题时提供 ResDB/Unity 版本、复现操作、窗口错误和相关日志片段。资源路径与 GUID 按需脱敏；不发送访问令牌或整个工程配置。

## 使用与交付边界

查询反映已提交索引的文件级直接关系，不承诺完整 Unity 语义引用、传递依赖或全文件系统实时一致。尚未证明性能加速、大型工程吞吐、长期压力和任意第三方依赖组合；这些不作为额外的用户运行检测。

项目自有源码采用 **MIT**，允许使用、修改和再分发等，需保留版权及许可声明，完整条款见 [MIT 许可](LICENSE.md)。第三方内容适用各自许可，见 [第三方声明](THIRD-PARTY-NOTICES.md)。首个正常发行版本为 `0.1.0`；下载完整安装包与 SHA-256 附件见 [Release 页面](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.0)。

preview.12/preview.13 及已发布的 0.1.0 tarball 均保持冻结，其文档与许可声明为各自构建时快照。0.1.0 在新目录独立构建并携带 MIT 正文；发布后的源码状态补记不改写已发布 tag 或包内构建时文档。
