# Unity 资源索引开源项目调研 — 2026-10-24

## 结论

存在多个相关公开项目。最值得继续作架构参考的是 Asset Relations Viewer、
Asset Usage Detector、ReferenceFinder，以及独立的 unity-asset-indexer。
本次已核对官方 GitHub 元数据、README 与选定实现源码；没有安装、编译、执行
这些工具，没有 Unity/消费者操作，也没有代表项目性能比较。

没有找到本轮证据足以确认的直接替代品，能够同时满足当前 ResDB 的外部索引、
完整结构化引用与坐标、输入稳定性、失败原子发布和已声明覆盖要求。这是初筛结果，
不是所有开源工程均不存在此能力的证明。项目声称的快速搜索不能换算为本工程
完整冷态 Full Rebuild 提速。

最有价值的共同设计是依赖图缓存、变更后局部刷新、图模型与查看界面分离，
以及按不同数据契约选择不同提取方法。已有并行扫描、单 Writer 或批量写入
也见于同类项目；这些机制本身并非当前 ResDB 尚未采用的新方向。

## 搜索与证据范围

通过 GitHub CLI/API 搜索：`unity asset reference finder`、`unity asset dependency graph`、
`unity asset index`、`unity asset usage detector`、`unity dependencies in:name`、
`asset relations viewer`、`unity reference finder cache`、`unity dependency indexer`、
`unity ReferenceFinder`、`unity guid reference cache`、`unity asset dependencies analyzer`。
筛选依赖/反向引用/索引工具，排除代码索引、资源链接合集等名称命中但用途不同的结果。

查阅九个仓库的元数据、README、固定 commit 树，并读取下列主实现的选定文件。
本地原始回执和源码摘本在
`.codex-artifacts/fullbuild-cost-reassessment-20261024/open-source-research/`。
没有 clone、导入二进制、执行远端脚本或使用未声明 benchmark。

## 主要候选

