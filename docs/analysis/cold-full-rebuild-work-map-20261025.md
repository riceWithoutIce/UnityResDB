# 无旧成果的完整重建：工作与信息交接清单

状态：只读源码与既有证据分析，2026-10-25。用户明确目标为无旧成果的完整重建，
不以跨作业成果复用、增量跳过或温缓存收益替代。TASK-165实现继续停止；本文不准入源码修改、
新测试、子agent、ZT访问、Unity启动或发布。

## 范围与结论

聚焦当前Fast/meta-coverage生产路径的初次候选构建及普通YAML路由。
不把普通路由推及large-YAML V4、opaque/code等路由的全部读取行为，也不假定已安装构建与dirty源码一致。

当前没有发现“全量YAML准备时读一遍、普通Provider再完整读一遍”的链路。
Inventory不读取内容；Manifest读取meta并在适用资源分类上读有限source前缀；
普通路由复用meta投影，单正文流同时供给Parser并计算内容哈希。
重复路径解析、存在性与身份获取可作为进一步核对对象，但不同观察时点不能直接视为重复保证。

## 工作清单

| 阶段 | 输入/读取 | 产出及后续复用 | 必要责任与优化边界 |
| --- | --- | --- | --- |
| Inventory | 目录枚举、配对存在性、source/meta文件身份；内容读取计数为0 | 资源路径/身份集合，供Manifest准备验证 | 确立初始观察范围，不能用“无旧成果”取消构建期间变化检测 |
| 单资源Manifest准备 | 路径/范围/重解析点检查、与Inventory前后身份比对；完整meta缓冲读取/解析/摘要；适用资源source前缀<=4KiB | GUID、分类、fingerprint、meta投影及强身份摘要 | meta内容和source前缀承担不同职责，不能称正文全量扫描 |
| 全局Manifest | 记录外排序、路径唯一性、GUID唯一性、持久化/摘要/回读验证 | 有界、排序、可校验的全局清单 | 路径排序与GUID排序不是同一索引；有序输入未证明可跳过其他契约 |
| 路由准备 | 容量准入、路径解析/fingerprint比对、meta强身份lease；source锁定流与前缀路由判断 | 源流、meta lease、meta引用和路由结果 | 有meta投影时不重读/重解析meta；无投影有显式回退，不能忽略 |
| 普通Provider | 前缀重放到同一流的TextReader；YAML扫描/语法/结构/上下文/引用投影；流式哈希 | FactBatch、终态计数及正文读取证明 | 不是先单独完整hash再完整parse；前缀重放不造成该流二次磁盘读取 |
| 身份完成 | 流Complete、长度/hash核对、meta lease和路径fingerprint再验证 | 正式source/meta哈希和来源证明、meta引用 | 这里验证较晚时点，不能复用较早观察直接取消后验检查 |
| Writer与候选收尾 | 归属/序号/计数、临时正文、完成晋升、图边/覆盖、目标解释、摘要/完整性/关闭 | 自包含有效候选 | TASK-164局部封存改造没有继续信号，不重开迁移 |
| 发布 | 现有候选/副本/目录/提交协议 | generation及active持久提交 | 逻辑有效与持久副本有效是不同保证，不能按文件相同删检查 |

容量等待、Producer背压、Writer等待和GC可发生在链路中。没有本轮时间对齐测量，
因此工作清单不是已测量的关键路径图，也不能给出新的阶段耗时占比。

## 信息交接的已实现与待核对

已实现：ManifestMetaProjection携带meta GUID/hash/externalObjects/强身份摘要；
PrepareYamlRouteAsync用强身份lease确认后复用投影；LockedSourceTextSession将捕获前缀重放给Reader，
哈希在底层同一读取流累计；CompleteOrdinaryIdentity核对EOF/长度/哈希及source/meta稳定性。

剩余具体核对对象：

