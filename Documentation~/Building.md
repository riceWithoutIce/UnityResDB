# 本地构建与候选包

版本号的唯一来源、候选交付升版时机及兼容检查边界见 [版本号管理合同](Versioning.md)。窗口顶部显示当前安装版本；候选构建不等同于真实 UPM 安装验收。

## 环境

使用 Windows x64、PowerShell 7、.NET SDK 10.0.300 和系统 `tar`。这些工具只用于源码构建，安装包使用者无需安装 SDK 或版本管理系统。普通源码目录或解压目录可以构建，不要求 Git/SVN、提交号、仓库状态或外部 AI 服务。

SDK 版本记录于 `Scanner~/global.json`；运行时版本与 SQLite 身份记录于 `Build~/BuildSettings.json`。构建脚本不安装 SDK、不修改系统 PATH。首次恢复固定运行时可能从官方 NuGet 源下载运行文件，所有包缓存与临时目录都限定在模块 `Temp~/`，再次构建可复用缓存。对应版本的原始许可证和第三方声明保存在 `Build~/ThirdParty/`，构建时直接带入产物，不再单独联网获取文本。

固定依赖来源复核于 2026-11-29 补齐：SQLite 官方原始 ZIP、官方下载页记录及源码/候选 DLL 身份一致，见 [SQLite 来源说明](SQLite.md)。187 个 .NET 第三方运行时二进制与固定 NuGet 归档内容逐字节一致，归档 SHA-512 与本地恢复记录一致，缓存来源记录为官方 NuGet；生成扫描器 EXE 中的构建路径可追溯至固定 apphost 模板。运行时许可与 NuGet 原文仅有 CRLF/LF 换行差异，文本一致，候选与仓库许可文件字节一致。本次属于固定身份和构建信息来源复核，不等于重新在线认证 .NET 包签名或完成供应链安全审计。

## 两个入口

在 ResDB 源码根目录执行：

```powershell
pwsh -NoProfile -File ./Scanner~/PublishScanner.ps1
pwsh -NoProfile -File ./Build~/BuildPackage.ps1
```

第一个入口生成独立扫描器候选，第二个入口构建扫描器并组装 UPM 候选。输出使用 `Temp~/` 内的新目录，不删除或覆盖旧候选、工程索引或当前开发扫描器。脚本输出产物路径和简明报告；构建失败保留本次日志。

打包同时输出 `package/` 安装内容和 `source/` 源码候选；后者不包含已构建的扫描器运行文件，可以在普通目录重新构建。此步骤不会访问或同步任何远端仓库。源码中的 Unity 元数据需要保留；新增 Editor 资产先在开发工程导入一次，由 Unity 生成元数据，不手写或重新生成 GUID。

扫描器按 `win-x64` 自包含目录发布，不依赖机器的 .NET 运行时，不启用单文件解压、裁剪或 Native AOT。自包含运行时增加包体积，升级运行时需要重新构建候选。自有扫描器不分发 PDB，编译路径映射为通用路径。

## 包内容与检查

包来源回归入口为 `python -B Build~/TestPackageRoots.py --scanner <候选 ResDb.Scanner.exe>`，仅用于开发验证。纯文件夹具在模块 `Temp~/` 下生成，验证 tarball 已注册目录、排除规则、来源歧义、已有来源兼容及全量/增量一致性；不要求安装包使用者配置 Python。

`Build~/PackageFiles.json` 分别列出安装包内容和源码专用内容。安装包包含通用 Editor 及 Unity 元数据、独立 SQLite、自包含扫描器、包清单与通用文档；源码仓库另外保留扫描器源码、构建入口和配置。构建配置、内部记录和本地缓存不进入最小安装包。

打包入口按白名单生成新目录，保留已有 Unity 元数据，校验 SQLite、程序集平台和运行时配置，检查输出中的工程标识及本机路径，并记录文件 SHA-256。检查在构建/打包时执行，不成为最终用户的启动或查询步骤。报告只包含通用相对路径和必要版本，不依赖提交号。

安装包根目录中的 `package.json`、README、CHANGELOG、LICENSE 和第三方声明也保留 Unity 元数据；Unity 包安装目录是不可变目录，缺少这些元数据会在导入时产生 “has no meta file” 报错。`build-info.json` 与 `distribution-manifest.json` 只属于包外验证报告，不进入安装包。

项目专属敏感词可以通过 `BuildPackage.ps1 -PrivateIdentifiersFile <本地 JSON 数组文件>` 提供，该文件和词表不进入任一候选；未提供时执行通用白名单、路径及产物完整性检查，并如实报告规则数量。项目验收记录和真实 GUID 默认排除，不能用词表扫描替代内容白名单及必要的内容复核。

敏感词按字面量、不区分大小写匹配，沿用 ASCII 字母、数字及下划线的词边界规则；不会将词表作为正则表达式执行。检查覆盖文件相对路径、文本内容以及 DLL/EXE 的 UTF-8、UTF-16LE 字符串；UTF-16LE 检查两种字节起始偏移，源码候选和安装候选共用规则。二进制同时保留当前源码根路径检查。发现内容命中时只报告问题类别及相对文件路径，不回显词表项或命中片段。固定第三方文件不跳过敏感词匹配，其上游构建路径与本项目敏感信息分开核对，不改写固定二进制来清除上游字符串。该检查不解压二进制内部数据、不覆盖其他编码，也不代替人工内容复核。

