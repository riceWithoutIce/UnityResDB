# UnityResDB 当前工程计划

2026-11-16 新的主线已对齐为“真实 Full Rebuild 先跑通，再做单项和优化”：TASK-350
作为当前任务重排入口。正式真实工程目标为 `F:/work/ZT/Client`，先做一次新鲜只读准入，
再在当前配置 scope 内通过正常产品入口执行一次 Full Rebuild，记录真实可运行性和耗时基线；
不再把 ResdbTest_0 smoke、模拟 harness 或旧 ZT 现场尝试当作架构/性能答案。首阻断进入
独立修复与复跑，基线通过后才进入优化、AnimationClip 矩阵；AnimatorController 另立能力任务。
TASK-340~349、TASK-324 及历史 Full 任务的证据保持不变，旧分片不续跑、不追加现场效果。
[TASK-350 任务重排](tasks/TASK-350-real-full-rebuild-run-first.md)

2026-11-16 TASK-349 已收口为 `PASS_BOUNDED_MATERIAL_ADDITION / CLOSED_FOR_DECLARED_SCOPE`。证据冻结，新增 Material/meta 保留；后续 Animation、整工程、持续 freshness、性能和 release 工作需另行授权。
2026-11-16 TASK-349 Material 新增 smoke 验收通过：新增 import/meta、callback、internal Incremental publication、coverage 3/3 和五工具 fresh 读取均完成；原资源及配置/runtime/历史 generation 保护通过。结果仅限 `Assets/ResdbSmoke` 本次读取时点，新增资源保留；不声明整工程、持续 freshness、性能或发布就绪。
2026-11-16 TASK-349 当前 epoch Full baseline 已建立并完成限定只读核对：generation `8ae0dbcb-52de-451d-9400-214942b40ac4`，scope `Assets/ResdbSmoke`，Material/Animation 2/2；status 与原 Material fresh get 均 `fresh/caught_up`。Material Duplicate 仍未执行，结果仅限声明 scope/epoch/读取时点。
2026-11-16 TASK-349 只读基线诊断完成：当前 ResdbTest_0 身份和五工具通过，status 为 `unavailable / baseline_required`；新 queue 无 applied receipt，且与历史 Full queue 不同。该状态由正式观察协议支持，不能直接进入 Material Duplicate；自动维护要求匹配 active generation 的 applied。Material 仍 NOT_RUN；建立新 baseline 的 Full 需另行授权。
2026-11-16 当前现场进度：新功能口径已实施并通过54项离线检查与独立窄复核；目标会话工具、最新实例、路径/版本/idle-ready通过。随后before capture在initial_anchors遇WinError 2首停，core/arm/observer/Duplicate均0；缺失路径未记录，不能推断产品原因。[本次Result](../.codex-artifacts/task349-material-add-attempts/FUNCTIONAL-1794821759226-7f90c151/Result.md)。未重试或追加目标读取。仅离线补精确失败路径及可选session_id记录要求，[当前源码与合同seal](../.codex-artifacts/task349-material-add-plan/offline-failure-path-1794822192914688000/Result.md)，1项针对性生成检查通过。旧STOP不回填；仍BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN。

2026-11-16 当前功能验收入口已[离线完成并封存](../.codex-artifacts/task349-material-add-plan/offline-functional-policy-1794821665100350000/Result.md)：13项采集、21项功能/发布链/查询、20项传输检查通过，独立窄复核通过；真实错误仍停止。仅离线证据，尚未现场新增。新现场接续使用此seal和[当前执行合同](../.codex-artifacts/task349-material-add-plan/offline-functional-policy-1794821665100350000/source/EXECUTION.md)，不再使用历史60秒入口。

2026-11-16 TASK-349 当前政策已由用户对齐为实用功能验收，并授权落实：取消仅按
15/30/60秒、固定调用数和恰好一个job/successor的验收门槛；保留正确目标、一次
指定Duplicate、原资源保护、完整合法发布链和正确fresh查询。心跳采样时标与全量
采集分离，原产品健康标准不放宽；摘要保护替代重复历史runtime原字节复制。
当前合同见 [EXECUTION.md](../.codex-artifacts/task349-material-add-plan/adapter/EXECUTION.md)，
当前仍 `BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`。下方相冲突的时限和待授权
文字属于历史记录，不覆盖既有授权或当前政策。旧STOP/证据不修改；无新Full/Recovery。

以下为历史进展记录：

2026-11-16 TASK-349 before capture 首停后，已仅离线完成[deadline 修订并新封存](../.codex-artifacts/task349-material-add-plan/offline-executor-deadline-1794819104048299800/Result.md)：运行中协作式 60 秒检查、阶段/读写计数及不缓存路径安全结果的重复开销优化。18 项新控制、69 项必要回归和独立窄审通过；保护集合与 cap 不变，不能中断在途 OS I/O，未证明现场时限可通过。未启动下一现场尝试或 Duplicate，历史 STOP 均保留。

2026-11-16 TASK-349 新入口身份阶段通过且独立窄审通过；随后 before capture 约 98.678 秒，在 60 秒采集验收门槛首停。snapshot/core/arm/observer/Duplicate 均未执行。[终态](../.codex-artifacts/task349-material-add-attempts/IDENTITY-NULL-ERROR-1794818022239-1f7e415b/Window-Result.md) 保留；当前阻断转为执行器全量保护采集的时限，不能据此判定产品异常。仅离线补运行中截止和阶段耗时证据，不放宽60秒或减少保护集合，不重试现场。

2026-11-16 TASK-349 目标会话确认五工具齐全，最新目标实例可见；新身份准入在 executor 解包 editor/state 成功响应的 `error:null` 处首停，未读 project/info、capture/核心/arm/observer/Duplicate 均 0。原 [STOP](../.codex-artifacts/task349-material-add-attempts/IDENTITY-1794816923418-b1b7f9f3/Result.md) 保留；随后仅用封存响应[离线修复并新封存](../.codex-artifacts/task349-material-add-plan/offline-executor-null-error-1794817268321119200/Result.md)，20 项 transport 控制与独立窄复核通过。Material 仍未新增，下一次须新证据根及完整准入，不能把主会话工具缺失等同目标不可见。

2026-11-16 TASK-349 Material 新增已获明确授权，但新尝试在会话正式五工具暴露准入处 `STOP_ADMISSION_MISSING_FORMAL_CORE_TOOLS`：`mcp__unity_resdb__` 数量 0，尚未接触 Unity/ResDB 或目标文件，未请求 Duplicate。独立窄审通过，[停止证据](../.codex-artifacts/task349-material-add-attempts/ATTEMPT-1794816595568854200/Result.md) 保留；此结果不证明目标 Unity 不可见，不追加重试/重连/换端点/维护。当前仍为 `BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`。