| 工程 | 核对的机制 | 值得借鉴 | 与当前 ResDB 的主要差异 |
| --- | --- | --- | --- |
| [innogames/asset-relations-viewer](https://github.com/innogames/asset-relations-viewer) | 可独立于 UI 使用的 NodeDependencyLookup；按 Resolver 拆分 Cache；SerializedObject/SerializedProperty 解析对象引用；按文件/Resolver 时间戳更新 | 图核心与 UI 分离，多类节点/边，按资源/Resolver 保存成果，按需加载缓存 | “独立 Cache”仍是 Unity Editor 内能力，不是独立 .NET 索引器；时间戳失效不能替代当前稳定性证明；属性路径不同于原始 YAML 行列 |
| [yasirkula/UnityAssetUsageDetector](https://github.com/yasirkula/UnityAssetUsageDetector) | CacheEntry 用 GetAssetDependencyHash 验证，GetDependencies(path,false) 获取直接依赖；Library/AssetUsageDetector.cache 持久化；在候选基础上进行对象使用搜索 | 用已有依赖图缩小详细搜索，缓存验证与搜索结果分层 | 依赖 Unity API/对象系统，主要为查找指定对象的使用；不是完整外部结构化引用数据库 |
| [blueberryzzz/ReferenceFinder](https://github.com/blueberryzzz/ReferenceFinder) | GetAssetDependencyHash 未变则复用；GetDependencies(path,false) 构建直接边，再派生反向引用；README 描述用整数位置压缩依赖记录 | 紧凑图表示，直接边与反向边分离，按变化刷新 | 当前固定源码带 Unity_FlatBuffers_Dll 的 DllImport/unsafe 缓存读取，构建分发未验证；不能依据老 README 认定当前版本纯 C# 可直接使用；不含 ResDB 级原始证据 |
| [AlexeyPerov/Unity-Dependencies-Hunter](https://github.com/AlexeyPerov/Unity-Dependencies-Hunter) | GetAllAssetPaths + GetDependencies 建图；可选 AssetReference 扫描使用 ReadAllText/正则；提供窗口与调用 API | 简洁的资产级图和使用/未使用分类，扩展依赖来源 | Editor API 为主；可选文本扫描不是完整 YAML 验证；包含删除功能，与 ResDB 只读索引职责不同 |
| [vibotaku/unity-asset-indexer](https://github.com/vibotaku/unity-asset-indexer) | 独立 Rust CLI/server/MCP；流式遍历 unitypackage；包级并行扫描 + Writer，SQLite/FTS；文本 GUID 正则生成 refs(asset_id,dep_guid) | 工具/查询共用索引核心，包级成果替换，索引与缩略图分库 | 输入是 unitypackage 库而非变化中的 Unity 工程；没有 YAML field path/行列型 Fact；默认用户目录数据；扫描上限与 truncated 状态、size/mtime 失效和通道内存边界均不能直接继承为当前完整性保证 |

Asset Relations Viewer 的源代码还在准备更新时调用 PackAllAtlases。调研只读它的
架构，不把“查看器”名称误当成运行时没有导入/打包副作用的证明。

## 补充候选与排除原因

| 工程 | 实际覆盖 | 初筛处理 |
| --- | --- | --- |
| [Unity-Harry/Unity-AssetDependencyGraph](https://github.com/Unity-Harry/Unity-AssetDependencyGraph) | 对选中根调用 GetDependencies(path,false)，用 GraphView 展示 | 作为图 UI 参考；不是完整索引服务。LICENSE.md 明确 Unity Companion License，不是 MIT；GitHub API 的 NOASSERTION 不等于无许可 |
| [networm/FindReferencesInProject2](https://github.com/networm/FindReferencesInProject2) | README：Windows 调用 ripgrep，macOS 使用 Spotlight；按指定资产文本查找 | 搜索工具参考。作者的数秒级案例是特定文本查询，不是结构化全项目索引验收；本次没有执行或源码验证其搜索实现 |
| [Lordinarius/Unity-Asset-Reference-Finder](https://github.com/Lordinarius/Unity-Asset-Reference-Finder) | DoSearch 使用 Resources.FindObjectsOfTypeAll<Component>，再反射组件字段；打开脚本定位字段 | 载入对象引用查找；不视为全工程持久索引或独立 YAML 解析方案 |
| [studio-boxcat/unity-assetdb](https://github.com/studio-boxcat/unity-assetdb) | Rust GUID/类型/名称/子资源索引；按行识别有限文档头与键，TopOnly 可在第二文档头结束；紧凑 bincode 存储 | 证明“身份目录”和“完整引用索引”可承担不同职责；不是完整引用图替代。仓库已归档，README 指向的 boxcat-rust-tools 本次 API 返回 404，无法确认当前继任项目可用性；部分 bake 路径具有生成 meta 的能力，不得直接套入只读索引 |

## 当次元数据与固定源码身份

Stars 与 pushed_at 仅为当次 GitHub 元数据，不作为质量或性能证明；pushed_at 也不是
每个源码文件的最后修改日期。

| 仓库 | Stars | pushed_at (UTC) | 状态 / 许可 | 本次固定 commit |
| --- | ---: | --- | --- | --- |
| innogames/asset-relations-viewer | 189 | 2026-09-29 | 未归档 / MIT | `2683b76e4936510f455a7ebea9149b9ec2c67136` |
| yasirkula/UnityAssetUsageDetector | 2059 | 2026-10-17 | 未归档 / MIT | `7b291b2190e4352eeaa110cbb929365131794e0b` |
| blueberryzzz/ReferenceFinder | 501 | 2025-07-29 | 未归档 / MIT | `2bcb16cbae462c4265bda3a3c160b107b3c55f55` |
| AlexeyPerov/Unity-Dependencies-Hunter | 726 | 2026-10-18 | 未归档 / MIT | `fbf69662ede0af7dfaf3e2440d32514c157a5ad0` |
| vibotaku/unity-asset-indexer | 0 | 2026-10-18 | 未归档 / MIT | `ff8a1112c55d83c21138431ac2630d7e13432fce` |
| Unity-Harry/Unity-AssetDependencyGraph | 368 | 2021-01-27 | 未归档 / Unity Companion License | `abc0e6551d18c54ed9f759cdd005eea0f14f8ac4` |
| networm/FindReferencesInProject2 | 81 | 2021-01-30 | 未归档 / MIT | `36af12310f9d8238de05acee218948b2748c3af1` |
| Lordinarius/Unity-Asset-Reference-Finder | 46 | 2019-10-15 | 未归档 / MIT | `efbeb5ff95e9fa074521d440080839880b04b6d8` |
| studio-boxcat/unity-assetdb | 0 | 2026-06-11 | 已归档 / API: Apache-2.0 | `34b191f30ceb99a01d9e3a6de2f48543f085b77b` |

## 关键源码入口

- [ARV Cache、按 Resolver 时间戳判断变化](https://github.com/innogames/asset-relations-viewer/blob/2683b76e4936510f455a7ebea9149b9ec2c67136/NodeDependencyLookup/Editor/Caches/AssetDependencyCache/AssetDependencyCache.cs#L102)
- [ARV SerializedProperty 遍历](https://github.com/innogames/asset-relations-viewer/blob/2683b76e4936510f455a7ebea9149b9ec2c67136/NodeDependencyLookup/Editor/Caches/AssetDependencyCache/AssetTraverser/AssetSerializedPropertyTraverser.cs#L68)
- [AssetUsageDetector 依赖 Hash 与缓存刷新](https://github.com/yasirkula/UnityAssetUsageDetector/blob/7b291b2190e4352eeaa110cbb929365131794e0b/Plugins/AssetUsageDetector/Editor/AssetUsageDetectorCache.cs#L38)
- [ReferenceFinder 按依赖 Hash 更新](https://github.com/blueberryzzz/ReferenceFinder/blob/2bcb16cbae462c4265bda3a3c160b107b3c55f55/ReferenceFinder/ReferenceFinderData.cs#L126)
- [Dependencies Hunter 建图](https://github.com/AlexeyPerov/Unity-Dependencies-Hunter/blob/fbf69662ede0af7dfaf3e2440d32514c157a5ad0/Editor/DependenciesHunter.cs#L1896)
- [UAI GUID 正则和扫描上限](https://github.com/vibotaku/unity-asset-indexer/blob/ff8a1112c55d83c21138431ac2630d7e13432fce/src/unitypackage.rs#L33)
- [UAI 包扫描与 Writer](https://github.com/vibotaku/unity-asset-indexer/blob/ff8a1112c55d83c21138431ac2630d7e13432fce/src/indexer.rs#L256)
- [UAI refs 表的资产级粒度](https://github.com/vibotaku/unity-asset-indexer/blob/ff8a1112c55d83c21138431ac2630d7e13432fce/src/db.rs#L66)
- [assetdb 有限字段 Parser](https://github.com/studio-boxcat/unity-assetdb/blob/34b191f30ceb99a01d9e3a6de2f48543f085b77b/src/asset.rs#L35)

## 技术准入初筛

目标是外部、只读、资源有界的 ResDB 索引。本轮不选择集成；下表针对直接采用，
不是针对阅读与借鉴。没有新技术选项仍是保持已冻结基线。

| Gate | ARV / UsageDetector / ReferenceFinder | UAI |
| --- | --- | --- |
| 目标环境 | unknown：当前目标 Unity 版本未运行验证；Editor 依赖与外部独立执行目标不符 | pass(文档)：声明 Windows x64 独立分发；本机运行 unknown |
| 支持的构建/分发 | ARV/AUD 有 UPM 入口；ReferenceFinder 当前 native DLL 来源/构建 unknown | pass(文档)：release 与 Cargo 构建；实际产物未验证 |
| 数据范围、可丢弃性 | ARV/AUD 缓存在 Library；ReferenceFinder 当前源码 CACHE_PATH 为相对路径 xdfdf，不能沿用 README 位置描述；改为 ResDB 专属所有权/上限 unknown | 默认用户 home 不符合项目隔离；--home 可配置，但完整隔离与上限 unknown |
| ignore / 排除一致性 | unknown：与 ResDB Roots/Excludes/覆盖契约尚未映射 | unknown：包库遍历与项目排除契约不同 |
| 文件/网络/凭据副作用 | Editor 对象加载；ARV 打包调用；没有执行，不能认定运行只读 | CLI 含导出与可选网络认证；只读功能子集隔离尚未设计 |
| 重复建立/刷新/验证/移除 | 安装及缓存刷新有文档；受控流程未验证 | CLI 有文档；ResDB 可重复流程未验证 |
| 集成边界 | 作为图/缓存架构参考清晰；直接替换外部 Provider 的边界不成立 | 可借鉴索引服务分层；输入/Fact/源变化/发布协议不匹配 |
| 相对基线优势 | 缓存态潜在价值；没有冷态等价提速证据 | 原生实现与并行不构成相同语义下的优势证明 |

决策：**延期直接采用；继续架构对照讨论。没有批准 POC 或安装。**
现有源码差异、隔离及语义门槛足以阻止直接集成，无须为了准入表额外安装工具。

## 对下一轮设计讨论的启发

1. 单独定义基础资产目录、资产级直接依赖图、字段/位置型引用证据各自的职责。
   若提出详细证据按需生成，必须承认这是当前完整引用语义的产品/契约变化；
   不能把已有 Summary 模式换名后当作新优化，也不能用 GUID 搜索宣称等价。
2. 对稳定输入复用版本化解析成果，分别计算冷态成本、缓存建立成本和刷新收益。
   Unity 依赖 Hash 或文件时间戳只是这些工具的失效机制，不是可以直接迁移的
   ResDB 内容身份/变化窗口证明。
3. 用 ARV 的 Resolver/Cache/UI 分离帮助讨论资源成果的所有权；用 UAI 的
   扫描/存储/查询分层作对照。当前 ResDB 已有的单 Writer、批次与并发机制应列为
   基线已有能力。只有找出新增可移除工作或串行依赖，才形成新的优化假设。

## 操作与证据限制

初始搜索误经 gh.cmd 包装器传递含 & 的 URL，产生多余输出与命令参数错误，随后
改用已定位的 gh.exe 和结构化 -f 参数；没有据此写入外部状态或使用失败搜索为结论。
一次 UAI 源码请求 TLS 超时，稍后同一固定 commit 的请求成功；不是性能测试重跑。
boxcat README 指向的新仓库返回 404，仅报告不可访问，不推断其被删除或私有化。

提交先于本次研究：本地 checkpoint `b47e37b65d3235ebfae374219aa0fd9415b29592`。
本报告为随后新增文档，未包含于该提交。没有 push、release、测试、安装或 Unity 运行。

后续源码定点复核与当前能力对照见
`unity-resource-index-architecture-reference-20261024.md`，其中补充了 Editor 协程实际
执行边界、1000ms 让出检查、200ms 同步等待、GUID 字典编码和单包事务的限制。
