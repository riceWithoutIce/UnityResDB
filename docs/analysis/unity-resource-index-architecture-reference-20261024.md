# Unity 资源索引开源项目：架构参考复核

日期：2026-10-24。范围：公开源码只读调研，以及与 ResDB 冻结基线的定点对照。
未安装、编译或运行候选；未启动 Unity、读取 ZT、测试 Full Rebuild 或改动产品源码。
本轮补读四个项目的十个固定 commit 文件，复用上一轮的主实现证据。

## 判断

值得借鉴的是成果的组织、复用与查询范围控制。没有证据支持把 Editor 依赖型
采集器直接接回 ResDB，或用这些工具的搜索速度承诺完整冷态构建速度。

ResDB 已接受的边界更明确：`external-source-reference-index-v1.md:34` 要求全量与
增量索引不调用 AssetDatabase、不等待 Unity 主线程。它是 source-visible 图，
不承诺 Unity importer 语义等价。借鉴数据模型不等于接受新的采集来源。

## 1. Editor 阻塞：追到实际执行入口

| 工程 | 源码执行链 | 对我们意味着什么 |
| --- | --- | --- |
| Asset Relations Viewer (ARV) | Editor 协程注册到 `EditorApplication.update`；准备阶段将排序、时间戳读取和缓存加载放入 Task；之后资源加载、`UpdateAssetsForPath`、SerializedProperty 遍历在协程链执行 | 确实有后台工作，但核心对象采集没有因此成为外部索引。不可只根据 Async 命名判定不会阻塞 |
| Asset Usage Detector (AUD) | Window 直接调用 `core.Run`；Run 同步执行资源循环，先调用 `SaveAssets`，候选通过后 `LoadAllAssetsAtPath`；场景搜索可以 additive 打开场景 | 它是交互式 Editor 搜索器；进度条和取消检查不构成后台隔离，也不能视为无文件/场景副作用 |
| ReferenceFinder | 菜单/Refresh 按钮直接调用 `CollectDependenciesInfo`；同步遍历 GetAllAssetPaths，逐项调用依赖 Hash/GetDependencies，生成反向图并写缓存 | 构图仍占用 Editor 执行链；缓存可减少重复采集，但不消除全范围检查成本 |
| Dependencies Hunter | `FillReverseDependenciesMap` 同步遍历所有路径并调用 GetDependencies；可选 Addressables 来源另读文本或 SerializedObject | 规则可扩展值得参考；执行方式不符合外部独立构建方向 |
| unity-asset-indexer (UAI) | Rust 独立进程内扫描包；线程池产出、单 Writer 写库 | 选定索引路径没有 Unity API 依赖。但系统 CPU、内存与磁盘争用仍可能影响 Editor，独立进程不是零影响保证 |

ARV 的两个具体细节：

- `ExecuteAssetUpdate` 在**一个路径的处理完成后**检查 Stopwatch 是否超过 1000ms，
  才 `yield return null`。因此它不是每帧 1ms/若干毫秒的严格预算；单资源也可能越过阈值。
- 后续有 `Task.WaitAll(unfinishedTasks, 200)`，以及准备更新时的 `PackAllAtlases`。
  前者在等待未完成任务时可同步等待至 200ms，后者可能引入打包工作。

以上是静态执行路径和阈值，**不是实测 UI 卡顿值**。本轮没有运行时响应性证据。
这也不是要求修复第三方工程；它们的交互式工具定位与 ResDB 不同。

## 2. 逐项目：值得参考的具体机制

### ARV：按来源保存关系成果，再组合图

`AssetDependencyCache` 按文件/Resolver 保存时间戳；`AssetNode.ResolverDatas` 按
Resolver 保存依赖；构图时按启用的 Resolver 和 DependencyType 选择成果。
`RelationLookup` 将这些成果组合成正向关系，再派生反向关系。查看界面位于另一层。

对 ResDB 的参考价值：把**某个资源、某种规则生成的成果**与全局候选组装分开考虑。
这种成果可以成为未来版本化复用单元，而不是每次都重新遍历原文。
但 ARV 的 ResolverHash/时间戳不是我们所需的内容身份和语义版本证明；版本化、
源稳定性、全局 GUID 冲突、覆盖和最终发布仍须由 ResDB 自己定义。

