# TASK-175：生成输入的Provider解析与语义处理CPU归因

日期：2026-10-27。状态：attempt-c有限语义准备、attempt-f当前20项直接控制通过；用户随后批准唯一真实运行，但ready阶段因实际运行根缺input-plan.json首失败停止，Provider预热与WPR start未开始。首次失败与闭合复核完成，真实归因未完成，等待用户决定F175-CAPTURE-F-1。历史证据准入遵循`docs/analysis/historical-evidence-admissibility-and-convergence-policy-20261027.md`，不采用prior-control导入链。运行结果见`docs/tasks/TASK-175-single-provider-cpu-capture-f.md`。

设计依据：`docs/analysis/generated-provider-oncpu-attribution-proposal-20261027.md`。本卡冻结首轮范围；不改写TASK-170/171/173/174证据或复用其剩余预算、运行授权。

## 唯一问题与准入边界

判断生产编译形态的Provider/YamlDotNet方法能否通过既有本地ETW工具链恢复，并识别一个值密集、零引用生成Animation的CPU成本层。先准备，再稳定复核，最后另行准入一次真实管理员运行。

不是优化实现、A/B性能比较、真实资源代表性验证或冷Full Rebuild。普通资源文件级并发与大文件内部range并行分别冻结，均不调整。完整冷Full Rebuild阶段目标1200秒、最终目标600秒；本卡runner的600秒是诊断预算，不能混用。

本轮准备允许：自有诊断源码/项目/脚本，独立构建，固定人工fixture检查，六组生成语义对照12次Provider调用。禁止真实WPR命令/提权、17次采样负载预跑、ETL/ETLX解码；禁止读取ZT或任何raw资源样本、启动Unity/Service/MCP、Full Rebuild、修改生产源码/默认参数/Parser语义、下载安装/在线符号、commit/push/cleanup、终止外部进程。所有新文件、temp/cache/bin/obj限仓库内。

## 身份、输出与固定预算

新根：`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-a/`。准备RunId：`task175-preparation-a`；未来运行RunId：`task175-provider-a`，命名实例：`UnityResDB-task175-provider-a`，runtime输出：`runtime-attempt-a/`。nonce在准备时生成并冻结。路径由已存在repo-root解析，冻结为绝对路径；未来输出目录存在即拒绝再次执行，不复用旧文件。

允许读取明确的当前Provider/StableReader项目与配置、生成器源码，以及TASK-174 attempt-d已稳定的编排/adapter/reader/profile/helper参考源码和行政证据。仅复制所需源码，不复制旧workspace/bin/obj/cache，不扫描历史样本目录。所有复制来源和改动列入manifest；旧文件只读。

准备是新独立预算：唯一guarded准备调用累计≤1200秒，包含必要构建、固定检查与12次语义调用。源码编写及行政封存另行记录实际墙钟，不计作运行证据。子命令共享父单调deadline，UseSharedCompilation=false；使用已有工具与离线依赖，不下载缺失包。冻结结构化命令后直接执行该对象，不手写另一条executable路径。

首次必要构建/检查/语义对照失败立即停止，后项NOT_RUN；保存原始异常、命令、stdout/stderr、receipt及ledger。不自动修复/重试/改RunId/扩矩阵。范围或计数冲突在运行前报告，不自行取舍。

## 两套构建与语义对照

测量图：最小自有host，程序集名复用已有友元`UnityResDB.UnityYamlProvider.Harness`，直接ProjectReference当前Provider项目；显式`ResDBValidationHarness=false`，不定义`RESDB_PROVIDER_VALIDATION_HARNESS`。不链接原大型Harness包装、不修改生产InternalsVisibleTo。不使用反射调用生产入口；反射只用于检查测试专属字段缺失及记录模块身份。

高诊断对照图：隔离host/输出与obj目录，Provider启用原测试宏、完整fingerprint及诊断计数。复用既有六组生成fixture内容和生成器，不复用TASK-171测量包装。所有新输出在本根，两个同名友元host不得混装或运行时替换DLL。

记录源码hash、SDK/runtime、两图编译参数、实际加载Provider/YamlDotNet/StableReader模块路径、MVID与SHA-256。测量图中测试专属观察字段必须不存在；Provider版本不符即停止，不退回测试图采样。这里只是当前源码的生产编译形态，不声明与ZT已安装包字节一致。

两图固定同样的attempt/path/GUID、输入UTF8字节、512 facts／512 KiB批次上限、默认resourceProfile；高图只打开预先声明的诊断能力。各fixture高/低各一次，共六对、12次调用：

| ID | 生成场景 | 固定预期 |
| --- | --- | --- |
| Y01 | Material重复data、m_Colors/m_Floats以及m_Shader引用 | 成功，1 fact；完整保留既定上下文语义 |
| Y02 | CapabilityFixture的12000个数值关键帧Animation | 成功，0 facts；1176116 UTF8 bytes，高诊断312020 events、240004 Scalars |
| Y03 | 单引用MonoBehaviour | 成功，1 fact |
| Y04 | 无引用GameObject | 成功，0 facts |
| Y05 | 普通映射重复value键 | 预期拒绝duplicate_key，0 facts |
| Y06 | 预取消token | 预期拒绝cancelled，0 facts |