1. 一个资源在Inventory→Manifest观察入口/出口→路由入口/出口各捕获哪些字段，
   哪些来自同一handle，哪些重新按path获取，分别覆盖文件替换、内容变化或路径重绑定。
2. 相同时间边界内是否多次获取同一信息；仅这些调用可研究合并为一次一致观察结果。
   跨时间边界仍保留验证，旧快照不能证明稍后未变化。
3. Manifest前缀与普通路由前缀确有不同阶段读取；前者用于分类，后者绑定锁定正文。
   若要复用字节，须证明内容身份连续性，且缓存/句柄/内存成本不能抵消节省。
   初期不据此引入全项目正文或前缀缓存。
4. 当前meta按有界缓冲读取后从内存解析和hash，是内存上的不同工作，不冒充重复磁盘读取。
   是否值得融合需独立收益证据，不自动成为新实现任务。

下一步优先只追踪一个普通资源的存在性/身份观察生命周期，产出“时点—字段—来源—保护风险”表。
先查真实生产方法，不再构造预设completed或mode标签来代替这些行为。

## 既有时间证据的使用限制

TASK-150历史部分运行：Manifest约121.616秒，其中collection约113.279秒；
源前缀约217.961MiB、meta约160.535MiB；fingerprint entered calls615407、attribute_success3005223。
这些是该次历史的逻辑操作/累计观测，不是当前OS调用/物理I/O次数或可以删去的工作量。
运行预算取消且未发布，不能得到完整重建阶段比例。未重新访问原工程、trace或启动测试。
来源：full-rebuild-baseline-20261024.md及preparation-parser-overlap-evidence-20261024.md。

## 本轮源码入口

- project-service-poc/.../SourceEpochProductionWorkerSession.cs:556、:625、:834、:1136
- project-service-poc/.../ProductionManifestScanner.Path.cs:8、:59
- project-service-poc/.../ProductionProjectService.cs:1400附近、:1495
- project-service-poc/.../ManifestReconcile.cs:466、:491、:501、:537
- project-service-poc/.../IndexWorkerRuntime.cs:1255、:1773、:1901
- stable-reader-poc/.../LockedSourceTextSession.cs:47、:85、:561
- stable-reader-poc/.../StableFileReader.cs:11

以上路径相对于Packages/com.rice.unity-resdb/Tools~；为只读源证据，不代表新构建或运行验收。

## 普通资源的观察生命周期（第二轮）

范围限定：source/meta均存在、meta投影有效、选择普通YAML路由并成功完成。
不计入fallback、变化后重处理、large-V4、异常分支；以下为源码调用关系，不是实测系统调用数。

| 时点 | 主要调用/字段来源 | 比较对象与责任 |
| --- | --- | --- |
| T0 Inventory | File.Exists配对；CapturePath分别打开source/meta取得强FileSignature | 保存初始路径指向、文件ID及变化字段；不读内容 |
| T1 Manifest入口 | ObservePresence检查共享祖先及source/meta叶子；CapturePath | 当前存在性/重解析点与Inventory初始强身份匹配 |
| T2 本资源读取开始 | ObserveResolvedPath再做独立ObservePresence | 保留当前已声明的读取开始边界；不是跨时点缓存 |
| T3 meta采集 | OpenStrongIdentityLease取得内容handle、另开path handle并比较；FileInfo fingerprint前后；完整meta读取 | 读取对象与当前路径匹配，内容长度及读取前后指纹一致 |
| T4 meta投影封存 | lease.Validate重新捕获原handle和当前path；正文hash、解析投影、强身份digest | 将meta内容/语义投影绑定到读取证明；之后释放lease |
| T5 source分类及Manifest出口 | source FileInfo fingerprint前后包围<=4KiB前缀读；FinalMetaFingerprint；外层ObservePresence及CapturePath再验证 | 分类前缀稳定；两文件仍匹配Inventory；meta最终指纹入Manifest |
| T6 Provider入口 | ValidateFingerprint两文件；重新打开meta lease并Validate，与投影强身份摘要比较 | Manifest到实际消费时的变化检测；无meta内容重读 |
| T7 正文流打开 | 已打开source handle与重新按path打开的handle强身份比较；长度比对；读取路由前缀 | 实际读取对象和当前路径一致；选择普通/其他路由 |
| T8 正文消费 | 前缀内存重放、底层同一流累积hash、Provider解析 | 引用证据对应这次实际读取；不是新的全文hash遍历 |
| T9 完成 | SourceSession.Complete再次比对前后handle/path身份及完整字节数；meta lease.Validate；ValidateFingerprint两文件 | 读完时对象/路径及source/meta配对仍稳定，生成最终来源证明 |

