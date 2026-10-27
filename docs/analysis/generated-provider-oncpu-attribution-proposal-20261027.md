# Provider core：生成输入的on-CPU归因切片提案

日期：2026-10-27。状态：用户已同意设计并批准本会话Coder及稳定后只读Verifier，准备已启动。固定检查与预算以`docs/tasks/TASK-175-generated-provider-oncpu-attribution.md`执行卡为准；真实采样尚未准入。

## 基线与这次新增能力

TASK-170的Provider core累计elapsed1705.740秒不是函数CPU，不能与并行墙钟相加。TASK-171原EventPipe结果主要是线程驻留，完整事件fingerprint与逐Fact JSON摘要还增加诊断工作，不能直接作为生产基线。

TASK-174-d已完成一次自有helper的Windows on-CPU采样，Functional、CPU signal和已知方法窗口映射PASS，独立复核无新增finding；转换元数据及目标整trace未解析地址保留Evidence WARNING。其通过仅证明已知hot方法，尚不证明Provider/YamlDotNet方法能恢复。旧证据不重写、不补解码。

## 唯一问题与最小输入

首先验证同一工具链能否恢复当前Provider/YamlDotNet的实际方法，并给出值密集、零引用生成Animation输入的主要成本层；不是Parser优化、并发比较或整工程性能验收。

建议只用既有CapabilityFixture生成器（12000个数值关键帧）产生的同一UTF8输入。TASK-171记录它为1176116字节、312020 events、240004 Scalars、0 facts；这些旧数字仅是待核对的生成预期，新准备须冻结生成器源码、实际字节/hash及语义结果，不读ZT或TASK-153 raw副本。

不加入新的引用密集或真实资源测量矩阵。Material/引用等作为窗口外语义控制保留，避免一次扩大为多资源基准。

## 组件职责与编译边界

本次细化选择两个隔离构建图，而不是在同一测试版Provider上切换开关：

| 组件 | 职责 | 是否进入CPU窗口 |
| --- | --- | --- |
| 生成器与语义对照器 | 固定输入、预期与完整输出比较 | 否 |
| 高诊断语义host | 使用测试宏及完整fingerprint提供对照，保留原有诊断能力 | 否 |
| 最小测量host | 调用无测试宏的Provider，管理同步批次与有界sink | 是，仅固定批次 |
| 生产形态Provider与YamlDotNet | 正常解码、扫描、解析、校验、投影及批次生命周期 | 是 |
| WPR控制器与本地reader | 身份绑定、录制闭合、解码、互斥leaf归类 | 目标窗口外执行控制与解码 |

源码中的`RESDB_PROVIDER_VALIDATION_HARNESS`会加入逐事件AsyncLocal观察钩子；将其值置空仍不能消除查询。因此测量图显式禁用该宏及`ResDBValidationHarness`，高诊断图在独立输出目录启用；禁止共用obj/bin或运行中替换DLL。

Provider已经通过`InternalsVisibleTo`允许`UnityResDB.UnityYamlProvider.Harness`访问内部入口。建议在本切片自有目录建立最小host，复用这一既有程序集友元名，直接ProjectReference生产Provider项目；不修改生产可见性、不加载原有大型Harness作为测量包装。这个独立host不是原Harness程序，路径/apphost/PID与输出目录必须区分。WPR进程名过滤器按实际apphost冻结，最终仍用PID、创建时间与TID裁剪，不能仅靠可执行文件名归属。

准备证据须记录两图的编译参数、Provider源码快照、实际加载模块路径、MVID与SHA-256、YamlDotNet版本以及运行时/优化配置；测量图还须检查测试专属观察字段不存在。二进制身份不符合预期则停止，不退回开启测试宏的路径。不宣称与已安装ZT包字节相同；这是当前冻结源码的生产编译形态。

## 分开语义证据与CPU测量

语义准备复用六组固定生成控制：Material重复data与值属性、值密集Animation、有引用、无引用、普通重复键拒绝、预取消拒绝。每组高诊断语义路径与新低诊断路径各一次，共12次调用；比较完整有序Fact/Diagnostic内容、错误与终态、必要输入消费与承诺。仅高诊断路径有完整事件fingerprint/summary，不能要求低诊断路径返回同一诊断字段，也不能因此略过引用或重复键校验。负控必须先声明为预期拒绝。