窗口外保存完整有序生命周期消息、每批Fact内容/顺序、Diagnostic、错误、终态及正常输入消费承诺后比较。六组预期都独立验证，不能仅以两图相同为正确。差异豁免仅限提前列出的诊断专属SyntaxSummary/fingerprint/诊断counter字段；不豁免事实、错误、取消、批次与发布承诺。旧数字不符视为必要失败，不能采样后更新预期。负控的预期拒绝不属于执行失败。

## 未来唯一测量批次：准备阶段NOT_RUN

仅Y02输入，准备保存实际字节/hash；采样进程重新核对同一生成结果。单child同一同步native TID：窗口外一次warmup，然后窗口内固定顺序16次Provider.Execute，共17次；加准备12次总29次。不动态追加、不缩批次重试。

每次独立MemoryStream/StreamReader与Provider状态。reader严格UTF8、BOM检测、64 KiB buffer，构造与字节/hash核对在窗口外；窗口内正常创建Provider并执行实际解码、envelope、扫描、解析、结构/Unity校验、引用投影与生命周期。没有测试宏、UnityYamlProviderDiagnostics或document summary；正常Provider批次字节计量保留。每调用只用有界sink记录计数/成功终态并拒绝意外Fact/Diagnostic/错误，不逐Fact JSON/SHA、不逐事件Stopwatch、不存事件列表。

边界CPU/GC/分配读数与marker安排须在源码中明确；批次边界各一marker，读数与实际QPC区间分别记录，不能声称边界开销为零。结果JSON、完整序列化、hash及释放reader放在窗口外。预热不保证tiered JIT结束；实际JIT/GC工作如实保留，不强制GC/NoInlining/关闭优化。

内存流不包含生产锁定文件流、prefix重放与源hash成本；sink不包含Worker同步Bridge回调。故不能用本批次wall或比例替换TASK-170 Provider core累计elapsed，也不能排除生产I/O、Bridge或并发影响。

## 方法身份、统计与分层判定

新reader复用本地TraceEvent链路，适配Provider批次marker与模块身份，不复用CpuHotLoop专用识别规则。冻结类别规则文件及实际模块清单，真实采样后不得按结果扩匹配。

以目标PID/创建时间/native TID及半开绝对QPC窗口为主分母；RunId/nonce/输入hash/二进制身份贯穿started、markers、measurement、terminal与reader。保存精确leaf方法排名，分类互斥：UTF8/reader/envelope；Scanner/Token/Scalar文本；Parser/事件构造；Unity结构/上下文校验；引用投影/路径/Fact与batch；Harness/sink/marker；已解析runtime/framework/native方法。已解析未分类、方法未知但模块已知、未知模块、缺栈/截断分别保留，不分摊给caller。

caller/inclusive另表可重叠，不与leaf相加。内联代码不假定必有独立栈帧。其他目标线程窗口样本另列，不能排除后台GC/JIT后声称全部进程CPU已解释。记录批次wall、线程CPU、进程CPU、GC次数和进程分配增量，不能相互替代或推导精确GC耗时。1ms样本权重是统计估计，不能冒称每函数精确CPU毫秒。

- Functional：语义/身份/生命周期及输出闭合分别满足；与归因结论分开。
- Mapping：本轮真实Provider与YamlDotNet模块中的真实方法都恢复，报告leaf与caller的不同证据，不用placeholder或仅类型前缀代替。
- Attribution：必要身份/marker/rundown完整、whole-trace loss=0、目标TID窗口样本≥500、精确leaf分类覆盖≥90%；否则INCONCLUSIVE。500与90%为工程下限，不代表统计精度。
- 若称某层主导，本次该层样本数须大于任何其他类别加全部未归类样本；不能把该条件当统计置信度。无单一主导层允许结论为成本分散。
- 转换告警、整trace未解析地址及窗口未知样本分别列scope/分母，Evidence WARNING不被reader成功掩盖。

## 唯一准备检查矩阵：4＋20＋16＋3，以及六对语义

保留TASK-174-d原4项PS检查（profile XSD、provider/keyword/buffer、所有命名命令instancename置最后、PS语法），仅将apphost/身份/路径替换为本轮冻结值。保留原20项真实共用编排的假时钟/命令替身检查，包括S02越过deadline 7ms、S20真实ready聚合与先存raw；不执行真实WPR。编排与真实入口必须共用实际函数，不能另造测试状态机。

不运行旧CpuHotLoop reader专用9项；本轮替换为以下16项Provider reader人工fixture检查。每项是固定check ID，参数化负控不增加Provider调用或真实trace：