关键区分：

- FileInfo fingerprint提供长度、LastWriteTime；不提供完整强身份，也不能证明重解析点边界。
- CapturePath不是只查询元数据的轻量函数：它新建FileStream，再经CaptureHandle读取
  FileBasicInfo/FileStandardInfo/FileIdInfo（3次GetFileInformationByHandleEx）。
- CaptureHandle读取当前内容handle身份；CapturePath读取此刻名称所指对象。
  即使两者字段相同，比对责任也不同；不能用旧handle检查替代当前path检查。
- lease名为身份lease，但文件以共享读写/删除方式打开；不据名称宣称文件被冻结。
  一致性靠前后观察和比较，期间允许外部修改后被检测，不允许假定无变化。

### 已有局部合并，不重复计算收益

ObservePresence已经让source/meta共用祖先遍历；正常存在路径用GetAttributes判别，
File.Exists/Directory.Exists兼容回退仅用于缺失、权限或reparse等分支。
ResourceObservation已经保存同一资源的路径解析结果。不能再次以这些既有措施推算新收益。

### 可以设计比较的候选，尚未证明可删操作

1. **同一边界的结构化观察结果**：研究一份明确标时点的观察能否同时供给身份与fingerprint所需字段，
   避免相邻层再次按路径获取同类信息。先核对时间单位、来源、错误/缺失语义及路径—handle关系，
   不能简单把Windows原始时间数值强转为FileInfo.Ticks。
2. **接口责任归一**：T1/T2及T6/T7当前有多个相邻获取点，但它们已经有独立时点契约，
   没有证据称其冗余。若提议合并，必须先定义新的读取开始观察/身份获取顺序和等价变化检测，
   保留入口/出口证明；这属于设计调整，不是本轮发现了必须修复的bug。
3. 不扩大为跨阶段缓存祖先属性、全量保留句柄或复用旧前缀。它们会引入新的时效性、句柄或内存责任。

收益上界仍未知：历史频繁元数据操作支持调查动机，不提供本轮独占耗时；
“一次CapturePath包含一次打开和多次身份查询”也不能直接乘以固定毫秒推算全项目节省。
如果相同边界实际可合并的调用很少，应停止这条优化，而非继续削弱观察契约。

本轮只读补齐StableFileReader.cs:39/:984、WindowsFileIdentity.cs:14/:33、
LockedSourceTextSession.cs:115/:211、IndexWorkerRuntime.cs:2372及ManifestPreparationScheduling.cs:50附近。
未运行测试、访问ZT、启动Unity或派发子agent，TASK-165保持停止。

## 一次读取交付的证明及责任归属（第三轮，讨论草案）

设计目标为复用现有读取结果、减少重叠责任；不新建证明数据库、逐资源审计日志、hash层或发布协议。
普通源读取已有LockedSourceTextCompletion（成功/原因、FileSeal、BytesRead、Sha256、
HandleBefore/After、PathBefore/After）。ManifestMetaProjection已有meta内容hash/长度/GUID/引用投影和强身份摘要。
优先把这些现有数据明确组合和消费，不另建一套重复成果系统。

### 最小职责契约