这里的新低诊断路径就是测量图中的生产Provider；窗口外允许sink记录完整输出。六组的身份参数、批次上限及输入字节相同，逐项比较生命周期、每批Fact顺序与内容、Diagnostic、错误及终态字段；只对预先列出的诊断专属summary/fingerprint字段做差异豁免。语义预期不只来自旧包装，两图都必须满足固定成功/拒绝预期。六组对照通过是有限回归证据，不宣称覆盖全部Unity YAML。

实际测量建议固定一个warmup调用（窗口外）和一个16次顺序Provider调用的批次（窗口内），共17次；加上语义对照合计29次Provider调用。输入只生成一次，字节及StreamReader准备在窗口外；每次调用拥有独立流/状态，窗口内按Worker入口正常创建Provider，执行正常解析/验证/投影/FactBatch流程。批次上限采用当前ProductionExecutionProfile的512 facts／512 KiB，并在实施卡和receipt冻结，不沿用旧包装的256／1000000。没有time-adaptive循环、追加轮数或按结果选输入；批次超出停止请求时限时失败，不缩小批次后重跑。一次warmup不保证全部tiered JIT已结束，窗口内真实JIT成本仍需如实列出。

测量路径直接调用当前UnityYamlReferenceProvider默认入口；FullDiagnosticFingerprint关闭、retainDocumentSummaries=false、不创建UnityYamlProviderDiagnostics。当前Worker普通路径在DiagnosticRouteWork为空时同样不创建该计数器。不能仅给旧AnimationSampleDiagnostic.RunProvider传full=false就称生产默认形态：该旧包装还创建诊断计数器、Digest及逐Fact JSON工作。

无测试宏的测量图不存在FullDiagnosticFingerprint开关字段；“关闭”指生产编译中排除，而不是每次调用写AsyncLocal。resourceProfile保持Execute默认Default，不能暗中切入另一种Animation策略。

测量sink只保留有界的必要批次/Fact数、诊断数及终态/预期检查，不逐事件Stopwatch、不逐Fact JSON/SHA、不保留事件列表。此生成输入预期0 facts，拒绝意外Fact/错误/不完整终态；结果JSON、哈希及报告放在整个批次结束后写。语义控制用的完整内容记录不进入CPU窗口。

Provider自身的正常扫描、Scalar/Token、校验、投影、批次字节计量不能关闭。diagnostic sink的有限成本必须标为Harness工作。保持优化、GC、调度与当前Parser模式，不为恢复方法增加生产NoInlining或强制GC。

生成输入在内存中，首轮不含磁盘读取、资源清单/路径准备、Bridge/Queue/Writer或发布。使用与生产相同的严格UTF8、BOM检测及reader buffer设置，Reader构造在窗口外，实际UTF8解码在窗口内；禁止预解码为StringReader。生产OpenReaderAfterPrefix会重放已捕获prefix再读取带hash的锁定源流；本次内存流不含该文件锁、hash及重放流成本，因此UTF8/envelope路径接近，但整个输入层并不等价。

真实Worker在BeginProviderCore内执行Provider.Execute，其Accept同步回调会转入Bridge；本次将回调换为有界sink，刻意隔离其下游成本。报告名称应是“生成输入的Provider解析与语义处理CPU归因”，不得把批次elapsed或类别比例直接替换TASK-170的Provider core累计elapsed，也不能据此排除生产流读取、Bridge等待或普通文件并发的影响。

## 窗口、线程与CPU口径

单自有child固定同一同步native TID执行整个批次，PID/创建时间/RunId/nonce/输入hash/二进制身份与QPC边界绑定。批次开始/结束各一个marker，必要调用计数在内存中保存；输入生成、JIT warmup、握手、rundown/merge、解码和JSON各在窗口外。

记录批次wall、目标线程CPU、进程CPU、GC次数及进程分配增量（边界读取，不开启allocation tick）；进程CPU包含GC/JIT等其他线程，不能冒充Parser线程CPU。GC次数与分配增量不能转成GC耗时或函数分配。

主要报告目标TID、半开QPC窗口内的on-CPU样本；同窗口其他目标进程线程样本另列，不能把GC/后台线程样本静默丢弃后宣称全部进程CPU已解释。跨线程inclusive不混为单一Parser self CPU。

## 方法身份与分类

复用已验证的ETL→ETLX本地链路，但不直接复用helper-only reader的CpuHotLoop识别规则。新reader绑定本轮Provider、YamlDotNet、Harness与runtime模块真实路径及冻结二进制身份，不接受ManagedModule占位或仅类型前缀识别。

优先保存精确leaf方法排名；类别表以冻结源码/类型边界为依据，建议：