现有 ResDB 已有 Provider、资源 attempt、Facts、Aggregator 和独立查询/UI。
因此“加 Resolver 接口”“分离 UI”本身不构成新增收益；真正待讨论的是能否
在完整规则绑定下复用成果，或调整成果准备与全局校验之间的串行关系。

### AUD：先判断候选，再做详细搜索

`AssetHasAnyReference` 利用资产依赖缓存判断当前目标是否可能被引用。
只有候选通过后才加载对象并执行详细搜索。持久 CacheEntry 保存依赖 Hash、
直接依赖和文件大小；`verified` 与目标相关的 `searchResult` 是不同状态，
每轮搜索会重置后者。源码也处理“重命名未改变依赖 Hash”的缓存路径问题。

对 ResDB 的参考价值：**持久事实、缓存有效性、单次查询临时状态分开**；详细证据
定位可以从现有图筛选候选，而不必每次都扫描工程。

这主要服务于定向查询。首次没有图时仍需建图；若将完整证据推迟到用户查询时，
就是产品契约变化，不能称为当前 Full Rebuild 的等价优化。筛选器的完备性还必须
覆盖 ResDB 接受的关系来源，不能用 Unity 依赖图排除它未表达的源引用。

### ReferenceFinder：直接边为基础，反向关系派生，GUID 字典编码

按依赖 Hash 复用直接依赖，再派生反向引用。序列化时建立 GUID→整数位置字典，
将依赖保存为整数数组，避免每条边重复保存完整 GUID 字符串。

这适合作为内存图和传输表示参考；不应直接推出“替换 SQLite”或“改 FlatBuffers”。
ResDB 当前 `reference_edges` 与 `reference_evidence` 已分表，并有目标→来源索引，
“拆开图和证据”“支持反向查询”均是已有能力。
只有证实 GUID/路径重复表示在当前链路占有显著成本，字典编码才有独立收益假设。
它不会消除 YamlDotNet 的 Scalar/Token 创建。

补正上一轮缓存位置描述：README 描述的 Library 缓存不能代表当前固定源码。
当前 `ReferenceFinderData.cs:17` 的实际 `CACHE_PATH` 为 `xdfdf`，另有
`Library/ReferenceFinderCache` 常量。还存在 native DLL/unsafe 读取。
所以当前生成数据位置与分发不满足直接采用的已核实条件。

### UAI：包成果替换、重任务先调度、可选负载独立

- `indexer.rs` 将待扫描包按大小降序交给工作线程，意图减少末尾只剩一个长任务。
- 一个包扫描成功后，Writer 在事务中替换该包资产与引用；包失败则记录错误。
- 预览图单独分库、独立发送，核心关系表仅保存资产与依赖 GUID。
- 未变化包按 size/mtime、成功状态、是否已有成果等条件跳过。

对 ResDB 的参考价值：资源成果单元、成本感知调度，以及非核心展示负载的独立生命周期。
但包级事务不是项目级原子发布，不能替换 ResDB 候选校验后切换 generation 的保证。
其所有包扫描完成之前也已有元数据更新、删除和逐包提交，不能描述成全局快照发布。

不能照搬的部分：GUID 正则不是结构化引用；大于 256MiB 的文本资源只从头部
8192 字节采引用并标记 truncated；小于等于上限的文本读取到 Vec 后执行正则，
不是当前 YAML 契约下的常量内存完整解析。工作消息用无界 mpsc，entries 在包内
积累至 Done，32MiB 预览分块也不构成全局内存上限。

“大小优先”仅是调度启发。ResDB 的文件大小与解析成本、引用密度不完全相关；
改变顺序可能影响失败顺序和内存峰值。没有代表项目证据支持现在修改调度。

### Dependencies Hunter：扩展关系来源必须显式命名

普通 AssetDatabase 关系与可选 `m_AssetGUID` 文本/对象扫描分开配置。
值得借鉴的是把关系来源、覆盖和启用成本显式暴露；不是照搬其正则或自动扩大
ResDB 支持范围。ResDB 已有声明式覆盖与 Provider 路由，这主要是产品呈现参考。

## 3. 与现有基线相比，哪些是新机会