| 职责 | 可交付的事实 | 不能据此推出 |
| --- | --- | --- |
| 绑定输入 | 受冻结根/范围约束的source/meta路径、预期Manifest指纹和GUID | 路径检查曾成功不能保证未来不被替换 |
| 完整读取 | 实际读取的字节数/内容hash/完整终态；失败必须有明确原因 | 读全不等于YAML语义或Provider成功 |
| 读取期间身份关系 | 前后handle与当前path匹配、长度与变化字段对账 | 这是既定文件系统观察模型下的证明，不是全项目原子快照或永久不变 |
| 配对与meta复用 | 已接受投影hash及当前meta身份匹配，GUID及源输入归属正确 | source/meta不是同一原子事务，不能伪称同时刻原子快照；后续变化仍由既有协议处理 |

Provider继续负责解析/语义/Fact序号及终态；读取组件不生成虚构的Provider成功。
候选层继续负责全局身份唯一、必需覆盖、图/目录/源变化边界和发布，不能只凭一个FileSeal准入全候选。

### 读取组件与上层的交接

拟定：上层交付准确输入与预期条件，读取组件开源会话、维持meta身份及完成出口检查，
产出已有completion/seal与meta配对结果；上层核对结果和期望的关系。
如一个检查已由该组件在同一声明边界完成，上层不再为确认相同事实重新I/O；
若上层需要的是更晚时点事实，则仍是新的观察，不能用旧结果替代。
入口/出口检查的责任由明确调用完成，不靠时间戳“足够接近”或只增加一个Completed布尔量。

Manifest采集及Provider读取仍分两个会话；不跨整个准备阶段持有全部文件handle，
不复制正文至临时存储，也不要求为了减少打开而缓存全部前缀。

### 新确认的具体观察点：Provider路径解析

IndexWorkerSourceResolver.Resolve（IndexWorkerRuntime.cs:2734）当前分别对source和meta调用
RequireNoReparsePoints。其祖先步进从project root开始，使用File.Exists/Directory.Exists/GetAttributes；
source/meta祖先重合。相对地，Manifest的ObservePresence已经共用source/meta祖先遍历。
这提供一个范围明确的对照对象：能否将Provider入口的配对路径检查统一一次祖先观察、分别检查叶子，
并保留当前路径范围、缺失/权限/链接及文件替换行为。

这不是已接受的删除方案：两次遍历发生在顺序时点，合并会改变观察窗口；
项目根与物理资源根的覆盖范围也不能混用。需先比较现有入口契约与有意调整的观察边界，
核对正常路径的实际调用量与成本，再决定是否值得一个局部切片。不能仅按祖先重合就去掉第二次检查。
读取证明字段足够完整也不自动减少这些祖先观察，必须显式定位能替代的调用。

本轮结论：现有单次读取证明已相当完整，潜在变化应是责任集中与消费关系适配，
而非再次新增大套证明类型。没有新实现、测试、运行或性能验收。

## 配对路径检查的差异与候选边界（第四轮）

实际调用位于IndexWorkerProductionRoutes.cs:79：Indexed记录先调用resolver.Resolve，
随后才进入identity-only、deferred或普通等路由。因此这里应称Worker路由入口检查，
不专属于普通YAML Parser，也不能归入Manifest准备耗时。

### 成功路径的源码工作量

设从project root向下、两个叶子之前共有d个正常存在的目录节点；不含project root本身。
当前Provider resolver对source/meta分别遍历：每个正常目录依次调用File.Exists、Directory.Exists、
GetAttributes，每个正常文件叶子调用File.Exists、GetAttributes。
在路径稳定、两叶子均为普通文件的限定下，共6d+4次托管文件系统API调用。
若只共享一次祖先遍历、保留现有每节点检查方式，则为3d+4次。
这是源码分支计数，不是OS系统调用、物理I/O、独占耗时或节省比例；d也不是已测量的项目平均深度。

Manifest正常路径已使用每节点GetAttributes，并共用source/meta祖先遍历。
其祖先范围从physical root以下开始；不能将其调用数量与project root以下的resolver直接等同，
更不能因Manifest先前检查过而跳过Worker当前检查。

