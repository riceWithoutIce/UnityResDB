# ResDB

**[English](README.md) | 简体中文**

ResDB 为 Unity 工程资源建立索引，并通过工程本地 SQLite 数据库提供直接依赖和直接引用查询。它包含独立文件扫描器，也可以在目标 Unity Editor 工程内提供可选的项目级 MCP 服务，供 AI 工具接入。

## ResDB 提供什么

- 按资源名称、工程相对路径、类型、依赖数和引用数搜索资源。
- 查看资源的直接依赖和直接引用者。
- 从查询结果在 Unity Project 窗口中 Ping 和定位资源。
- 通过 Unity 资源回调执行增量更新。无法安全增量处理的变化会转为显式重建。
- 可选的 MCP 端点，服务运行在目标 Unity Editor 工程内。

## 支持范围与版本

- 支持环境：Windows x64 和 Unity Editor 2022.3。
- 包类型：Unity Editor 工具，不提供 Player 运行时功能。
- 正式版本：[`0.1.0`](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.0)。
- 当前开发预览：`0.1.1-preview.11`，见 [`v0.1.1-preview.11` Release](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.1-preview.11)。
- 包身份：`com.ricewithoutice.resdb`。
- 许可：[MIT](LICENSE.md)。第三方组件继续遵循各自许可，见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

已发布的安装包包含 Windows x64 扫描器运行时、固定 SQLite 依赖以及 Unity 包所需文件。运行时无需另行安装 .NET、SQLite 或 Python。其他操作系统、架构、Unity 版本和任意依赖组合不属于当前支持合同。

## 安装与使用

在 Unity Package Manager 中选择 **Add package from git URL**，粘贴对应版本的 URL，点击 **Add**。请先安装 Git，并确保 Unity 能找到 Git。

**推荐安装 · `0.1.1-preview.11`（预览版）** 增加了 Project 窗口引用计数、MCP 随 Unity 启动和端口冲突恢复。

```text
https://github.com/riceWithoutIce/UnityResDB.git#upm-v0.1.1-preview.11
```

**稳定版 · `0.1.0`**

```text
https://github.com/riceWithoutIce/UnityResDB.git#upm-v0.1.0
```