| ID | 固定机制检查 |
| --- | --- |
| R01 | 正确绝对模块路径/hash/MVID及精确类型边界能识别Provider、YamlDotNet方法 |
| R02 | 同文件名错误目录或错误hash/MVID拒绝作为目标模块 |
| R03 | ManagedModule占位、相似namespace/type前缀不得获得真实身份 |
| R04 | leaf、caller-only、方法未知、缺栈分区完整；caller不填补leaf |
| R05 | 已解析未分类、模块已知方法未知、截断分别保留，互斥类别计数守恒 |
| R06 | 半开QPC窗口：start纳入、end排除，窗口外不进入分母 |
| R07 | PID/进程创建时间/native TID漂移拒绝主窗口绑定 |
| R08 | RunId/nonce/输入hash/二进制声明漂移拒绝 |
| R09 | marker缺失/重复/逆序、QPC域或频率不一致拒绝 |
| R10 | Provider或YamlDotNet方法只恢复其一，不得Mapping PASS |
| R11 | 499样本不归因；500样本在其他条件满足时仅达到工程下限 |
| R12 | leaf覆盖低于90%降级；达到90%仍单列全部未知 |
| R13 | loss非零或必要rundown缺失降级，不把reader成功视为归因成功 |
| R14 | 其他目标线程单列，CPU/GC/分配字段不折算为主线程self CPU |
| R15 | 未归类样本足以反转第一名时不称主导，反转不了也不声称统计显著 |
| R16 | conversion warning/whole-trace地址/窗口未知样本保持独立scope与计数 |

三个构建/接线检查：B01两图产物隔离、生产图无测试观察字段及完整加载身份；B02未来host固定一次warmup＋16次、同TID/QPC/sink边界与真实Execute入口一致的静态/元数据检查（不预跑17次）；B03真实入口消费冻结命令/模块/输入清单，独立预算、身份漂移及原始失败保存接线完整。六对语义Y01—Y06最后依次执行，每对高/低各一次并立即核对。

执行次序：必要构建→4项PS→20项编排→16项reader→3项构建接线→六对语义。必要构建本身不计作43项测试之一，单独记录；4+20+16+3=43项、六对语义=12次Provider调用。不得为证明B02另跑采样host，不补跑相邻大套件。

## 未来真实运行的冻结闭合约束：尚未准入

复用TASK-174-d已复审编排，在本轮副本适配：一个命名WPR实例、一个child、单ETL、一次本地decode；profile只改冻结apphost过滤与必要marker，不增加CSwitch/allocation tick、buffer或新provider。总runner≤600秒，普通流程≤540秒，预留60秒闭合；ready/握手≤30秒，start至发出stop请求≤30秒，唯一stop独立≤120秒，exit与一次decode合计≤120秒，均受总deadline截断。

正常顺序ready→start归属完整→go→measurement_end→一次stop→同instance status CLOSED→release→正常退出→一次decode。30秒是停止请求，不是会话关闭。stop客户端退出不等于会话关闭。

真实采样需额外CaptureAuthorized，有限清理需额外CleanupAuthorized。失败保留FAILED，不重试stop/补采/补解码；只有成功start、完整自有回执且status确认本instance活跃时，才按授权最多一次命名cancel再status，未知归属/状态不猜测操作。清理status/cancel/status/目标输出退出上限10/30/10/10秒，并受剩余总预算限制；不得默认或外部stop/cancel/kill。

kernel会包含其他进程活动元数据；仅分析自有目标，ETL本地、不上传、不访问在线符号。沿用本地输出上限ETL≤64 MiB、总runtime输出≤256 MiB；不能以无限解析/输出换覆盖。管理员入口未授权时不触发UAC。

## 稳定交付、复核与后续决定

Coder交付：源副本及差异、两图项目与离线命令/模块清单、固定分类规则、43项结果及六对完整语义证据、预算/SDK与命令ledger、失败原文、客户端join/输出关闭、前后保护清单、稳定snapshot与报告。准备结果中的warmup/16次批次/采样/解码/性能全部标NOT_RUN。源码与证据停止写入后才交Verifier。

保护当前生产源码、明确读取的历史行政输入/工具与旧证据；记录实际保护层级，不把少量顶层seal核对称为递归核对所有旧文件。不得修改用户dirty状态。新snapshot冻结具体源码/生成器/构建产物/分类和命令；真实运行前须核对这些身份。

本会话一名Coder稳定后，由一名只读Verifier集中复核冻结范围、生产形态/语义对照、真实归因分母与身份、生命周期及声明证据。不构建、不采样、不追加工作；Findings一次返回用户决定。复审只处理原finding与紧邻回归，关闭并通过约定检查后停止，不扩成全面审计。

准备与复核通过后先汇报，再申请单次真实管理员采样及本轮有限清理。未来只有归因可信且热点明确，才讨论一个最小优化假设及是否值得真实资源验证；无热点/低覆盖/成本分散也都是允许结论，不自动扩大测试或调整并发。
