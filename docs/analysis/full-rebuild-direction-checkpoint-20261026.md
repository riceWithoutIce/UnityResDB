# Full Rebuild方向检查点

2026-10-26。仅整理既有证据与构建配置，不启动测试/子agent，不修改源码或结束外部进程。
本文保留早先只读检查点；TASK-167随后获批执行attempt-b/c并分别停止，当前再次暂停。
下文恢复配置与原始证据缺口属于早先观察，不替代attempt-b/c各自封存结果。

## 主目标与现状

目标（2026-10-26用户调整）：没有旧成果的完整重建，从本次原始资源输入形成有效候选并完成发布，代表项目目标<=1200秒（20分钟）。
当前没有达到该完整目标的代表项目证据；历史部分进度、生成数据、局部性能不能替代。
本次没有形成新提交/交付包/生产切换；当前dirty源码、历史构建和ZT安装版本分别对待。

## 最新目标调整与设计口径

用户明确将当前完整重建性能目标由600秒放宽到1200秒，避免600秒门槛阻碍正常设计。
随后明确：1200秒是当前阶段验收目标，600秒保留为最终优化目标；两者均指无旧成果的完整重建并完成发布。
600秒不再作为当前方案的设计准入或验收硬门槛；不要求每个设计提案预先证明能达到600秒。
优先形成职责清楚、正确且能完整运行的方案，再以代表项目端到端墙钟评估1200秒目标。
性能目标不是日常开发/静态核对的工作时限，也不自动变成所有独立诊断runner的统一超时。
历史运行按当时目标、范围和停止规则保留，不因新目标追认为通过。
TASK-167仍暂停；本次只更新设计目标，未修改源码、runner超时或历史封存记录。

## 方向分层

| 层次 | 当前处理 |
| --- | --- |
| 生产基线 | 保留现有读取、Parser/Provider、Bridge、Writer及发布契约；未经新验证不宣称全部已优化充分 |
| Unity上下文正确性 | 保留Material上下文重复data及数值集合语义；Animation候选策略与生产Default分开，不能把测试策略称为默认已启用 |
| 大范围替代方向 | TASK-163重叠和TASK-164存储布局未取得继续信号，停止推进；不解读为所有重叠或存储设计均无效 |
| 旧成果/身份索引 | TASK-165停止；跨作业跳过解析不作为无旧成果完整重建的主要解法 |
| 具体待验证候选 | TASK-166显示路径检查的局部成本信号；TASK-167共享祖先A/B尚未执行，延期保留 |

TASK-166 Functional PASS/Evidence WARNING，预算合规INCONCLUSIVE；保留为探索资料。
它测的是resolver和准备，不包含完整YAML解析，不能据R>P推断R大于Parser或是全项目主要瓶颈。
TASK-167未形成可接受的功能/语义/性能结论，当前既未证实也未否定共享遍历收益。
attempt-b虽完成双图构建，但此前已违反首失败停止；attempt-c停于静态准入，均未进入A/B测量。

## 恢复测试前的配置事实

TASK-167首失败记录称直接dotnet build --no-restore发生CS2012，
目标落入FixtureProject/Library/ResDB/poc/stable-reader-v1/...；runner调用0次。
此文件锁是该次构建的失败原因，PID51492仅为当时记录，不声明当前进程状态。
build-failure.json命令只有省略文本，缺完整参数/日志，不能据此重建精确调用或断言唯一根因。

只读配置核对：stable-reader-poc/Directory.Build.props默认由FixtureProject/Library/ResDB
推导StableReaderArtifactsRoot；显式属性/环境可覆盖。
project-service-poc/scripts/ProjectService.Common.ps1中
Get-ProjectServiceValidationGraphProperties为Harness/Production分别传入本次隔离的
ProjectService/StableReader/Aggregator/Provider等ArtifactsRoot，runner实际消费该图属性。
Run-Contract-Tests.ps1的Harness/Production构建还显式使用UseSharedCompilation=false。
两条构建均使用--disable-build-servers、--no-incremental及单MSBuild节点；
这些是现有入口配置，不是本轮新增的构建修复，也不是执行通过证据。

因此，“先清共享VBCSCompiler锁才可恢复”不是已证明的唯一方案。
更准确的前置条件是核对失败构建为何使用默认路径，以及如何沿既有受保护入口隔离构建图。
这一点不授权新的构建、清理、kill、修改共用设施或TASK-167续跑。
也不据配置源码保证隔离入口实际可运行，未执行即不标通过。

## 本轮源码观察与证据缺口

本轮五文件SHA-256及Git HEAD记录于
`.codex-artifacts/task167-paired-path-observation/current-source-observation-20261026T0343120128239Z.json`。
范围是Runtime、Program、runner及两个新增PairedPathObservation helper。
该记录只绑定2026-10-26T03:43:12Z观察时的当前文件；
不能追认为失败构建当时的快照，也不代表源码已构建、审核或验收通过。
既有dirty状态及其他任务改动保持原样，没有回滚或清理。