也可以下载完整安装包，在 Unity 中选择 **Add package from tarball** 安装。[预览版 .tgz](https://github.com/riceWithoutIce/UnityResDB/releases/download/v0.1.1-preview.11/com.ricewithoutice.resdb-0.1.1-preview.11.tgz) · [稳定版 .tgz](https://github.com/riceWithoutIce/UnityResDB/releases/download/v0.1.0/com.ricewithoutice.resdb-0.1.0.tgz)

1. 预览版 `0.1.1-preview.11` 从 **Tools > Rice > ResDB** 打开，稳定版 `0.1.0` 从 **Tools > ResDB** 打开。
2. 在 **Resources** 中首次点击 **Build Index** 建立索引。更新包版本时，已有兼容索引可以继续使用，不需要例行重建。
3. 输入资源名称或工程相对路径，点击 **Search**。选择结果查看 **Direct Dependencies** 和 **Referenced By**，再使用 **Ping** 在 Unity Project 窗口中定位资源。[窗口操作说明](Documentation~/EditorWindow.md)

索引范围是工程的 `Assets/` 目录。包资源可以作为只读的跨目录依赖目标出现。索引、缓存、会话和窗口状态写入 `Library/ricewithoutice/ResDB/`，安装包目录不写入生成数据。

窗口显示当前加载包的版本 `ResDB · <version>`。点击标题可以查看版本、作者和包名。包信息缺失时只显示未知版本，不会阻止建库或查询。

## 通过 MCP 接入 AI 工具

MCP 服务是可选功能。不使用 AI 时，可以只使用 Resources 窗口。

下方步骤适用于开发预览版。使用 `0.1.0` 时，从 **Tools > ResDB** 打开窗口，在 **MCP** 中使用 **Initialize Codex for this project** 和 **Start**。该版本重开 Unity 后需要手动启动服务。[正式版 MCP 接入说明](https://github.com/riceWithoutIce/UnityResDB/blob/v0.1.0/Documentation~/Mcp.md)

1. 打开 **Tools > Rice > ResDB**，进入 **MCP**。
2. 对当前 Unity 工程点击一次 **Configure Codex**。
3. 点击 **Start service**。如果窗口提示需要索引，先打开 Resources 建库或重建。
4. 索引就绪后，在 Codex 区点击 **Copy test prompt**。在同一个 Unity 工程中打开 Codex，信任项目配置，再粘贴提示检查连接。
5. 不再需要端点时点击 **Stop service**。

配置只注册到当前工程，不写入用户级全局配置。凭据使用 Windows DPAPI 保护并保存在工程 `Library` 目录下。不要提交凭据、认证头或凭据文件。目标 Unity Editor 运行时，多个 AI 会话可以共享同一端点。

第一次手动启动成功后，后续打开交互式 Unity Editor 时会自动启动服务。**Stop service** 暂停当前会话。关闭 **Start with Unity** 可停用自动启动。端口设置位于 **Connection settings**。[MCP 服务文档](Documentation~/Mcp.md)

## 常见问题

| 现象 | 处理方法 |
| --- | --- |
| 没有索引或没有查询结果 | 显式执行首次建库并等待完成。启动 MCP 不会自动建库。 |
| `Rebuild needed` 或 `needs_rebuild` | 检查变化说明，然后执行 **Rebuild Index**。新状态等待处理时，最近一次成功索引可能仍可查询。 |
| 缺少扫描器运行时 | 恢复与当前 ResDB 版本匹配的完整安装包。已有兼容索引可以继续读取，但没有扫描器就无法更新。 |
| 初始化、SQLite 或数据库错误 | 保留工程数据，检查 Unity Console 和窗口诊断信息，修复包或权限问题后再重试。 |
| 扫描在生成结果前退出 | 使用 **Reveal Diagnostic Log** 或 **Reveal Scanner Stderr**。构建会话位于 `Library/ricewithoutice/ResDB/BuildSessions/`。 |
| MCP 启动失败 | 检查连接设置后重试。固定端口被占用时使用 **Change port and start**。 |
| `invalid_view` | 使用返回的新 view 从第一页重新查询。 |
| `missing_reference` | 检查未解析引用详情。错误结果不能当成空的引用列表。 |

反馈问题时请提供 ResDB 版本、Unity 版本、复现步骤、窗口错误和相关日志片段。必要时脱敏工程路径和 GUID。不要发送访问令牌或完整工程凭据。

## 开发

仓库根目录是 Unity 包源码根目录。默认分支为 [`codex/resdb-development-26-11-27`](https://github.com/riceWithoutIce/UnityResDB/tree/codex/resdb-development-26-11-27)。

- 包和版本元数据：[`package.json`](package.json)
- 构建和包检查：[`Build~/`](Build~/)
- Editor 与扫描器源码：[`Editor/`](Editor/) 和 [`Scanner~/`](Scanner~/)
- 构建说明：[`Documentation~/Building.md`](Documentation~/Building.md)
- 版本合同：[`Documentation~/Versioning.md`](Documentation~/Versioning.md)
- 发布清单：[`Documentation~/ReleaseChecklist.md`](Documentation~/ReleaseChecklist.md)

仓库以 `package.json` 作为唯一包版本来源。本地构建输出、测试日志、缓存和报告放在 `Temp~/`。

## 范围与数据模型

查询描述最近一次成功索引中的文件级直接关系，不代表完整 Unity 语义引用、传递依赖或整个文件系统的实时一致性。目录删除和移动可能要求显式重建。长期压力、大型工程吞吐和性能提升仍不属于当前发布合同。

## 许可证

ResDB 源码和自有包内容采用 [MIT 许可证](LICENSE.md)。再发布时请保留版权和许可证声明。第三方内容遵循 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) 中的说明。