2026-11-16 [TASK-349 执行入口离线修订](tasks/TASK-349-material-add-plan.md#offline-executor-refresh--2026-11-16) 完成：动态 configuration 投影及 worker 独立摘要绑定、coverage 封存回归、资源/工具响应分层解包、人工 instruction→confirmation 时间界限及核心第 2 次调用前 receipt 校验。69 项 adapter 控制及 15 项 transport 控制通过，摘要与执行契约两项独立窄复核通过；均为离线源码/生成样本/封存响应证据，本轮未访问目标工程或 Unity/ResDB。当前仍为 `BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`；下一现场须明确一次新增范围并重新准入，不追加 Full/Recovery。

2026-11-16 [TASK-349](tasks/TASK-349-material-add-plan.md) 当前为 `BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`。另行授权的一次人工 Formal Base Full 在 `120000 ms` 停止预算内约 2 秒发布 successor `c2509614-2b63-46e9-a835-3060a726737e`；原 post 阶段在错误 coverage 摘要算法处首停、核心调用 0，原 STOP 保留。[离线归因](../.codex-artifacts/task349-full-baseline-attempts/OFFLINE-COVERAGE-DIGEST-1794814169918/Result.md) 8 项控制确认执行器误把内部 PascalCase 声明顺序序列化替换为 sorted snake_case，正式摘要与 prepared 一致，无需据此修产品或再次 Full。随后新的[独立只读续验](../.codex-artifacts/task349-full-baseline-attempts/READ-POST-FULL-1794814341069-06fc8ca1/Result.md) `PASS_INDEPENDENT_READ_ONLY_POST_FULL`：最新目标身份及指定 after 守卫通过，57 个指定保护文件一致；一次 status、一次 Animation `require_fresh=true` 均为 `fresh / caught_up`，绑定同一 successor/applied receipt/observation epochs，observed/applied 均为 0。scope 为 `Assets/ResdbSmoke`、Material/Animation、profile `formal_base/1`、coverage 2/2。续验未重读全部 runtime 内容，owner 仅描述符、采样非原子；不把两次尝试合并为不中断 post PASS，不证明持续 fresh、整工程完整性或 E4 新增。下一阶段是单独的一次人工 Duplicate 范围，仍须另行明确资源新增授权、离线固定执行方式并重新准入；目前不发 GO、不追加现场调用、不重跑旧 helper。Custom Tools 保持关闭。

以下为 TASK-349 早期本地准备记录，`FIELD_NOT_RUN` 只描述当时阶段：

2026-11-16 [TASK-349](tasks/TASK-349-material-add-plan.md) 完成下一 E4 Material 新增切片的本地准备，历史状态 `LOCAL_PREPARATION_COMPLETE / FIELD_NOT_RUN`。新 capture/validator 支持人工一次 Duplicate `SmokeMaterial.mat` 为默认名 `SmokeMaterial 1.mat`、正式五工具六次有界读取、正式 observation→internal Incremental→完整 successor/input-seal→fresh 关联、完整支持/排除集合、外置核心包及原资源/旧代保护和 closeout；49 项真实函数 fixture 控制及独立窄审通过。原 26 项无效负控声明撤回且原文件保留；早期边界测试曾对目标路径做元数据 probe，已修正，该早期阶段未读取目标内容或操作 Unity/MCP/Service/资源。未来新增须另行对齐现场范围并新 admission，当时未执行 Duplicate 或证明 fresh。TASK-325/328 原 PARTIAL/STOP、TASK-331 零复制、TASK-347 仅 2026-11-14 限定快照结论不变；Custom Tools 仍关闭，旧 helper 不直接复用，历史证据保留。

2026-11-13 [TASK-343](tasks/TASK-343-core-read-baseline.md) 核心五工具 stored Base
现场完成：最新目标实例、工程路径、2022.3.62f3、idle 及本地 project/instance 身份匹配，
8/8 次串行核心只读调用成功，首尾及各响应 identity/config/generation/coverage 一致。
Material/Animation 各 1 项且 get Complete；Animation 一跳 1 条与反向 2 条逐字段匹配，
反向目标不在 Base；四个分页均无后续页，完整原始 envelope 与结果保存在任务卡链接的独立 attempt。
结论 PASS_STORED_BASE_READ_BASELINE，仅限 stored 响应一致性；Material 3 个 deferred 保留，
freshness 仍 unavailable/observation_gap，不承诺 fresh、Ready/profile、源对照、整工程或 E4。
TASK-340/341/342 历史结论不变，Custom Tools 路线不恢复；未变更资源、包、scope/profile 或进程状态。

2026-11-14 [TASK-344](tasks/TASK-344-observation-gap-diagnosis.md) 完成 observation_gap 离线诊断收口：基于 TASK-343、历史观察协议及 FormalBaseObservationStore、ProducerDiagnostics、ObservedService 源码，区分 continuity/heartbeat/capture chain 的已证原因类别与当前未知具体分支，列出现场必须保留的 before/after、producer/gap、generation/hash 证据。producer `starting` 单列为 `producer_unavailable`，epoch 切换本身不等于 gap；available/published/BaseOnly、editor ready、同 epoch heartbeat 或静态 watermark 均不升级为 fresh；无 Unity/Service/MCP、Full/Recovery、scope/profile、资源或现场证据操作。

2026-11-14 [TASK-345](tasks/TASK-345-freshness-proof-attempt.md) 收口现场最小 freshness 尝试：2 次核心调用及 4 次资源读取 + 1 次受限 `set_active_instance` 路由选择；该路由选择是必要身份绑定，非产品/配置写入。`require_fresh=true` 首个错误为 `freshness_required: Base freshness is not observed.`，按 `STOP_FIRST_ERROR` 停止。证据完整但未证明 fresh、未修复或归因具体 gap；不改变 TASK-343/TASK-344 结论，后续现场操作需另行授权。

2026-11-14 [TASK-346](tasks/TASK-346-observation-gap-attribution.md) 完成离线 observation gap 归因：精确 first-latch 记录与同 epoch producer diagnostic 支持 `heartbeat_interval_exceeded` 分支；当前同 epoch `state=gap` 仅支持 latched continuity。TASK-345 的 `require_fresh` rejection 未被独立时间关联，也没有 live recovery/fresh proof；明确保留 temporal causal link、restart/recovery、before/after query 与 source-to-DB completeness 未知。仅 `COMPLETE_FOR_OFFLINE_ATTRIBUTION` / `PASS_LOCAL_ONLY`，不授权 Recovery/Full、维护、重试或重连，TASK-343/344/345 结论不变。

2026-11-14 [TASK-347](tasks/TASK-347-freshness-next-field-plan.md) 已完成有界现场路线 B/C：用户手动 Recovery 后建立新 observation baseline，终态 `baseline_required / observation_reestablished_full_required`，producer/queue epoch 更新且 producer observing；随后一次 status 与一次 Material `require_fresh=false` 读取成功，结果仍为 `unavailable / baseline_required`。在另行明确授权后，用户手动提交一次 Formal Base Full，120 秒预算内发布 successor；fence→prepared→applied、输入 manifest、scope/profile、coverage、observation epoch/head/chain 与 active pointer 核对通过。随后一次 status、一次 stored Material 和一次 `require_fresh=true` Animation 读取均为 `fresh / caught_up`，绑定同一 successor、applied receipt、epoch，observed/applied watermark 均为 0。声明 scope 为 `Assets/ResdbSmoke` 的 Material/Animation，expected=2/complete=2；完整证据见 TASK-347 B/C Result。结论 `PASS_BOUNDED_ROUTE_C` / `COMPLETE_FOR_DECLARED_SCOPE`，不扩展为整工程完整性、持续 freshness、性能、设备、长稳或发布就绪；Custom Tools 路线仍关闭，无第二次 Full/Recovery 或其他现场修改。

2026-11-13 [TASK-341] 可选 `resdb_automation_v1` 的 MCP for Unity custom-tool
发现尝试已停止并收口为 `CLOSED_NO_GO`。用户决定不把 MCP custom tools 纳入最终
工作流；核心 ResDB 五工具、正式 Editor/Service 接口继续作为主线。TASK-340 已完成
可选包安装与 Unity 导入验收，但该包不再作为正式工具注册入口；保留的 dormant 包和
其 ownership/备份证据需要后续明确回收条件，不能形成无人管理残留。后续现场工作不得
恢复该 custom-tool 注册尝试，优先回到核心接口的只读基线、正式 Full/查询及 E4 资源矩阵。

2026-11-13 [TASK-339](tasks/TASK-339-optional-package-installer.md) 独立可选包安装器及
本地候选完成，聚焦复审PASS_LOCAL_ONLY。备份持久化后写入，lock字节不变、core指针
保留，未知/部分安装不重放。原3P1/1P2已修复，最终实际入口沙盒27/27通过；178个
core/adapter保护文件未变。独立candidate共26文件（22可选包+已审installer/seal/说明/
manifest），清单/长度/hash完全匹配，旧core release保持。没有真实安装、Unity导入、
MCP启用/查询/资源操作；下一步以该具体候选确认消费工程安装与重开导入边界。
详见[本地交付](../.codex-artifacts/task339-optional-package-installer-closure.md)。

2026-11-13 [TASK-338](tasks/TASK-338-package-live-integration-plan.md) 进入可选包真实接线前的
本地规划：先核对release/installer归属、manifest绑定、MCP discovery/enablement与封装边界，
再形成一次具体现场授权。当前不需要打开Unity；安装阶段先关闭目标Unity，安装后再重开做
导入、Ready、Validate和工具发现。没有安装、EditorPrefs、transport、Query、Full、Recovery
或资源修改。只读核对发现当前task330 release未包含22成员的可选package，暂不能安装；
需先生成绑定可选package的独立release，再进入现场授权。

2026-11-12 [TASK-337](tasks/TASK-337-precompiled-field-driver.md) 本地caller接线及聚焦复审
PASS_LOCAL_ONLY：固定Material新增场景使用预编译qualify/inspect/copy/query，完整wire/
supplied successor证据门槛保持。两次计划资格、唯一copy及六次query经过实际adapter代码
的离线集成，最终41/41；11源码/支持成员和29pins匹配，core+adapter178文件不变。
P1真实no-Full快照full_proof:null误拒与P2输出路径遍历均已修复，相关回归及两项复审
通过，旧记录保留。driver不连接transport、不读取目标；外部snapshot331执行由调用方
负责，原始MCP封装仍待实际归一化确认，结果只称supplied-evidence sequence完成。
下一步合并准备可选包交付、工具发现/启用及MCP封装接线的具体方案；不凭本地结果称
现场或freshness已通过，不恢复历史STOP。详见[收口](../.codex-artifacts/task337-precompiled-field-driver-closure.md)。

2026-11-12 [TASK-336](tasks/TASK-336-precompiled-query-paths.md) 本地实现与独立聚焦复核
PASS_LOCAL_ONLY：可选工具中接通资产inspect及status/get/search/一跳query提交与结果读取，
复用固定核心配置读取/FormalBaseQueryRunner接缝，避免UI字段反射及运行时编译。
提交/披露核对完整binding，单inflight/8槽非阻塞task归属、原文保留及reload收尾已实现。
七源码精确编译exit0，新控制47/47、相邻copy回归70/70，契约11+错签名1、真实core
metadata-only1通过；22成员/11meta seal匹配，335原18成员已归档，core156保护文件不变。
真实程序集检查未调用core构造/getter/runner；没有安装、真实Unity/MCP/pipe操作，
实际工具可见性/产品调用/性能/freshness仍未证明。旧consumer脚本尚未切换，下一本地片
接通验收driver与新入口并验证时序归属，不据此恢复历史STOP或称完整现场已通过。
详见[本地收口](../.codex-artifacts/task336-precompiled-query-paths-closure.md)。

2026-11-12 [TASK-335](tasks/TASK-335-precompiled-copy-entry.md) 可选预编译guarded copy入口
本地实现与独立聚焦复审PASS_LOCAL_ONLY：严格数据参数qualify/copy/result，durable
reservation后最终守卫、唯一CopyAsset及不重放的未知结果归属；无动态C#或自动下载。
真实Unity/MCP引用精确编译exit0，实际代码离线控制70/70，18成员/9meta独立seal通过，
原core 156保护文件不变。复核发现的窗口路径普通目录误判已修复，两项零复制回归及
聚焦复审通过；原失败证据和报告勘误均保留。未安装/启用/调用真实Unity，未证明
工具实际可见、复制回调/自动successor、性能或freshness；五秒观察规则保持。
下一本地片应接通TASK-331余下inspect与产品query提交/结果读取路径，避免其冷编译
继续影响完整流程；不能仅凭本次copy/result入口称E4现场已解阻。
详见[本地收口](../.codex-artifacts/task335-precompiled-copy-entry-closure.md)。

2026-11-12 [TASK-334](tasks/TASK-334-precompiled-mcp-seam.md) 固定版MCP扩展接缝本地确认
与独立窄复核PASS：走标准动态工具resdb_automation_v1(request_json:string)，正常
register_tools→全局工具名→既有实例transport→预编译Editor dispatcher；不用隐藏的
generic wrapper或动态C#shim。18实际Python方法体隔离controls通过，36项冻结匹配。
新工具实际客户端暴露、C#程序集加载/启用仍未验收；当前metadata只支持模式推断。
全局首schema保留/跨项目fallback、共享EditorPrefs及metadata退役责任已明确，真实
dispatcher有禁用守卫，handler仍须精确targetguards。独立可选包/asmdef不反向污染core，
复用已有MCP/Newtonsoft，不自动下载；独立seal/validator与Libraryignore/回收计划已具体。
下一片可进入本地最小guarded copy/result实现和编译/契约检查；本轮未实现copy或journal，
无package安装/注册/真实工程写入/UnityMCP/Recovery/Full。
详见[接缝确认收口](../.codex-artifacts/task334-precompiled-mcp-seam-closure.md)。

2026-11-12 [TASK-333](tasks/TASK-333-native-preparation-design.md) 本地执行准备设计与独立
聚焦复审完成。推荐可选、独立归属的预编译参数化Editor窄入口，固定代码与本次身份参数
分离，保留同一次Editor调用内完整准入和唯一CopyAsset；不依赖动态shim、缓存预热或
Task.Run整段Unity操作。连续心跳覆盖准备期，简单提前编译仍会gap。预编译入口只移除
运行时编译成本，不保证Copy/guard耗时。journal先占用，最终重读deadline/gap/fence后
直接变更，修正初版P2并复审关闭。下一本地片先确认固定版MCP自定义工具的Python schema/
enablement/调用端暴露及可选包归属；Editor属性发现不等于已可调用。此为方向选择，
未实现/POC/安装/现场，无Recovery/Full/资源修改，Material新增仍未发生。
详见[设计收口](../.codex-artifacts/task333-native-preparation-design-closure.md)。

2026-11-12 TASK-332 新独立现场片已完成诊断采样与原版退役，独立聚焦复核通过，无实质发现。
2次相同常量codedom执行/2次history符合：首次2577.4199ms，其中provider2543.5748ms
（98.6869%，嵌套不得相加）；缓存命中0.2644ms且跳过编译。确认本样本冷编译成本，
不将此前10秒inspect全部归为编译、不称性能修复。原源码/属性与DLL恢复，reload完成，
267保护/761包文件/11代及active保持；18旧gap保持，加1条应用reload期间的旧closing
epoch心跳gap，发生在常量执行之前且保留。进程归属保持，无pending，无Recovery/Full/
资源修改；observing不代表新基线fresh。下一步据计时做本地执行准备边界设计，避免靠
缓存预热或放宽五秒门槛掩盖可变冷启动；Material新增仍未执行。
详见[诊断采样与退役](../.codex-artifacts/task332-native-execution-timing/field-attempt-03/conclusion.md)。
以下先前阶段状态保持为历史，不覆盖本段。

2026-11-12 TASK-332 采集接线本地修正与聚焦复审完成：实际wrapper源码及25检查/9场景
确认恢复文案不能证明重发、编译接收或ready；wait_for_ready=false也不是全面禁重连。
原现场STOP保留，不能据文案断言实际refresh重放。新R2方案将编译提交与源码/包成员、
DLL标记、写后编译/reload及同目标就绪检查分开；PDB只作可选佐证，未实现的解析门槛
已移除且P2复审关闭。HTTP、既有bridge被动reload连接、agent主动重连和实际exactly-once
分别记录。仅本地方案通过，未再次改消费者或调用Unity/MCP、未取得时延数据。
详见[接线修正收口](../.codex-artifacts/task332-native-execution-timing/capture-revision-closure.md)。
随后只读准入发现现有MCP仅列出另一个CodeDB测试工程，非授权ResdbTest_0；立即停止，
源码写入/refresh/execute/history均0，无替代连接或自动重连。当前只缺目标连接协助，
无需重复开发或新增审批；本地R2通过与历史现场STOP均保持各自边界。

2026-11-12 TASK-332 现场诊断片已停止并完成退役：用户授权的单文件临时诊断成功编译，
但刷新工具报告断连后自动重试恢复，按冻结计划停止采样，execute/history 均0。
原始源码字节/属性及原DLL已恢复、普通reload完成、Editor idle/ready。267保护文件、
761包文件、11代、active与18份历史gap保持，进程身份保持且无pending；两次reload
改变了观察epoch，不代表freshness恢复。Console一条无时间戳WebSocket错误已保留。
未Recovery/Full/改资源，未取得时延细分；不判产品失败或性能PASS。下一步先在本地
修正采集接线，分开编译提交与只读就绪观察，明确reload传输行为，不恢复停止的采样。
详见[现场停止与恢复记录](../.codex-artifacts/task332-native-execution-timing/field-attempt-01/conclusion.md)。
独立只读窄复核无实质发现，确认STOP_CAPTURE_RETIRED及88项冻结证据；不构成现场计时PASS。
以下TASK-332本地准备段保留其当时证据边界。

2026-11-12 执行时延诊断：[TASK-332](tasks/TASK-332-native-execution-timing.md) 本地候选
与独立聚焦复审PASS，原证据/计划两项缺口关闭。MCP诊断副本仅在已有history增加
cache/引用/编译/加载/Invoke/序列化分段，保持原返回及五秒门槛。实际Unity引用编译
通过；受限Mono host原版/候选23/141断言、12比较通过；Unity边界替身及未测成功
Roslyn明确披露，不代表真实Unity耗时。未安装或新调用Unity/MCP。已备单文件临时
应用、两次相同只读常量采样及恢复方案；资源新增仍未执行、既有授权保持。外部MCP
源替换/普通reload/现场诊断是新增效果，不能从资源新增授权推导。
详见[结论](../.codex-artifacts/task332-native-execution-timing/conclusion.md)。

2026-11-12 下一片：[TASK-331](tasks/TASK-331-material-addition-chain.md) 已完成
Material新增链的本地准备及独立窄复核PASS。复用TASK-330安装，计划仅原生复制一次
SmokeMaterial为SmokeAddedMaterial及Unity生成meta，验证真实导入回调、完整自动新代、
三资源coverage/零孤儿、六次fresh查询及保护收尾；不重装/重启/Recovery/显式Full。
39 focused和9份精确native片段C#6离线编译通过。用户已授权新增链；首个HTTP502记录保留。
用户恢复MCP后新准入确认同一目标和clean资源，一次native inspect完成；before snapshot
在复制前因producer gap停止，产品查询/CopyAsset/目标写入均0。inspect耗时10035.5ms与
约10秒心跳停顿重叠，Service按五秒门槛锁存gap；不能确定compiler/用户代码等具体子段。
267保护和11代未变，新source/meta不存在、无pending，进程身份保持；独立只读STOP/收尾
复核通过。当前阻塞是native同步执行时延边界，不应直接以Recovery＋Full重复碰门槛。
新增授权仍有效，但不含Recovery/Full；先形成最小分段计时/入口方案，真实新增未发生。
新Material/meta由测试工程持续管理，留作后续移动/删除矩阵；部分失败也保留确切归属。
详见[具体计划](../.codex-artifacts/task331-material-addition/field-plan.md)。

2026-11-12 最新：[TASK-330](tasks/TASK-330-publication-read-distribution.md) 安装后
显式 Full＋固定五项 fresh 读取已完成，独立只读窄复核 PASS。一次备份升级2611文件、
一次正常关闭/重开；新观察 epoch 正常但缺基线，跳过Recovery，一次120秒Full发布
d445e1a3…，保留原34a14bd3…及所有旧代。五项require_fresh=true完整载荷逐字段匹配，
均fresh/caught_up水位0；Animation依赖1、Material反向0、White反向2。267保护无漂移，
两项Complete、SQLite完整性/零孤儿现场检查通过，十旧代保留共十一代；worker退出、
无pending，Unity/Service保持。零资源保存、重试或重连。该PASS仅覆盖显式Full后读取，
TASK-328仍STOP，不合并为不中断自动维护证明。下一步回到E4剩余矩阵，复用当前安装，
不为换卡重复安装/Full。详见[结论](../.codex-artifacts/task330-publication-read-distribution/field-attempt-01/conclusion.md)。
以下较早状态保留为历史阶段记录，不覆盖本段结果。

2026-11-12 较早本地准备：[TASK-330](tasks/TASK-330-publication-read-distribution.md) 已完成
TASK-329 配套离线候选及具体有界现场准备，并独立窄复核 PASS。168 package /
244 runtime 完整，Editor 未改并绑定原编译输入，Service/PDB 绑定修复源码。
29 focused、4 隔离安装控制、9 native片段离线编译通过；临时构建工作区已回收。
未访问真实工程或安装。下一片保留当前 Animation→White，不重复保存资源；计划
一次备份升级、最多一次正常关闭/重开、按需一次Recovery及120秒Full，五项fresh
只读查询。该片是新候选基线复验，与原自动维护 STOP 分开，新增真实效果待统一确认。

2026-11-12 最新 E4 现场：[TASK-328](tasks/TASK-328-lock-contention-distribution.md)
获完整授权后一次备份升级2330文件、一次正常关闭/重开，跳过无需的Recovery，
一次120秒Full发布5b574eb1…；五项基线完整查询fresh/caught_up水位0均匹配。
一次Animation原生保存将现有事件Material→White，实际callback1触发internal
Incremental完整候选并发布34a14bd3…，applied1。收尾因publication_validation读取
active-generation.json发生sharing violation32而STOP，最终fresh查询未执行，
不合并为完整Animation现场PASS。267保护仅Animation source变化，Material1.0
保持，9旧代保留，无孤儿行、无pending，两个worker退出，Unity/Service保持运行。
只读收尾与独立复核支持上述部分能力；持锁者未知，旧gap不清除。
[TASK-329](tasks/TASK-329-publication-read-contention.md) 已对精确指针读取冲突做
本地窄修并独立复核PASS（30新控制+33必要回归）：返回unavailable，仍拒绝fresh；
producer的真实心跳/五秒门槛与其他校验保持。未制作新分发或安装，现场STOP不续跑。
下一步是绑定修复版候选并规划只读/基线复验，保留已修改Animation现状，不重复本次save。

2026-11-12 当前 E4 补充：[TASK-326](tasks/TASK-326-animation-callback-chain.md)
Animation 本地准备及独立窄复核 PASS（23 focused、8 离线编译片段），现场在保存前
因 require_fresh 拒绝而 STOP，0 次保存。真实 gap 记录表明 Service 获取 queue.lock
约 266ms 后发生 sharing violation 32；不是已确认的五秒心跳超时，持锁者未知。
active / applied watermark=1、Animation 原 hash 和 Material=1.0 保持。
[TASK-327](tasks/TASK-327-service-lock-contention.md) 已局部修正 Service 获取锁阶段的
分类，并通过 33/33 实际 Windows 锁/Store/query 与 92/92 相关控制及独立窄复核：
暂忙返回 unavailable，不续租、不清旧 gap；原五秒门槛和查询前后完整验证保持。
不声称解决全部 Editor 锁竞争或已安装成功。配套离线候选
[TASK-328](tasks/TASK-328-lock-contention-distribution.md) 已通过完整清单、源码/二进制绑定
及独立窄复核；168 package 与 TASK-319 相同。新候选上下文（18 focused）和备份安装
准备（12 隔离用例）均完成独立复核，历史工具/旧分发保持。真实升级、恢复/Full
及 Animation 原生闭环尚未执行。当前先完成具体候选与本地接线，再统一处理新增
真实工程效果；不重复已停止的准入或把本地 PASS 当作现场 PASS。

2026-11-12 E4 补充：[TASK-325](tasks/TASK-325-material-callback-chain.md) 已形成
Material 单次原生保存 → 实际 Unity callback → 自动完整 successor 发布 → 新代
fresh 查询的分阶段实证，并获独立窄复核。一次显式 Full 建立当前 epoch 基线后，
Material 0.75→1.0，callback / applied watermark=1；正式 lifecycle 证明 internal
Incremental，worker 实际仍构建完整候选。两项 Complete、无孤儿行，267 项保护仅
目标 source 变化，两个旧代保留，worker/bridge 已退出。原单桥四调用尝试因
WinError32 在 2/4 后 STOP，保持原判；后续两个独立原生查询（含 require_fresh=true）
不合并成一次不中断尝试。历史占用文件/持有者未知；工具诊断及 lifecycle 依据
已修正并窄复审 PASS，无产品改动。缺 best-effort timing 不代表发布失败，亦不
形成性能结论。Material 核心能力有证据；原同桥门槛仍未通过，其他 E4 操作未覆盖。
下一功能子集为 Animation 修改，随后逐项推进添加/移动/删除等矩阵，不扩大本卡
现场范围；详细边界见任务结论。

2026-11-12 当前补充：E3 的 Goods 有界 Material/Animation 里程碑已完成。TASK-324
分别授权的 scope/profile/Full 片段及独立十次直接 stdio 查询均有证据；41 项
（33 Material、8 Animation）完整覆盖、两页精确清单、单资源和一跳引用查询及保护
收尾通过，独立窄复核 PASS。此前 STOP 保留，两个片段不合并成一次不中断尝试。
成功查询返回 fresh/caught_up（observed=applied=0），但本轮未做 require_fresh=true、
独立自动维护、整 ZT、性能或发布验收。当前任务已收口，无需重复 Full。
详见 [TASK-324](tasks/TASK-324-query-field-readiness.md) 与其本地证据链接；下文较早状态
保留为历史准备快照，不覆盖本段最新结果。

更新：2026-11-11。当前计划以本页为准；[路线图](ROADMAP.md)与
[总体进度](PROJECT_STATUS.md)保留历史过程。本文是工程重排和验收规划，
不新增现场操作授权，不把历史 STOP 改为 PASS，也不以任务数量估算完成率。

2026-11-12 补充：ZT 的 TASK-319 安装指针收口及重开只读准入已通过；旧 TASK-323
三次尝试仍 STOP。当前 [TASK-324](tasks/TASK-324-query-field-readiness.md) 只修正下一次
scope／Full 后的十调用计划与本地 stdio 工具，未执行新的现场变更。

## 近期目标

交付 **Material / Animation 完整构建与查询基线，可以进入 ZT 有界测试**。
优先补齐可重复的产品边界集成，随后扩大实际输入范围。现有实现继续复用，
不重写底座、不为统一而集中所有模块、不引入新依赖或通用执行框架。

这里的完整 Full Rebuild 是“配置范围内全部已支持类型的资源”完整覆盖，
不是“支持 Unity 全部资源类型”。Prefab、Scene 等类型仍是后续接入。
递归图、Enrichment、完整自动维护及 AI 修改窗口均不是首轮 ZT 的无条件前置。

首轮 ZT 可以走 **人工确认输入范围 → 显式 Full → 发布 Base → 只读查询**。
若该轮声称 freshness 或自动维护正确，则必须额外满足相应观察、回调和应用凭据；
只验证已存储 Base 时应明确声明 freshness 未建立，不能把 unavailable 标为 fresh。
AI 修改窗口是解决特定自动操作延迟的能力，不应替代普通构建路径的工程验收。

## 已有能力、证据与缺口

“已有”绑定原版本和证据类别，不表示当前安装候选全部通过。
模块责任指现有产品组件；任务承担该能力所需实现、直接修复和适量验证。

| 模块／责任组件 | 已有实现及实际证据 | 仍缺什么 | 直接依赖／下一交付 |
| --- | --- | --- | --- |
| 项目身份、配置与执行 profile：Editor Control／Service admission | 项目隔离、配置哈希、scope、profile、请求／回执和进程所有权已实现；TASK-299 有界现场准入与执行通过 | 当前实际 package 与运行时组合的入口签名、字段和拒绝结果需形成稳定集成基线 | 是构建、观察和查询的共同前置；收敛现有协议及控制入口 |
| Editor ↔ Service 观察与时钟：Capture／Journal／ObservationStore | 显式恢复、新 epoch、gap 锁存与应用凭据已有；TASK-299 在其候选完成恢复、Full 和 fresh/caught_up 查询；TASK-307 实际独立 Mono／.NET 恢复、准入、callback commit、关闭与窄复核通过 | 当前候选仍未安装；未执行原生 Unity callback／现场 Full，TASK-308仅隔离普通worker构建 | E1／E2本地基线及窄复核完成 |
| AI 单资源修改：MutationWindow／Material adapter | TASK-302/303 有本地实现、94 项实际共享 adapter 核心控制及离线 Editor 编译；TASK-305 对新时钟协议做了更新 | 原生 Material 保存 → 实际回调 → 自动维护 successor 现场闭环未通过；不能以 isolated host 代替 Unity API | 健康观察、Service admission、单次 action、实际保存回调；属于自动维护分支 |
| 输入清单与稳定读取：Build／manifest／StableReader | source／meta 身份、scope/hash、输入封存与来源漂移拒绝已有；TASK-300 生成矩阵包含构建前漂移 | 当前候选实际源限制与代表性资源分布的匹配、实际构建期间变化及磁盘边界验证仍需补齐 | scope、GUID、源指纹和预算；为 Provider 提供完整输入集 |
| Material／Animation Provider | 正式 Base 策略、引用事实、诊断及 deferred 语义已有；本地和历史窄样本证据 | 代表性类型样本、超限／坏 YAML 的明确结果及最终打包入口仍需随基线验证 | 稳定输入和正式策略；不以 Enrichment 补齐基础引用 |
| 聚合、候选与原子发布：Aggregator／publisher | 完整候选、coverage、无孤儿资源行、旧代保留、不可变 generation 发布已有；TASK-308实际包9个普通worker、完整/空代及失败旧代保留本地及复核通过 | 生成输入不代表ZT规模或所有磁盘/崩溃故障 | 全部预期资源可提交后才允许原子发布；失败不得替换旧 active |
| Base 查询：Service query／MCP bridge／Unity Query | status/get/search、分页、一跳依赖／反向引用已有；TASK-308当前打包query/codec完整payload、旧reader及失效cursor本地及复核通过 | 直接service/codec不是named-pipe、MCP或原生Unity入口验收 | 已发布不可变代和查询契约；工具固定调用数只是当次证据预算，不是产品能力上限 |
| 分发、安装与资源退出：publisher／installer／supervisor | 正式离线分发及精确清单、runtime ownership、目标备份和自有进程退出已有；TASK-305 候选本地校验与独立审核 PASS | 新候选未安装；不能继承 TASK-299 或旧安装的现场成功 | 源码／锁／Editor／runtime／安装绑定；沿用既有生命周期，不留无人管理的资源 |
| 持续维护：capture queue／maintenance scheduler | TASK-300 修改、添加、移动、删除、空 Base 等生成矩阵通过并获独立复核 | 真实 Unity 回调、活动 Full 并发源变化、每种维护动作和查询切换时序仍缺现场覆盖 | 先有完整构建／查询基线，再扩维护矩阵；不先扩充现场 runner 以替代产品集成 |

当前状态必须分开记录：

- [TASK-299](tasks/TASK-299-transition-field-check.md)：原版本有界恢复 → Full →
  fresh/caught_up 的真实直接 stdio 链路及独立产物复核 PASS；不是当前候选的重新验收。
- [TASK-300](tasks/TASK-300-resource-change-maintenance.md)：生成输入的生命周期矩阵
  PASS，包括普通 worker、完整库与失败旧代保留；不是 Unity 回调或规模证据。
- [TASK-304](tasks/TASK-304-material-window-live.md)：后续现场尝试 D 已 STOP，
  两次基线查询、零资源修改，gap 锁存；原停止状态和原始证据保留，不能续作健康基线。
  卡中早期“准备完成／未现场”段落属于早期准备快照，不覆盖该停止结果。
- [TASK-305](tasks/TASK-305-mutation-clock-domain.md)：本地时钟修复、100 项窗口控制、
  94 项 adapter 控制、Mono／.NET 双向 helper 探针、离线候选和独立审核 PASS；
  未安装、未现场。QPC 探针只证明所测时间 helper 的互通，不代表整条集成通过。
- [TASK-307](tasks/TASK-307-runtime-integration-baseline.md)：可维护离线入口、完整打包
  Editor 编译、独立 Unity Mono／.NET 实际 Journal／Recovery／ObservationStore 11 场景
  本地及独立窄复核 PASS，绑定 TASK-305 最终候选。不是原生回调、Full 或现场证据。

- [TASK-308](tasks/TASK-308-full-query-baseline.md)：固定独立输入、实际包源码校验、9个普通worker、四个成功完整/空代及query/codec完整payload本地和窄独立复核PASS。无named-pipe/MCP、原生Unity、freshness或ZT保证。

## 近期依赖与里程碑验收

主线依赖为 **E1 稳定产品边界集成 → E2 完整 Full／查询基线 → E3 有界 ZT**。
E4 自动维护沿 E1/E2 后推进；它的专用 AI 窗口不阻断只使用人工 Full 的 E3。
每个里程碑以可观察能力收口，不按补丁数、调用数或审核轮数划分产品阶段。

| 里程碑 | 必须完成的能力与验收 | 可复用基础／边界 | 结束条件 |
| --- | --- | --- | --- |
| E1 跨运行时集成基线收敛（已完成） | 核对现有 identity/time/schema/result/state/ownership 协议；校准真实入口构造器、方法签名与结果；用最终 Editor／Service package 跑最小可重复的 Mono ↔ .NET ↔ 磁盘记录／锁／关闭验证；覆盖正常、错身份／旧 schema、过期、失败退出 | TASK-307 实际恢复／准入／callback 边界及11场景、独立复核通过；复用 TASK-305 最终候选，无产品修补 | 按独立运行时集成范围收口；不扩为原生 Unity 或 Full 通过 |
| E2 Material／Animation 完整 Full 与查询（本地基线已完成） | 下节完整链路全部可核对；正常候选发布、旧 reader 稳定、cursor 失效拒绝、取消和失败候选保留；最小类型样本与最终包闭环 | TASK-308实际打包scanner/普通worker/publisher/query及窄复核通过；五DLL内嵌源checksum匹配当前源；直接query/codec不是传输入口验收 | 按本地基线收口；取消为预先信号、源漂移为worker前，未知执行中竞态及现场保证不外推 |
| E3 进入 ZT 有界 Material／Animation 测试 | 先只读评估候选 scope 的资源数量、单文件／总量、meta、类型分布和估计磁盘／内存／停机预算；选择符合已验收限制的代表性范围，再按实际现场授权执行人工 Full 与查询 | 不要求先接 Prefab／Scene、递归图、Enrichment 或全部自动维护；超限范围不能直接开跑 | 代表性受限范围结果完整、可解释、原代保留且清理归属明确；后续扩大范围需有数据支撑，不宣称整工程验收 |
| E4 真实资源维护矩阵 | Material／Animation 修改；代表性添加、移动、移出 scope、删除／空 Base；活动 Full 期间源变化与查询跨代；失败与取消保留旧代、无孤儿身份；如使用 AI 窗口还须 native save／callback／admission／successor 完整证据 | 以 TASK-300 的独立预期矩阵为基础，补真实 Unity 与当前包组合；先通过必要子集，再逐项完成其余能力 | 每项有输入／回调／完整代／查询／退出证据，缺项明列；不以单次 Material 成功代表整矩阵 |
| 后续扩展 | Prefab、Scene 等类型按策略接入；递归图、按需 Enrichment 按消费者需求实现；规模、性能、长期稳定和发布另验收 | 复用已收敛的输入、存储与查询底座；保持各层保证边界 | 不作为近期 Material／Animation 里程碑的隐藏前置 |

E1 的“稳定入口”是现有模块的少量可重复控制与最终 adapter 覆盖，
不是再建一层通用控制平台。优先使用有明确结果的既有产品入口；反射只用于
尚无合适公开入口的必要验证，固定并验证精确签名、参数及结果，不靠临场拼接猜测。
发现 API、时钟或打包边界问题时，在拥有该能力的任务内完成实现、调试、直接修复及
必要验证；不为每个修补另拆现场卡或另设审批。只有确实缺失的决策或新增重要外部
影响才按既有 workflow 处理，本页不增设授权规则。

## 完整 Full Rebuild 的交付定义

1. **输入边界**：项目／实例／config/profile 与 roots/excludes/type 集合一致；
   枚举范围内全部支持资源及 `.meta`，GUID 唯一、路径归属明确，源／meta 哈希与
   manifest 绑定；排除与不支持类型有明确计数，超限和漂移不静默截断。
2. **解析与聚合**：各资源 Provider 按正确策略产生 Base 事实、诊断与延期字段；
   expected/result/coverage 完全对应，全部必要资源可提交；去除已删／出 scope 的
   活跃身份，不留下无归属资源行。范围外引用按契约保存 unresolved 等状态，
   不把仍被记录的外部引用误称为孤儿资源。
3. **完整候选与发布**：候选的身份、schema、来源与逻辑内容校验成功，再原子切换
   generation；取消、坏输入、源变化、重复 GUID、预算耗尽、磁盘或发布失败均有终态，
   旧 active 与旧不可变代完整保留。候选失败不是部分结果“完成”。
4. **查询一致性**：status/get/search、分页和一跳引用读取同一已选 generation；
   已打开 reader 跨发布仍读其原代，失效 cursor 准确拒绝；完整资源集合、coverage、
   事实／诊断与源输入可对应。查询成功与 freshness 成功是两项不同保证。
5. **运行收尾**：预算可归因，取消／失败／退出释放自有 worker、bridge、锁、句柄和
   临时状态；保留数据有所有者与退役条件，清理失败单独记录，不能掩盖首因。
   实际安装包、代码、运行时和验收证据绑定，不能跨版本继承成功。

## 已核对的当前源限制与预算工作

本次仅做源码核对，没有测量消费者或执行测试。当前正式路径仍有以下边界：

| 项目 | 当前源事实 | 进入下一规模前的处理 |
| --- | --- | --- |
| 正式 Provider 输入 | 最多 128 个支持资源；单 source 1 MiB；单 meta 64 KiB；source 合计 32 MiB | 根据候选 scope 实际分布选择范围；要扩大限制必须验证解析、内存、磁盘及完整性，不直接改常量冒充扩容 |
| 正式 handoff | 固定 Material／Animation，Full-only、require-complete，parser concurrency=1；roots 和 excludes 各最多 256 项 | 依此解释“全部支持资源”；不套用其他实验 parser 的大文件能力 |
| Profile 与任务预算 | Formal Base 注册项显式选择 parser=1；底层 profile 的更大通用字节预算不覆盖上述 Provider 限制；任务 stop budget 与 profile 上限共同约束执行 | 分清资源硬限制、运行预算和性能目标；120 秒只是历史现场预算，不是普遍吞吐或完成承诺 |

源码定位：[Provider 常量](../Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlFormalBaseProducer.cs)、
[正式 handoff／输入检查](../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerFormalBaseBuild.cs)、
[profile 注册与预算](../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionExecutionProfile.cs)。
到实际候选和现场阶段仍需核对其绑定版本，不能把今天的源码事实代入另一旧安装。

## 下一任务与证据使用

当前 **跨运行时集成基线收敛（E1）** 已完成本地实现、验证及稳定快照窄复核。
**E2完整Full／查询基线** 已完成实际打包隔离本地验证及稳定快照窄复核。
**E3有界ZT规模准入准备** 已按 [TASK-309](tasks/TASK-309-scope-capacity-admission.md)
完成只读本地准备及窄复核：全Assets支持资源超当前容量，建议完整自然子目录41项
（33 Material／8 Animation），静态大小／GUID／浅层身份及哈希闭合通过。
当前安装较E1/E2候选旧，整体WARNING；语义解析、安装升级、scope转换、真实进程准入及
Full／查询仍未执行，不能视作ZT验收或freshness成功。本次不自动获得安装或Full授权。
TASK-310 已补齐目标 Unity 2022.3.47f1 的离线兼容 PASS 和候选升级方案；但现有
Scope Transition 明确拒绝已有 published Base 的 ZT，scope 现场暂 BLOCKED。需另设
published-scope-replacement 产品能力，保留旧代／读者及所有权后再进入现场。
TASK-311 已在隔离 harness 实现并验证该能力，独立窄范围只读复核 PASS：published
replacement 的 preview receipt、旧 active 保留、stale pointer fail-closed、显式新
Full baseline/profile reactivation 要求均已通过 13/13 focused fixtures；真实消费者和
现场仍未执行。下一步可准备新的现场执行卡，统一包含备份／安装、published scope
replacement、Formal Base 重新激活、一次人工 Full 和有界只读查询。

TASK-312 已获授权并执行一次备份、TASK-305 package/runtime 安装及 Unity 启动，随后
因候选不含 TASK-311 的范围替换 API 停止，现场状态 STOP/PARTIAL。scope/profile/Full/
Base 查询尚未执行；旧 active pointer 和三个旧 generation 文件保持。前置 MCP 握手
HTTP 404 后仍继续安装/启动的执行偏差一并封存，不宣称首异常停止合规或现场 PASS。
当前先由 TASK-313 在本地制作包含 TASK-311 的新候选并验证版本绑定；原安装额度已使用，
不恢复 TASK-312，不在该停止记录上重装或继续 scope/Full。

TASK-313 的新候选已通过分发清单、Unity 2022.3.47f1 全包 Editor 编译及三个精确 API
检查，独立窄复核 PASS，无 material finding。源码跟踪同时明确：旧 UI 仍用首次 scope transition 入口；
新 Apply 需要独占 Service lease，idle Service 也持有该锁，Supervisor 尚无已验证的
正常停服／静止／抑制重启入口。故 **候选本地通过与现场就绪必须分开**。下一项产品
工作应补齐正常范围切换流程（停服归属与终态、保持静止、绑定 preview/apply、失败
保留旧代、显式 profile/Full 要求及恢复 Service），在本地验证整个入口后再规划现场；
不以强杀 Service 或临场反射脚本替代产品生命周期实现。

TASK-314 已完成上述正常产品流程的本地实现与独立窄复核 PASS：UI 区分已发布 Base
与首次 scope 路径；绑定身份的正常停服、进程退出及独占锁检查、事务期间重启抑制、
取消／重载终态、提交后 readiness 恢复均已接线，不自动激活 profile 或触发 Full。
最终 focused controls 18/18，72 文件 Unity 2022.3.47f1 Editor 编译及生产 Service／
harness 构建通过，冻结393项无漂移。独立子进程证据覆盖 non-Base host 的停服、legacy
scope commit、新 binding 启动及 query transport；published replacement 为独立夹具，
formal host 新分支仅编译及共享准入验证，不能合并声称 formal end-to-end 或现场通过。
下一交付是包含这些 Editor **与配套 Service runtime** 的新分发及版本绑定校验；
TASK-313 候选不含本轮流程，不能直接作为更新后的交付。尚未打包、安装或开始新的
ZT 现场尝试，TASK-312 保持 STOP。完整收口见
[TASK-314 final closure](../.codex-artifacts/task314-scope-service-lifecycle/final-closure.md)。

TASK-315 已完成包含 TASK-314 Editor 与配套 Service runtime 的离线分发，并通过独立窄
复核。新候选为 `dist/0.3.0-preview.1-task315-scope-lifecycle`；runtime 为匹配源的
全新构建，旧 TASK-305/313 候选保持不变。72 文件 Editor 包、API／正常产品路由元数据、
runtime 源绑定和现有 Verify-Distribution 均通过。该候选尚未安装或用于现场；formal
host、原生 Unity/MCP、Full、freshness 和 ZT 规模仍未证明。下一步应单独授权安装与
现场准入，不得把 TASK-312 的 STOP 当作续跑。详见
[TASK-315 final closure](../.codex-artifacts/task315-scope-lifecycle-distribution/final-closure.md)。

TASK-316 在用户选择的外部 ResdbTest_0 安装 TASK-315，首次安装包装失败及 MCP 404
停止记录保留；经另行授权完成 package 绑定，用户重启 MCP 后的新只读准入及独立窄
复核 PASS。166 package／244 runtime 文件、21项保护文件及五个旧代、scope/profile、
owner进程与空待处理控制均已核对。五工具为注册存在与用户 Validate 确认，未做工具
调用验收；观察仍 unavailable。该片无 Recovery／Full／scope替换／资源修改，不能
替代 formal host 正常停服与范围替换闭环、freshness 或 ZT 验收。详见
[只读准入收口](../.codex-artifacts/task316-resdbtest-distribution-admission/readonly-admission-final.md)。

TASK-317 的范围替换现场准备在本地发现两项实际交接缺口，未改测试工程：保留旧 Base
导致新 config 的 formal host/worker 身份拒绝，旧 config producer 阻止新观察启动。
TASK-318 已修复并通过本地功能验证及独立窄复核：精确绑定范围交接凭据，旧 Base
只作为受验证的 predecessor 保留，新 scope 仍要求显式 profile／Full；旧 producer
归档退役且旧 epoch 保留。两个实际隔离 formal host、两次实际 Full、focused5/5和
相邻18/18通过，73文件Unity47编译及生产构建通过。r03一次250ms owner锁超时根因
未知，r04/r05未复现；不宣称可靠性或根因已修复。尚未打新包或安装，当前TASK-315
不含该修复；下一交付先制作匹配Editor/runtime分发，再规划新的现场变更。
详见[TASK-318收口](../.codex-artifacts/task318-scope-runtime-handover/final-closure.md)。

TASK-319 已将 TASK-318 修复制成新的匹配 Editor/runtime 离线分发，并通过独立窄
复核。候选为 `dist/0.3.0-preview.1-task319-scope-handover`；73个实际打包Editor源
引用编译、现有分发校验、五个生产程序集PDB源码绑定及完整清单均通过，旧候选保持。
首次缺离线依赖源及本地探针错误均保留。该结果只完成交付完整性，尚未安装到外部
ResdbTest_0，当前已安装的TASK-315不含修复；下一步是新候选升级及范围替换现场计划，
按适用授权推进，不恢复TASK-312。r03超时根因、原生Unity闭环、freshness及ZT规模
仍未由本轮证明。详见[TASK-319收口](../.codex-artifacts/task319-scope-handover-distribution/review-closure.md)。

TASK-320 已完成新候选升级与范围交接的本地执行准备及独立窄复核：安装wrapper的
8项语法／数据／文件操作夹具／候选清单检查通过，16项冻结文件匹配。拟议范围为
ResdbTest_0一次备份升级及正常关闭重开、Assets→Assets/ResdbSmoke、一次正常产品
Apply、Formal Base重激活、一次120秒预算Full及最多7次stored Base UI读取。尚未
访问目标或执行现场；此前仅安装／只读授权未包含这些新增效果，待一次合并决策。
不含Recovery／Retry／资源修改／ZT／freshness。详见[TASK-320](tasks/TASK-320-scope-handover-field.md)
和[准备复核](../.codex-artifacts/task320-scope-handover-field/review.md)。

TASK-320 经用户合并授权后，一次备份升级完成：1991项原文件备份、安装器exit0、
TASK-319 runtime/package回读与保护文件检查通过，安装证据独立窄复核PASS。用户
正常重开后，已有Unity MCP确认目标/版本/idle/ready且Console无error；首次正常
界面采集却返回`FrameArrived timed out`，按该attempt首异常停止，未重试或替换
操作路线。未改scope、未Apply/profile/Recovery/Full/查询/资源修改；完整重开后
静态保护准入尚未完成，不称整体现场PASS或产品失败。新版本保留安装、Unity正常
管理，未回滚或kill。详见[现场停止记录](../.codex-artifacts/task320-scope-handover-field/field-conclusion.md)。

TASK-321 单独只读检查确认窗口发现／accessibility读取可用，但截图超时；刷新选择
后置前调用也超时，有限恢复后结束。文字树只能识别面板，未暴露ResDB按钮，不能
据此可靠自动点击。没有产品输入、改状态或MCP调用；不推定ResDB失败或超时根因。
后续宜复用已安装TASK-319，以人工必要UI协助配合AI状态取证，重新独立执行剩余
scope/profile/Full/查询片，避免为辅助截图问题重装或修产品。详见
[TASK-321结果](../.codex-artifacts/task321-ui-observation-check/conclusion.md)。

证据工具自身的封装、超时、读取或安全检查拒绝，与产品解析／协议／发布失败分别
记录。工具缺陷不能给产品判 PASS，也不能在无产品证据时断言产品根因。
保留每次停止的首因、已用操作和状态；旧 attempt 不因修好工具而恢复。
本地验证使用各自可回收夹具，真实工程只在适用授权下访问；消费者路径、RunId、
generation、实例、进程身份与哈希继续放在产物，通用计划不固化这些运行值。

本页由 [TASK-306](tasks/TASK-306-engineering-baseline-plan.md)记录整理范围。
TASK-306 是文档重排；TASK-307/308 后续执行上述隔离本地 E1/E2 验证，没有现场动作。

TASK-310's original published-Base blocker was addressed locally by TASK-311, with focused
implementation and review PASS. TASK-312 exposed a distribution binding omission: the selected
TASK-305 candidate predates TASK-311. Local candidate correction is tracked in TASK-313;
the stopped TASK-312 field attempt does not establish ZT Full/query/freshness acceptance.
2026-11-13 [TASK-338](tasks/TASK-338-package-live-integration-plan.md) 本地规划已收口：可选包
源码seal22项通过，但现有task330 publisher/installer只支持一个core package记录，当前
release不含可选包，不能直接安装。已记录core release与optional package的哈希绑定及
现场顺序；下一步先确定独立bundle/installer contract，再做本地交付候选。Unity目前无需
打开；安装前关闭、安装后重开，现场发现/启用与MCP封装仍未授权或验证。


