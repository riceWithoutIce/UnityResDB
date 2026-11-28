# SQLite 支持与隔离

## 当前状态

ResDB 已提供可选的同步适配 `ResDbNativeSqliteConnection`，实现存储层的 `IResDbSqliteConnection`。它只负责参数化执行、标量/DTO 查询和事务，不是通用 ORM，也不自动注册或替换宿主工程的数据库连接。

`ResDbBootstrap` 已提供通用初始化：有显式宿主注册时使用该所有者，无宿主时才通过 `ResDbStandaloneSetup` 选择独立适配。适配本身不注册全局 provider；初始化失败不回退到宿主 SQLite。所有者、预检与回收契约见 [初始化说明](Initialization.md)。

当前独立适配的验证范围为 Windows x64、Unity Editor 2022.3。独立 Setup 预检、已有索引重开、与已有驱动的有限共存回归，以及测试工程 UPM 安装后的建库、查询和增量使用已通过。插件配置为仅 Windows x64 Editor，禁止 Player 平台。迁移后独立构建、干净工程首次安装与建库和其他平台仍需后续验证；这些限定范围的结果不等同于正式发行或任意插件组合均兼容。

## 固定原生构建

| 项目 | 固定值 |
| --- | --- |
| SQLite 核心 | 3.54.1 |
| 原始发行文件 | sqlite-dll-win-x64-3540100.zip |
| 官方来源 | https://www.sqlite.org/2026/sqlite-dll-win-x64-3540100.zip |
| 发行压缩包 SHA3-256 | c2d09c8babb9399277055c057c97a53f1ffd7c5f11d0c1f2118ffdfa39f2daa4 |
| ResDB 专属文件名 | xsg_resdb_sqlite3_3540100.dll |
| DLL SHA-256 | 4B59D3CDED9DC1608544160F3B4B10AC974C6AC0D6FFC23064E5F4C8DBD05AEA |
| SQLite source ID | 2026-10-16 14:45:20 555e07ef33f69a0957d24d8e555b702464a131d6f1607f4c3c1e4551e8e6ca76 |

DLL 内容来自官方二进制，仅以专属名称分发，不自行改写 SQLite 实现。升级必须一起更新受信任构建身份、来源记录与回归证据，不允许悄悄采用宿主已有版本。SQLite 核心属于公共领域，依据 [官方声明](https://www.sqlite.org/copyright.html)可以再分发；此结论不覆盖将来另行引入的托管库或工具。

## 加载与生命周期

- 使用绝对路径、专属文件名和受限的 Windows DLL 搜索范围，不修改 PATH 或全局 DLL 搜索目录。
- 加载前核对文件 SHA-256，加载后核对实际模块路径、版本和 source ID。失败时报错，不回退到系统或宿主 SQLite。
- 所有 sqlite3_* 调用从自己的库句柄取得函数；连接、语句、返回指针和释放操作不跨库混用。
- 每个连接持有自己的模块引用。所有语句在 finally 中结束，Dispose 先关闭数据库再释放模块，提供终结器作为遗忘 Dispose 的后备回收。
- 连接按同步顺序使用，不提供跨线程并发使用同一连接的契约。只读模式不创建或更新数据库；参数个数错误、多语句输入和未支持的参数类型明确报错。
- 启用外键，排序等临时数据使用内存，数据库与回滚日志位于调用者指定的工程内数据目录。

工程可以同时使用其他 SQLite 插件；该设计通过加载隔离实现，不修改对方插件或数据库。不同插件版本的 SQLite 同时存在不意味着任意绑定方式、平台与加载顺序都自动兼容，仍须按实际宿主验证。

## 最小使用方式

由唯一初始化入口向 Store 提供连接工厂，并把同一固定原生 DLL 的明确路径传给扫描器。通用 Setup 默认使用安装根下 `Editor/Plugins/Windows/x64/xsg_resdb_sqlite3_3540100.dll`，正式发行仍需纳入已验收二进制及 Editor-only 导入设置。库文件路径来自包安装位置，数据库路径来自工程数据目录；不可让用户必须安装额外 SDK 才能运行正式工具。当前适配不包含自动升级、外部扩展加载、JSON/FTS 配置、运行时 Player 支持或完整对象映射功能。
