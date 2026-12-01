# ResDB

Unity Editor 资源索引与直接依赖查询工具。独立文件扫描器读取资源与 `.meta` 文件，查询使用工程本地 SQLite 索引。

## 当前候选范围

- Windows x64 Editor，Unity 2022.3；其他系统、架构和 Unity 版本尚未验收。
- Editor 工具，不向游戏 Player 提供运行时功能。
- 固定 SQLite 3.54.1；扫描器随包携带 .NET 10 运行时，用户无需安装 .NET、SQLite 插件或版本管理工具。
- 当前已交付本地预览候选为 `0.1.0-preview.12`，不是正式发行。完整包在 Windows x64 / Unity Editor 2022.3.62f3 隔离工程通过安装、编译、首次建库和生命周期验证；实际 Codex 的项目初始化、双会话共享查询及启停/重开 Unity 后恢复已有小样本实测。`0.1.0-preview.10` 的人工建库、引用和增量结果单独保留，不代表任意工程均已通过。

## 安装与使用

通过 Unity Package Manager 的 **Add package from tarball** 选择本地候选 `.tgz`。安装后从 `Tools > ResDB` 打开窗口。首次索引由用户点击 Build Index，已有索引时使用 Rebuild Index 显式重建；扫描期间可以继续查询最近成功提交的索引。

当前包身份为 `com.ricewithoutice.resdb`，作者为 `ricewithoutice`，当前已交付预览候选为 `0.1.0-preview.12`。从旧身份测试包切换时，先在 Package Manager 卸载旧包，再安装新候选，避免两套代码和相同 GUID 同时导入。旧数据目录保留，新身份不自动迁移或复用旧索引；安装后显式首次建库。SQLite 仅改专属文件名，原始依赖内容保持不变。

窗口顶部默认只显示 `ResDB · <version>`；点击标题可查看 Version、Author、Package，点击外部关闭。包信息来自当前安装根的 `package.json`，缺失时只降级显示，不阻断查询和建库。

索引范围为当前工程的 `Assets/`，包资源可以作为只读跨目录依赖目标。工程本地索引、缓存、会话和窗口状态写入 `Library/ricewithoutice/ResDB/`，安装目录不写入生成数据。自动增量使用 Unity 资源回调，不能完整处理的变化会要求重建。当前目录删除、移动保留重建边界；出现 Rebuild needed 时，最近成功索引仍可查，但不能当作更新完成，请在 Resources 中显式 Rebuild Index。

搜索支持名称、路径、资源类别、依赖/引用数量及排序；资源详情展示直接依赖、直接引用者和 Ping。引用计数是文件级资源关系数，存在未解析或不支持解析的内容时不能当作完整语义引用结论。

使用细节见 [Editor Window](Documentation~/EditorWindow.md)、[初始化](Documentation~/Initialization.md) 和 [SQLite](Documentation~/SQLite.md)。源码构建入口见 [构建说明](Documentation~/Building.md)。版本显示及管理约定见 [版本号管理合同](Documentation~/Versioning.md)。本候选的项目源码许可尚未确定，见 [许可状态](LICENSE.md)；随包第三方许可单独保留。

Unity 内置引用的 Editor 核实、标记及样例统计范围见 [内置引用合同](Documentation~/BuiltinReferences.md)。

## MCP 预览接入

`0.1.0-preview.12` 将 MCP 管理整合进 ResDB Window 的 `MCP` Tab，`Resources` Tab 保留现有资源查询。用户显式执行一次 Codex 项目初始化后，连接只注册在对应 Unity 工程 `.codex/config.toml`，不写全局配置；访问凭据以 DPAPI 当前用户加密保存在工程 Library，正常启停和重载不轮换，配置不含明文令牌。客户端需要支持项目配置及 `http_headers_helper`，并在该工程的 Codex 项目内信任配置。

服务仍需显式 Start，重新打开 Unity 默认关闭；初始化不等于自动启动。多个 AI 会话直接共享同一 Streamable HTTP URL，不启动每会话后端或转发进程；认证头读取命令执行完立即退出。服务实例仍随启动更新，客户端重连即可，不重复配置。详见 [MCP 接入说明](Documentation~/Mcp.md)。preview.12 的实际包隔离验证与真实 Codex 基本流程已通过；交付后补充了一次真实编译重载恢复、合成资源增量和分页视图变化，以及有界合成协议会话回收。另在 500 个临时资源上记录了六条正确的两调用 AI 任务、一次查询构造失败及耗时/返回量；目录清理触发既有重建边界后，经授权显式重建恢复。真实代表性工作流比较、长期资源趋势及实际客户端并发压力仍待验证；不据聊天数推断协议会话数，不宣称性能加速。

本源码文档已补充候选交付后的验收记录；已交付 preview.12 tarball 保持冻结，本轮文档收口不重打包或改写旧候选。