### 行为差异

| 场景 | Worker resolver当前行为 | Manifest当前行为 | 设计要求 |
| --- | --- | --- | --- |
| 稳定正常路径 | 两次完整祖先遍历，Exists后GetAttributes | 一次共享祖先遍历，两个独立叶子；正常分支直接GetAttributes | 共享祖先和改用attributes-first是两个不同变化，不捆绑推进 |
| 节点缺失 | Exists均为false时跳过属性检查，继续步进；不在此承担完整输入存在性判定 | 特定属性异常后用Exists兼容判断；均不存在则按缺失处理 | 保留路径检查与后续输入读取/指纹失败的职责关系 |
| 权限/安全错误 | Exists可将错误折为false；若Exists为true后GetAttributes失败则向外传播 | 先捕获声明的属性异常；兼容Exists发现节点则重新抛出原异常，否则按缺失处理 | 调换查询顺序可能改变结果/异常，不能声称完全等价 |
| 重解析点/链接 | Exists发现节点且属性含ReparsePoint则拒绝；Exists均false时跳过 | 属性识别reparse后通过Exists保留兼容门槛；均false则按缺失处理，否则拒绝 | 保留既有链接语义；不在优化中另行扩大为安全规则修复 |
| 观察期间发生变化 | source链检查后再次从根检查meta链；中间存在第二轮祖先观察 | 同一边界内只检查一次共同祖先，之后分别处理叶子 | 合并会减少第二轮观察机会，后续handle/path身份检查不能冒充同样的祖先检查 |

两处错误类型/归属也不同：resolver使用IndexWorkerContractException，
Manifest使用ProjectServiceContractException。不得仅抽取共用helper就默认为契约不变。
两者均非原子目录树快照；当前二次遍历也不保证返回后路径不会变化。

### 当前设计结论

保留一个具体候选：Worker路由入口在一次声明的配对观察中，共享从project root以下开始的祖先遍历，
再分别检查source/meta叶子；每个资源仍独立观察，不引入跨资源祖先缓存，
不缩小根覆盖、不移除Manifest/读取完成边界的检查。
若后续选择验证，先仅讨论共享遍历，保留原每节点判定及异常归属；
attributes-first另作独立假设，避免一次测试混合两类收益与行为变化。

这是一项需要明确接受观察边界调整的局部候选，不是已经证明安全的删除项或必须修复的bug。
源码证据尚不足以确认值得实施：没有这段resolver的代表性独占耗时，
也没有证明它是无旧成果完整重建的关键路径。
历史Manifest collection耗时不能充当它的收益预算。
下一讨论应先确认目标契约：入口是否以一次配对观察为单位，
以及其与实际文件打开之间仍由哪些既有机制承担变化检测；再决定是否准入有限测量。

本轮仅核对IndexWorkerRuntime.cs:2734/:2812、IndexWorkerProductionRoutes.cs:79、
ProductionManifestScanner.Path.cs:145/:280及ValidateFingerprint；只更新本文。
未修改生产/实验源码，未运行测试或诊断，未访问ZT或启动Unity，TASK-165继续停止。

## 单次配对观察的职责契约（第五轮，2026-10-26讨论稿）

继续只读核对普通YAML、有效Manifest meta投影路径。第四轮候选不是原行为的无条件等价替换。
此处提出目标契约，尚未准入实现或测量。

### 入口至完成的责任