1. UTF8/reader/envelope；
2. YAML扫描、Token与Scalar文本；
3. YAML Parser及事件/Scalar构造；
4. Unity结构、重复键、Material/Animation语义与validation frame；
5. 引用投影、归一化、字段路径及Fact/batch；
6. Harness/sink/marker；
7. 已识别runtime/framework/native模块；
8. 方法已解析但未分类、方法未解析、栈缺失/截断（分开字段）。

分类必须互斥，分母是本线程本窗口全部CPU样本。无法恢复的leaf保留未知；即使caller属于扫描/校验，也不能把leaf成本分配给该类别。caller/inclusive上下文另表，可重叠、不求和、不当作self CPU。没有真实方法名的coreclr/native模块只能标module已知而方法未知，不直接称GC/JIT热点。

建议在执行卡冻结粗归因准入：主窗口至少500个CPU样本、无记录丢失且必要身份/marker/rundown完整；否则只报告观察结果，Attribution INCONCLUSIVE。500是本提案的工程下限，不是统计精度保证。必须同时报告leaf分类覆盖、unknown及主要类别样本数；低覆盖/少量样本不能做细粒度排序，不能靠扩大分类匹配消除未知。具体分类表与判定字段在第一次runner前冻结，不按采集结果修改。

补充分层判定建议：身份/语义/生命周期各自判定Functional；Provider及YamlDotNet真实方法恢复单独判定Mapping；粗归因再要求全部窗口样本中精确leaf类别覆盖≥90%，其余样本完整保留。若要称某层为首要成本，还要求其样本数大于任一其他类别加全部未归类样本，表示未知项不足以反转本次观察排名；这不是统计置信区间。未达条件只输出排名观察与限制，不因reader成功或只识别caller而称归因PASS。

转换警告、整trace未解析地址、主窗口未知样本保持不同范围/分母，不互相换算；Evidence WARNING与归因结论并列。

## 工具、生命周期与预算提案

复用TASK-174已复审的单调预算/命名会话闭合编排，适配新apphost过滤器与批次marker；不修改旧封存工具。一个child、一个命名WPR实例、单ETL、一次本地解码，不新增安装/符号服务/CSwitch/分配tick。

总runner建议仍600秒：start/批次至发出停止请求30秒，stop/rundown/merge独立120秒，退出/一次decode120秒，普通流程不越过540秒，最后60秒有界闭合。30秒不是会话硬关闭承诺。预授权清理仍仅在成功start、归属完整、status确认本实例活跃时一次命名cancel；未知归属不猜测清理。不停止外部会话/进程。

准备建议为新独立切片累计1200秒、唯一guarded准备；这不是继承TASK-174未用预算或旧采集授权。仅准备源码/生成检查/独立构建，不启动真实ETW；首次必要失败停止，保留原始证据，由用户决定限定继续。

工程复用应包括真实adapter聚合与可控命令替身、到期稍过边界、原始结果先保存、未知归属拒绝等既有紧邻机制；不能仅跑字符串顺序断言。新reader新增精确module/type负控、leaf/caller/unknown分区、线程/窗口/输入/二进制漂移拒绝、样本不足/loss降级，具体固定检查矩阵在实施卡冻结。

## 待对齐后才执行

先确定本提案的单生成输入、16调用批次、低诊断默认入口及粗归因目标，再写实施卡并准入本会话Coder→稳定快照→只读Verifier。准备复核通过后，真实管理员采集及系统kernel范围另行批准。

当前没有新子agent、源码实现、构建、输入生成、Provider调用、WPR、ETL解码、ZT/raw访问、Unity/Service/MCP或Full Rebuild。即使生成归因成功，真实资源副本与普通文件并发策略仍是后续独立决策，不能外推工程收益。

## 结果如何影响下一步

若主要成本清楚落在Scanner/Scalar、Parser事件构造或Unity校验某层，先据精确方法讨论一个最小优化假设及语义风险，再决定是否需要真实样本代表性验证；本切片不同时实现优化。若主要是runtime/native、其他线程CPU或未知方法，则记录可解释范围，重新讨论缺失的证据，不自动下载符号、补采或扩大矩阵。若映射与粗归因通过但没有明显单一主导层，同样允许结论为“成本分散”，不为获得热点而改变分类。

普通资源并发参数仍保持冻结，且与大文件内部range并行分开。生成批次成功既不是冷Full Rebuild完成证据，也不是1200秒阶段目标或600秒最终目标的达标证明。
