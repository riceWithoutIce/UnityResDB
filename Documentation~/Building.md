# 本地构建与候选包

版本号的唯一来源、候选交付升版时机及兼容检查边界见 [版本号管理合同](Versioning.md)。窗口顶部显示当前安装版本；候选构建不等同于真实 UPM 安装验收。

## 环境

使用 Windows x64、PowerShell 7、.NET SDK 10.0.300 和系统 `tar`。这些工具只用于源码构建，安装包使用者无需安装 SDK 或版本管理系统。普通源码目录或解压目录可以构建，不要求 Git/SVN、提交号、仓库状态或外部 AI 服务。

SDK 版本记录于 `Scanner~/global.json`；运行时版本与 SQLite 身份记录于 `Build~/BuildSettings.json`。构建脚本不安装 SDK、不修改系统 PATH。首次恢复固定运行时可能从官方 NuGet 源下载运行文件，所有包缓存与临时目录都限定在模块 `Temp~/`，再次构建可复用缓存。对应版本的原始许可证和第三方声明保存在 `Build~/ThirdParty/`，构建时直接带入产物，不再单独联网获取文本。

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

合成扫描验证入口为 `Build~/TestScanner.ps1 -ScannerDirectory <候选运行目录>`。它只在模块 `Temp~/` 中生成纯文件夹具，覆盖中文/空格路径、移除系统 .NET 搜索路径后的全量、同 GUID 移动增量及重建。此入口检查结果状态与数量，数据库逐行一致性由独立数据库验证确认，不扩大为完整 Unity 安装验收。

相同源码、SDK、运行时和依赖应产生相同的扫描器文件内容；压缩包容器字节还可能受文件时间等归档元数据影响，不将压缩包字节相同作为普通使用门槛。

候选生成不代表已完成干净工程安装、重启或卸载验收，也不自动上传、同步仓库或正式发布。项目角色和脱敏规则见 [项目脱敏](ProjectRolesAndSanitization.md)。