| 边界 | 责任拥有者及既有行为 | 不能替代的责任 |
| --- | --- | --- |
| 路由输入绑定 | resolver校验root绑定和路径包含关系，检查从project root以下到source/meta的reparse链 | 只给出该次路径观察；不保证返回后祖先不变 |
| 打开前 | PrepareYamlRouteAsync核对source/meta的Manifest长度及LastWriteTime | 指纹不代表祖先无链接，也不是强文件ID |
| meta投影使用 | 打开meta lease，Validate handle/path，与投影StrongIdentitySha256比较 | 保证投影对应当前接受的meta身份；不重新扫描祖先链 |
| source打开 | LockedSourceTextSession.Open核对内容handle与另开当前path的强身份及预期长度 | 确认实际读取对象；不重新扫描祖先链 |
| 内容消费及完成 | 同一流解析/hash；Complete核对入口/出口handle/path、完整长度；meta再次Validate及配对指纹复核 | 既定观察模型下的读取稳定性；不保证所有瞬态变化必然被捕获或文件树原子一致 |

resolver返回后，普通路径先经过输入容量检查、指纹检查及meta投影验证，再打开source；
不能把入口观察描述成与source打开同时发生。没有投影时还会await meta读取，
该回退不在本轮普通投影路径候选的等价论证之内。

WindowsFileIdentity.CapturePath通过普通FileStream打开当前名称，再读取目标文件身份。
FileSignature保留文件ID/卷ID/长度/时间/删除状态，不携带每个祖先的ReparsePoint属性。
因此，即使路径重新绑定后恰好指向同一目标对象，强身份一致也不能推出祖先无链接。
这只是能力边界说明，不是本轮发现了实际外部修改或新增发布blocker。

### 提议接受的观察模型

1. 每个资源的路由入口承担一次配对路径观察：按现有project root覆盖，
   检查共同祖先一次，再分别检查source/meta叶子；该过程仍是顺序查询，不称原子快照。
2. 明确接受减少第二轮祖先观察机会；不能声称所有并发路径变化场景与旧实现完全等价。
   若必须保留旧实现可检测到的每一个第二轮变化，则此共享遍历候选不满足要求，应停止。
3. 文件打开和读取完成仍承担现有强身份、长度/hash、meta投影及配对检查。
   这些检查不被入口观察替代，也不被用来证明持续无reparse。
4. 不引入跨资源缓存、目录监控、长持有目录handle或新的路径安全框架。
   如需求改为“打开时及整个读取期间始终禁止祖先重定向”，应单独设计，
   当前源码和这个局部优化均未提供该承诺。

### 继续投入的判断

该候选减少的对象具体，但尚未证明值得实现。先明确是否接受上述观察模型，
再设计有限成本归因；初步归因应将resolver耗时与后续指纹/meta lease/source打开分开，
保留每资源共同祖先数量和实际分支计数，避免将并行累计时间当成可省墙钟。
resolver位于各路由BeginRoute之前，不能直接用现有route局部计时证明它的成本。
如果其代表性成本不足以影响无旧成果完整重建目标，就保留现状并停止这一局部方向。

源码依据：IndexWorkerProductionRoutes.cs:79/:199附近，IndexWorkerRuntime.cs:1255/:1901，
LockedSourceTextSession.cs:116/:277，StableFileReader.cs:984，WindowsFileIdentity.cs:13/:30。
本轮只更新分析文档；未修改源码、运行测试/测量、访问ZT或启动Unity，未派发子agent。

## 成本归因方案入口（2026-10-26）

用户同意先测当前实现、再决定是否优化。具体讨论稿见
worker-input-preparation-attribution-draft-20261026.md：仅生成输入，区分resolver、
Manifest指纹、meta身份及source打开；不实现共享遍历版本，不重跑旧Parser性能比较。
该稿是待冻结的执行方案，不授权源码/Harness修改、测试或子agent启动。

## 配对路径局部设计入口（2026-10-26）

TASK-166执行/复审结束，结果见worker-input-preparation-attribution-results-20261026.md；
Functional PASS、Evidence WARNING/预算合规INCONCLUSIVE，仅作探索资料。
用户同意继续讨论局部共享祖先方案；具体顺序、保留谓词及观察差异见
worker-paired-path-observation-design-20261026.md。
本轮不准入源码修改、子agent或测试，也不沿用TASK-166执行次数/预算启动新比较。