| 借鉴方向 | 当前 ResDB 状态 | 可能减少的工作 | 适用场景 / 判断 |
| --- | --- | --- | --- |
| 外部 Worker、并行生产者、单 Writer、批量写入 | 已有 | 机制本身没有新增节省 | 保持，不能包装为新路线 |
| 图与证据分离、正反向查询、独立 UI | 已有表/索引/接口责任 | 不能仅靠重新命名减少构建 | 保持；物理延迟生成另属契约变化 |
| 版本化单资源解析成果复用 | 本轮未见 Full 路径复用解析成果；Full 的 baseline 明确为 null | 命中时可避免重做解析/投影；读取验证和成果回放仍计费 | 已有成果的全量/增量；值得优先讨论，冷态不省解析 |
| 准备、单资源处理与全局校验的阶段重组 | 当前先接受 Manifest，再并行消费记录 | 可能缩短首资源派发前缀，避免重复准备；全局证明工作仍须做 | 冷态也可能有收益；需要新设计，第三方源码不证明可直接移除 barrier |
| 图筛选后按需生成详细证据 | 当前完整引用证据属接受规则 | 定向查询可减少详细处理范围 | 产品另案；不能默认改变完整构建承诺 |
| GUID/路径字典编码 | SQLite 图/证据已有分层，链路仍含字符串 | 潜在减少内存/传输/存储重复 | 次级方向，先明确当前重复成本，不能据此宣称解决扫描瓶颈 |
| 成本感知任务调度 | 选定生产路径消费 Manifest；准备按逻辑路径、有界宽度执行 | 可能减少长尾和队首等待 | 备选，不保证总 CPU/分配下降 |

Full 不读上代 baseline 的源码位置：`IndexWorkerRuntime.cs:991`。
Manifest 消费与并发：`:1029`；候选校验和发布：`:1088`、`:1114`。
现有图/证据分表：`AggregatorDatabase.cs:361`、`:388`，反向索引 `:399`。
这些是静态结构证据，不是这几个潜在方向的性能实测。

Editor 也并非零成本：当前 `UnityResDBAssetPostprocessor` 会读取配置并持久记录变更。
正确约束应是“不把全量资源加载、依赖遍历、解析、构图和等待重活放回主线程”，
不能把外部架构表述为所有 Editor 回调绝对无阻塞。本轮不扩展审计这些既有回调。

## 4. 直接采用准入

继续保持基线是不新增技术的对照选项。以下针对直接采用，而非阅读设计。

| Gate | ARV / AUD / ReferenceFinder / Hunter | UAI |
| --- | --- | --- |
| 目标环境与外部独立索引 | fail：采集依赖 Editor，与冻结边界冲突；实际目标版本兼容性 unknown | pass(源码结构)：选定核心不依赖 Unity；本机产物运行 unknown |
| 正式分发/构建路径 | 多数有包/源码入口；ReferenceFinder native 来源与构建 unknown | 文档给出 release/Cargo；实际交付验证 unknown |
| 数据所有权、范围、可清理性 | ARV/AUD Library 可定位；RF 当前相对路径不符合预期；迁移到 ResDB 所有权 unknown | 默认用户目录，支持配置；项目内完整隔离和上限 unknown |
| ignore / 排除一致性 | unknown：Unity 枚举/各工具过滤不等价 ResDB Roots/Excludes | unknown：包库发现不是当前工程范围模型 |
| 文件/进程/网络副作用 | ARV 打包、AUD 保存/加载/打开场景；不符合直接作为只读外部 Provider | core 读包写索引；全产品含其他功能；最小隔离子集 unknown |
| 可重复建立、刷新、验证、移除 | 文档有入口；受控流程未验证 | 文档有 CLI；受控流程未验证 |
| 集成语义与发布边界 | fail：不能直接提供同样源证据与外部执行 | fail：正则/截断/包级提交不等价当前完整结构化引用和全局发布 |
| 相对冻结基线优势 | 有缓存/定向查询设计价值；无冷态等价提速证据 | 有独立服务/成果组织价值；语言与并行不是等价提速证据 |

决策：**延期直接采用；保留设计参考，未批准 POC。** 不为填写 unknown 而安装工具。

