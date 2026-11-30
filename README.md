# ResDB

Unity Editor 资源索引与直接依赖查询工具。独立文件扫描器读取资源与 `.meta` 文件，查询使用工程本地 SQLite 索引。

## 当前候选范围

- Windows x64 Editor，Unity 2022.3；其他系统、架构和 Unity 版本尚未验收。
- Editor 工具，不向游戏 Player 提供运行时功能。
- 固定 SQLite 3.54.1；扫描器随包携带 .NET 10 运行时，用户无需安装 .NET、SQLite 插件或版本管理工具。
- 本地预览候选。独立构建与限定离线验证已通过；`0.1.0-preview.10` 在 Windows x64 / Unity Editor 2022.3 测试工程完成人工安装、首次建库、查询、引用关系和增量更新验收。迁移前的重新安装恢复等结果单独保留，不代表正式发行、其他平台或任意工程均已通过。

## 安装与使用

通过 Unity Package Manager 的 **Add package from tarball** 选择本地候选 `.tgz`。安装后从 `Tools > ResDB` 打开窗口。首次索引由用户点击 Build Index，已有索引时使用 Rebuild Index 显式重建；扫描期间可以继续查询最近成功提交的索引。

当前包身份为 `com.ricewithoutice.resdb`，作者为 `ricewithoutice`，当前候选版本为 `0.1.0-preview.10`。从旧身份测试包切换时，先在 Package Manager 卸载旧包，再安装新候选，避免两套代码和相同 GUID 同时导入。旧数据目录保留，新身份不自动迁移或复用旧索引；安装后显式首次建库。SQLite 仅改专属文件名，原始依赖内容保持不变。

窗口顶部默认只显示 `ResDB · <version>`；点击标题可查看 Version、Author、Package，点击外部关闭。包信息来自当前安装根的 `package.json`，缺失时只降级显示，不阻断查询和建库。

索引范围为当前工程的 `Assets/`，包资源可以作为只读跨目录依赖目标。工程本地索引、缓存、会话和窗口状态写入 `Library/ricewithoutice/ResDB/`，安装目录不写入生成数据。自动增量使用 Unity 资源回调，不能完整处理的变化会要求重建。

搜索支持名称、路径、资源类别、依赖/引用数量及排序；资源详情展示直接依赖、直接引用者和 Ping。引用计数是文件级资源关系数，存在未解析或不支持解析的内容时不能当作完整语义引用结论。

使用细节见 [Editor Window](Documentation~/EditorWindow.md)、[初始化](Documentation~/Initialization.md) 和 [SQLite](Documentation~/SQLite.md)。源码构建入口见 [构建说明](Documentation~/Building.md)。版本显示及管理约定见 [版本号管理合同](Documentation~/Versioning.md)。本候选的项目源码许可尚未确定，见 [许可状态](LICENSE.md)；随包第三方许可单独保留。

Unity 内置引用的 Editor 核实、标记及样例统计范围见 [内置引用合同](Documentation~/BuiltinReferences.md)。