可重复脱敏回归入口为 `pwsh -NoProfile -File ./Build~/TestPackageSanitization.ps1 -PackageDirectory <已有完整候选的 package 目录>`。入口在本仓库 `Temp~/Validation/PackageSanitization/` 创建隔离安装副本、当前源码候选及合成词表，验证文本、DLL/EXE、两种 UTF-16LE 偏移、字面量与大小写、相似词不误报、源码与第三方内容以及原有路径检查。内容拒绝用例不传分发清单，避免以哈希失败代替匹配能力；恢复后重新核对清单和副本完整性。不会执行合成二进制、修改输入候选或把词表及夹具加入分发。结果为离线检查，不代表已执行完整项目词表或 Unity 验收。

合成扫描验证入口为 `Build~/TestScanner.ps1 -ScannerDirectory <候选运行目录>`。它只在模块 `Temp~/` 中生成纯文件夹具，覆盖中文/空格路径、移除系统 .NET 搜索路径后的全量、同 GUID 移动增量及重建。此入口检查结果状态与数量，数据库逐行一致性由独立数据库验证确认，不扩大为完整 Unity 安装验收。

只读查询核心的原生 SQLite 合成回归入口为 `pwsh -NoProfile -File ./Build~/TestReadOnlyQueries.ps1`，可用 `-OutputDirectory` 指定本仓库 `Temp~/` 内的新目录。使用固定源码 SDK 10.0.300 和仓库 SQLite，覆盖排序与既有 Store 比对、只读性、分页视图、输入校验、包依赖、缺失引用、并发连接和查询中途提交的事务一致性；不依赖 MCP SDK。该入口属于开发验证，不要求安装用户具备 SDK，也不替代 HTTP/MCP、实际 AI 客户端或完整 Unity 包验收。

MCP SDK 适配验证入口为 `pwsh -NoProfile -File ./Build~/TestMcpTools.ps1`，追加 `-Http` 执行双协议会话的本机 HTTP 夹具（此开发测试需要 Python 3.13）。使用固定 Core SDK 2.4.0 和 net10.0 测试依赖锁文件，缓存、构建及合成索引均位于 `Temp~/`。preview.11 的最小安装包包含无条件编译的 MCP 服务和固定 DLL；测试锁文件不替代 .NET Standard 2.0 分发锁文件。详见源码中的 MCP 查询合同。

调度与原生取消的开发回归入口为 `pwsh -NoProfile -File ./Build~/TestRequestScheduler.ps1`。在 `Temp~/` 中验证会话/队列上限、轮转、取消与超时、活动任务真实退出后回收、空闲会话过期，以及固定 SQLite 长语句的 progress callback 取消；不启动真实工程的 MCP 服务。

相同源码、SDK、运行时和依赖应产生相同的扫描器文件内容；压缩包容器字节还可能受文件时间等归档元数据影响，不将压缩包字节相同作为普通使用门槛。

候选生成不代表已完成干净工程安装、重启或卸载验收，也不自动上传、同步仓库或正式发布。项目角色和脱敏规则见 [项目脱敏](ProjectRolesAndSanitization.md)。

服务生命周期的隔离 Unity 验证入口为源码专用 `Build~/TestMcpService.py`，用 `--unity` 与 `--package` 指定 Editor 和 Temp~ 内完整 tarball；源码模式用 `--scanner-directory` 指定自包含扫描器，SDK 使用仓库随附文件。该入口不下载依赖、不切换现有工程包引用，以隐藏批处理 Editor 验证启停、重载、主线程快照、认证、正常退出和索引保留，详见源码中的 MCP 服务合同。

2026-12-02 验证工具修正：Unity 2022.3.62f3 的进程级 GI 缓存参数使用 `-giCustomCacheLocation <本轮输出目录/GiCache>`；`GICacheFolder` 是偏好键，先前作为启动参数传入没有实现重定向。已在本轮隔离 Editor 启动及异常退出后重开中，分别读取实际 `Lightmapping.diskCachePath` 并核对日志确认其位于 Temp~，没有修改全局缓存偏好或清理共享缓存。既有 `TestMcpService.py` 的两处启动同步该参数并记录目录；入口仅做静态/帮助检查，没有重跑已收口的完整服务矩阵。该结论限定此 Editor 版本及 GI 缓存，不宣称 Unity 的全部用户级数据或自身许可网络均被隔离。

MCP Editor 依赖固定为官方 Core SDK 2.4.0 的 .NET Standard 2.0 资产，19 个 DLL 位于 `Editor/Plugins/Mcp/`，仅启用 Windows Editor 并显式引用。`Build~/McpDependencies.json` 固定 DLL、归档 SHA-512、NuGet 内容哈希、上游提交、许可及声明身份；`McpDependencies.lock.json` 固定该目标的依赖闭包。第三方原文位于 `ThirdParty~/Mcp/`。正常源码/安装包使用已核对文件，不在使用时运行 NuGet 或联网恢复；打包检查逐文件核对哈希、程序集引用、导入元数据和许可。