## 5. 建议继续讨论的两个独立设计问题

1. **冷态构建阶段重组**：单资源有哪些工作能在全局 Manifest 接受前做完并隔离暂存？
   哪些身份/范围/冲突校验必须等全局完成？证明保留以后，是否还有可减少的重复读取和串行前缀？
2. **已有成果的全量重建**：什么内容与语义身份足以复用单资源成果？需要绑定 source/meta、
   parser/Provider/规则版本、证据模式，以及路径和范围等实际依赖；损坏、失败和旧覆盖不得伪装命中。
   零引用资源也必须保留“已验证且无引用”的成果与覆盖证明。

两个问题分开估算；后者不充当首次冷态 ≤600 秒验收。现阶段只讨论责任、代价和保持的保证。

## 固定源码与回执

沿用上一轮固定身份：ARV `2683b76e4936510f455a7ebea9149b9ec2c67136`；
AUD `7b291b2190e4352eeaa110cbb929365131794e0b`；
ReferenceFinder `2bcb16cbae462c4265bda3a3c160b107b3c55f55`；
UAI `ff8a1112c55d83c21138431ac2630d7e13432fce`；
Hunter `fbf69662ede0af7dfaf3e2440d32514c157a5ad0`。

- [ARV 协程绑定 Editor update](https://github.com/innogames/asset-relations-viewer/blob/2683b76e4936510f455a7ebea9149b9ec2c67136/NodeDependencyLookup/Editor/Utility/EditorCoroutine/EditorCoroutineWithExceptionHandling.cs#L22)
- [ARV 后台准备、200ms 等待与1000ms让出检查](https://github.com/innogames/asset-relations-viewer/blob/2683b76e4936510f455a7ebea9149b9ec2c67136/NodeDependencyLookup/Editor/Utility/NodeDependencyLookupUtility.cs#L210)
- [ARV 分 Resolver 成果](https://github.com/innogames/asset-relations-viewer/blob/2683b76e4936510f455a7ebea9149b9ec2c67136/NodeDependencyLookup/Editor/Caches/AssetDependencyCache/AssetNode.cs#L12)
- [AUD 同步 Run 与 SaveAssets](https://github.com/yasirkula/UnityAssetUsageDetector/blob/7b291b2190e4352eeaa110cbb929365131794e0b/Plugins/AssetUsageDetector/Editor/AssetUsageDetector.cs#L106)
- [AUD 候选通过后加载资源](https://github.com/yasirkula/UnityAssetUsageDetector/blob/7b291b2190e4352eeaa110cbb929365131794e0b/Plugins/AssetUsageDetector/Editor/AssetUsageDetector.cs#L417)
- [ReferenceFinder 同步采集与缓存路径](https://github.com/blueberryzzz/ReferenceFinder/blob/2bcb16cbae462c4265bda3a3c160b107b3c55f55/ReferenceFinder/ReferenceFinderData.cs#L17)
- [ReferenceFinder GUID 字典编码](https://github.com/blueberryzzz/ReferenceFinder/blob/2bcb16cbae462c4265bda3a3c160b107b3c55f55/ReferenceFinder/ReferenceFinderData.cs#L357)
- [UAI 大包优先与工作消息](https://github.com/vibotaku/unity-asset-indexer/blob/ff8a1112c55d83c21138431ac2630d7e13432fce/src/indexer.rs#L256)
- [UAI 单包事务替换](https://github.com/vibotaku/unity-asset-indexer/blob/ff8a1112c55d83c21138431ac2630d7e13432fce/src/db.rs#L413)
- [UAI 文本扫描与截断](https://github.com/vibotaku/unity-asset-indexer/blob/ff8a1112c55d83c21138431ac2630d7e13432fce/src/unitypackage.rs#L465)

新增十份源码及 blob 身份/SHA-256 位于
`.codex-artifacts/fullbuild-cost-reassessment-20261024/architecture-source-research/source-ledger.json`。
原十八份源码及九仓库初筛证据保持在 `open-source-research/`。
采集脚本首次遇到已有 summary 缺少 ReferenceFinder 条目而停止；补用原有固定 commit
记录继续，已取得文件不重复请求。不涉及测试尝试、候选运行或任何外部写入。