TASK-167目录没有首失败的完整原始构建命令/输出、Coder稳定交付报告、
失败时五文件快照及最终预算闭合记录；runner调用为0。
initial-hashes仅绑定三个文件的编辑前版本，不能补齐失败时五文件身份。
resume-clock含暂停前估算时间，不能用文件mtime推导精确剩余预算。

因此，未来恢复应明确绑定：新RunId、实际源码/输入身份、完整可复现调用、
隔离输出根、构建日志及计时起止与预算口径。
新尝试的预算需要明确决定，不能宣称已证明原预算仍足够，
也不能因当前只读整理自动重置原预算。
原始失败证据保留；当前未启动Coder或Verifier，未构建、运行runner或检查/处置历史PID。

## 建议顺序

1. 当前只整理可接受的源码/构建/输入身份与已有隔离入口。优先补清恢复测试的条件，
   不把“清锁”设为必须先做的外部进程操作，不扩成新的构建系统重构。
2. 用户以后若选择恢复TASK-167，再单独冻结新尝试的范围、可用预算和可复现调用；
   原72测量/24预热及共同后验校验不自动改变。首失败历史保留。
3. 只有局部A/B有功能与净收益证据，才讨论生产适配；适配通过后再考虑代表项目的有界实测。
   任一步无继续信号即可保留当前实现，不继续叠加新的局部实验。

正式判断仍围绕端到端结果：启动准备成本、解析供给/并发利用、读取/解析/下游工作和收尾发布。
现有证据不足以填完整墙钟占比；不把累计并行时间加总成100%，不外推剩余完成时间。
本检查点不是新的开发/测试任务，也不建立无期限持续调研授权。

## 2026-10-26 只读数据汇总与 prefix 切片决策

本节记录对 TASK-150 真实 ZT 部分运行诊断的补充核对。该轮在 600 秒预算到期时取消，
完成 61,760 / 133,989 条记录，未进入候选验证和发布；以下数据不能代表完整重建验收。

| 观察项 | 已记录值 | 解释边界 |
| --- | ---: | --- |
| Candidate build inclusive | 538.534 s | 含嵌套阶段，不能再与累计 Provider/Writer 时间相加 |
| Manifest preparation | 121.616 s | collection/classification 113.279 s，不能全部归为 Parser |
| 普通 YAML Provider core | 598.849 s 累计 | 55,018 个资源的并行累计时间，不是墙钟 |
| 普通 YAML route inclusive | 713.002 s 累计 | 本轮部分完成数据 |
| Bridge publication / synchronous wait | 55.370 / 51.686 s 累计 | 含同步恢复/排队语义，不能相加 |
| Writer | 104.836 s 累计 | 280,817 operations、8,782 batches |
| Queue wait | 100.191 s 累计 | 14,632 次等待；确实发生背压，但不证明 Writer 是唯一瓶颈 |
| Queue high-water | 16 messages | 达到配置容量，和等待证据一起说明有供需失衡 |
| Transaction / Commit | 0.917 / 13.016 s 累计 | 暂不支持优先拆分 SQLite Writer |
| 发布 | 未发布 | 不能把未进入的 validation/publication 记为零成本 |

当前关键路径判断为：Manifest preparation 和普通 YAML Parser/Provider 是主要供给侧工作源；
Writer 背压是真实现象，但更像供给节奏失衡的结果。现有批次已接近 32 operation 上限，
单纯扩大队列、增加 SQLite Writer 并发或重写提交缺少证据支持。

### prefix 快速拒绝切片

已核对当前能力矩阵：只有 `.unity` 处于 V4 `candidate` 状态；`.prefab` 为
`reserved_disabled`，`.mat`、`.asset`、`.anim`、`.controller` 为 `disabled`。
真实 ZT 本轮 `ordinary_yaml=55,018`、`large_yaml_v4=0`，但封存诊断没有按 admission reason
记录 prefix 次数，因此无法计算该切片的实际净收益。

候选做法是先依据扩展名、mode/profile、强身份和 256 MiB 长度阈值作无 prefix 快速拒绝，
只有可能进入 V4 的 `.unity` 大文件才读取最多 4 KiB prefix。该做法只可能减少小额 prefix
缓冲、分类和内存复制成本，不减少正文磁盘读取，也不改变 source handle、Parser 或完成校验。

决策：**记录为可行但低优先级，暂不实施。** 只有后续诊断显示 prefix probe 大量发生且其
独占 CPU/内存成本可见，才重新准入该局部切片。当前优先级保持为：

1. 继续核对 Manifest preparation 在同一观察边界内的可合并调用；
2. 拆分普通 YAML 每资源固定成本与内容相关 Parser/Provider 成本；
3. 仅在确认同步等待压缩有效并行度后再调整 Bridge 节奏；
4. 维持单 Writer、现有批处理和发布契约。

Material 的 `m_Colors`、`m_Floats`、`m_Ints` 上下文值语义和重复 `data:` 处理继续保留；
它们减少的是引用投影工作，不会消除 YAML 扫描、Scalar 创建或大部分 Provider 成本。

### Manifest preparation 同边界复核结果

源码和既有 focused contract 表明，最明显的同边界重复已经被当前实现处理：

- `ObservePresence` 对 source 与 `.meta` 共用祖先遍历，再分别检查两个叶子；
- 正常路径每个边界只使用属性观察，兼容性的 `File.Exists` / `Directory.Exists` 回退只在缺失、权限或重解析分支触发；
- `ManifestObservationReuseContractTests` 明确验证正常三边界为 9 次属性查询，而旧谓词模拟为 27 次调用；
- preparation attribution 明确验证每个资源有 2 次 inventory identity validation、3 次 presence/reparse 边界，以及各 1 次 meta acquisition、meta projection 和 source prefix classification。

因此，当前看到的三次 presence 和两次 inventory identity validation 不是同一边界内的重复，而是分别承担 Inventory 前后、读取开始和读取后稳定性责任。`CapturePath` 还会打开路径并读取强文件身份；它不能由一次普通属性查询替代。

剩余可疑点是 `ReadMeta` 内的路径 fingerprint、强身份 lease 和完成后的最终 fingerprint，以及 source prefix 前后的 fingerprint。它们分别覆盖路径当前指向、打开 handle 身份和读取期间变化，现有证据不足以证明可以合并。尤其不能用较早的 Inventory 或 Manifest 结果替代更晚的读取边界。

结论：**Manifest preparation 的“同一边界内重复观察”暂未发现新的安全低风险切片；该优先级进入观察结论，不继续扩展。** 后续重点转到普通 YAML 每资源固定成本和 Parser/Provider 内容相关成本。若未来要验证 preparation，只应针对有明确字段等价关系的单个调用对，先证明行为等价，再测量独占收益。

### 普通 YAML 每资源成本复核

TASK-150 的启动诊断还保留了普通 YAML 路由的累计工作计数。已完成的 55,016 个普通 YAML 资源累计约 4.084 GiB source、487.70M Parser events、397.77M Scalars、480.48M projected events、7.22M suppressed events、6.56M reference-candidate fields 和 1.18M Provider facts。换算为平均值约为：

- 77.8 KiB source、8,865 Parser events、7,230 Scalars、8,734 projected events、131 suppressed events、119 reference-candidate fields和21.5 facts/资源；
- Provider execution 累计 719.249 s，约 13.07 ms/资源；Provider core 累计 598.849 s，约 10.89 ms/资源。

这些是并行累计值，不能当作墙钟或 CPU 单线程成本。现有计数能证明 Parser 处理量很大，但现有候选诊断没有把 Provider core 再拆成 YamlDotNet、结构校验、Scalar、引用投影、Fact 构造和读取完成检查的独占时间。

资源样本显示内容形态差异明显，但样本是按高 Provider 时间和高 source bytes 选出的有偏 Top 样本，不能代表扩展名平均值：

- `.anim` 样本几乎没有 Facts，却有约 2.45M events/资源和 2.89 s Provider core/资源，属于值密集、低引用密度的 Parser-heavy 形态；
- `.prefab` 样本平均约 1.76M events/资源、3.11 s Provider core/资源，Facts 跨度很大；
- 一个 `.unity` 样本约 1.12M events、41,540 Facts和2.54 s Provider core，属于引用/Fact 更密集的形态。

因此当前不应再用“减少引用事件”直接推断 Full Rebuild 提速。对普通 YAML 更有价值的下一步是按资源形态建立固定成本分解：读取/哈希、YamlDotNet event、结构验证、上下文/引用投影、Fact/Bridge，以及完成身份检查；先使用已有 bounded resource sample 和 traversal aggregate，保持只读，不引入第二次 Parser 或新的全量诊断框架。

当前策略：**Parser/Provider 方向继续分析，但先不改 Parser 语义。** Material 的上下文值集合和 Animation 的候选策略继续保留；它们属于投影工作优化，不能替代对 Parser core 固定成本的拆分。

来源：full-rebuild-baseline-20261024.md、cold-full-rebuild-work-map-20261025.md、
worker-input-preparation-attribution-results-20261026.md、TASK-167任务卡及首失败记录，
上述Directory.Build.props、ProjectService.Common.ps1及Run-Contract-Tests.ps1的源码配置。
