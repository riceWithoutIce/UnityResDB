# TASK-349: Manual Material addition plan

## Closure

TASK-349 当前状态：`PASS_BOUNDED_MATERIAL_ADDITION / CLOSED_FOR_DECLARED_SCOPE`。
本次新增资源、自动 Incremental 发布链、五工具 fresh 读取及原资源/配置/runtime/旧代保护均已完成；新增 `.mat/.meta` 保留在工程中。证据冻结于 [MATERIAL-ADD-1794824016496-c51ee44f](../../.codex-artifacts/task349-material-add-attempts/MATERIAL-ADD-1794824016496-c51ee44f/Result.md)。后续 Animation 资源、整工程完整性、持续 freshness、性能或 release 验收均不由本卡自动开启，需单独定义范围和授权。
2026-11-16 TASK-349 已完成 Material 新增 smoke 验收：[MATERIAL-ADD-1794824016496-c51ee44f](../../.codex-artifacts/task349-material-add-attempts/MATERIAL-ADD-1794824016496-c51ee44f/Result.md)。结论 `PASS_BOUNDED_MATERIAL_ADDITION`：一次人工 Duplicate 产生新增 import/meta，callback→internal Incremental→published successor 链完整；coverage 2/2→3/3；六次串行核心调用覆盖五正式工具且均 `fresh/caught_up`；原资源、配置、runtime、历史 generation 保护通过。新增资源及 meta 保留。结论仅限本次 smoke scope、generation 和读取时点，不扩展为整工程、持续 fresh、性能或 release readiness。
2026-11-16 已获授权并人工完成一次当前 epoch Formal Base Full：[MANUAL-FULL-1794823418878-5fed1a55](../../.codex-artifacts/task349-full-baseline-attempts/MANUAL-FULL-1794823418878-5fed1a55/Result.md)。当前 queue `ae1af8b1-3f81-49c8-a31f-6f072e9350df` 建立 applied baseline，新 generation `8ae0dbcb-52de-451d-9400-214942b40ac4`；fence→prepared→applied、manifest、coverage 2/2、scope/profile/config 和 owner/producer 身份核对通过。随后一次 `resdb_status({})` 与一次原 Material `res_get_base(require_fresh=true)` 均为 `fresh / caught_up`，绑定同一 generation、receipt 和 epoch。结论仅限 `Assets/ResdbSmoke` 与两次响应时点；Material Duplicate 仍未执行。
2026-11-16 最新只读基线诊断已完成：[READ-BASELINE-ASSESSMENT](../../.codex-artifacts/task349-material-add-attempts/READ-BASELINE-ASSESSMENT-1794822681432-55fc7ec3/Result.md)。目标身份、路径、Unity版本、idle/ready及五工具通过；唯一 `resdb_status({})` 返回 `unavailable / baseline_required`，selected generation 仍为 `c2509614-2b63-46e9-a835-3060a726737e`，observed/applied 水位和 receipt 均为空。producer observing、head 水位 0、当前 queue `ae1af8b1-3f81-49c8-a31f-6f072e9350df` 与历史 post-Full queue 不同；同 queue `applied.json` 明确不存在。未执行 Duplicate、Full/Recovery 或额外查询。根据正式源码，缺 applied 是支持的 baseline_required 状态；自动维护要求匹配当前 active 的 applied generation，因此不能用资源新增建立初始 baseline。当前回到 `BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`；若要建立新 baseline，需另行授权一次 Full，不能以旧 Full 证据替代。
2026-11-16 当前现场进度：新功能口径已实施并通过54项离线检查与独立窄复核；目标会话工具、最新实例、路径/版本/idle-ready通过。随后before capture在initial_anchors遇WinError 2首停，core/arm/observer/Duplicate均0；缺失路径未记录，不能推断产品原因。[本次Result](../../.codex-artifacts/task349-material-add-attempts/FUNCTIONAL-1794821759226-7f90c151/Result.md)。未重试或追加目标读取。仅离线补精确失败路径及可选session_id记录要求，[当前源码与合同seal](../../.codex-artifacts/task349-material-add-plan/offline-failure-path-1794822192914688000/Result.md)，1项针对性生成检查通过。旧STOP不回填；仍BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN。

2026-11-16 当前功能验收入口已[离线完成并封存](../../.codex-artifacts/task349-material-add-plan/offline-functional-policy-1794821665100350000/Result.md)：13项采集、21项功能/发布链/查询、20项传输检查通过，独立窄复核通过；真实错误仍停止。仅离线证据，尚未现场新增。新现场接续使用此seal和[当前执行合同](../../.codex-artifacts/task349-material-add-plan/offline-functional-policy-1794821665100350000/source/EXECUTION.md)，不再使用历史60秒入口。

## 当前执行口径：功能验收（2026-11-16）

用户已同意将本切片改为适度功能验收，并授权继续落实。一次指定 Material
Duplicate 的既有授权持续有效，不因步骤推进重复申请；不增加 Full/Recovery、
重启、配置/包修改或其他资源操作。当前仍为 `BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`。

当前合同以 [EXECUTION.md](../../.codex-artifacts/task349-material-add-plan/adapter/EXECUTION.md)
为准；下面历史段落中的 15/30/60 秒门槛、16组/180秒、恰好六次核心调用、恰好一个
job/successor 及重复待授权描述均不再作为当前入口规则。旧证据和 STOP 原样保留。

- 耗时记录与进度观测分开；仅耗时不判功能失败，无进展标记 INCOMPLETE。
- 心跳按实际读取时标校验，不用全量采集结束时间误判旧样本；产品5秒健康标准不变。
- 原资源/配置/包/旧代保护不缩小；历史非active runtime保留完整摘要及前后字节核对，
  active安装和发布/查询证据保留原始字节，明确证据区别。
- 允许合法多个 callback/job/generation；核对完整因果/发布链和最终正确结果。
- 推荐六项核心读取覆盖五工具，允许必要额外串行只读调用，不以精确次数验收。
- 人工准备完成后一次明确指令，回复延迟不自动失败；不重复 Duplicate、不自动回滚。
- 目标会话统一执行现场，结束后集中复核；真实502/协议/完整性错误仍首异常停止。

此节记录当前政策；具体实现、自检及新seal结果在完成后补入。尚不证明现场通过。

## 历史记录（保留原始结论）

## Status

当前未来执行入口以[协作式 deadline 修订 seal](../../.codex-artifacts/task349-material-add-plan/offline-executor-deadline-1794819104048299800/Result.md) 为准：运行中截止、阶段耗时/读写计数、kernel 函数绑定复用及逐层单次 lstat 检查已完成；18 项新控制、69 项必要回归与独立窄复核通过。保护集合、完整清单/字节复核及 60 秒上限不变；不能中断已进入的 OS I/O，未证明现场性能改善或 60 秒内通过。修订后未重试现场，仍 `BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`。

最新使用 null-error 修订入口的身份阶段达到 `WAIT_BEFORE_CAPTURE`，冻结身份窄审通过；随后同一尝试 before capture 约 98.678 秒，在 `capture_duration_bound_60s` 首停。未建立有效 snapshot，核心/status、arm、observer、Duplicate 指令均 0。[最新停止记录](../../.codex-artifacts/task349-material-add-attempts/IDENTITY-NULL-ERROR-1794818022239-1f7e415b/Window-Result.md) 与 [封存规模统计](../../.codex-artifacts/task349-material-add-attempts/IDENTITY-NULL-ERROR-1794818022239-1f7e415b/offline-capture-scale.json) 保留；3,092 个已复制文件中 runtime 2,462 个、926,463,136 bytes，未记录阶段耗时，不能归因产品或声称完整capture通过。独立停止窄审通过。后续仅做离线运行中deadline/采集计时修复，不追加现场读取或重试。

后续由目标会话新建身份准入尝试，正式五工具齐全且可调用，最新选择 `ResdbTest_0@756321b28ad34287`；在 editor/state 解包处 `STOP_FIRST_ERROR`，因执行器误拒成功 payload 的 `error:null`。原始响应显示版本 `2022.3.62f3`、idle/ready，但未读 project/info，路径身份未完成。capture、核心调用、arm、observer、Duplicate 均 0。[该次 STOP](../../.codex-artifacts/task349-material-add-attempts/IDENTITY-1794816923418-b1b7f9f3/Result.md) 保留。仅用封存响应完成[离线解包修复及新 seal](../../.codex-artifacts/task349-material-add-plan/offline-executor-null-error-1794817268321119200/Result.md)，20 项 transport 回归与独立窄复核通过；新 revision 仅改 transport.py/transport_controls.py，不据此续跑或升级原 STOP。未来执行入口应使用新 seal，仍须全新现场准入；Material 未新增。

此前主会话尝试在用户明确授权后，于会话工具清单准入处停止：`STOP_ADMISSION_MISSING_FORMAL_CORE_TOOLS`。该主会话 `functions.exec ALL_TOOLS` 中正式 `mcp__unity_resdb__` 数量为 0；未列 Unity 资源、未读/选择实例、未读目标文件、核心调用 0、未提示或执行 Duplicate。不能据此推论 Unity 实例不可见。[独立尝试证据](../../.codex-artifacts/task349-material-add-attempts/ATTEMPT-1794816595568854200/Result.md)；独立只读窄审通过。以下 baseline 结论仅为历史限定证据，Material 仍未新增。

`BASELINE_VERIFIED / MATERIAL_ADDITION_NOT_RUN`。2026-11-16 已完成另行授权的一次人工 Formal Base Full，以及新的独立只读续验 `PASS_INDEPENDENT_READ_ONLY_POST_FULL`：限定 status 与 Animation `require_fresh=true` 各一次，均为 `fresh / caught_up`。这不是 Material 新增验收 PASS，不证明持续 freshness；Duplicate 仍未执行。Full 原 post 阶段的 `STOP_FIRST_ERROR` 原文保留，不能改写为不中断流程通过。完整证据及限制见下方“Full baseline and independent read-only continuation”。

早期本地准备状态为 `LOCAL_PREPARATION_COMPLETE / FIELD_NOT_RUN`：离线方案、新采集/校验入口和 49 项有效 fixture 控制已完成，独立复核限本地代码与证据。该阶段尚未进行后续现场 admission、核心调用或目标文件内容读取；早期路径边界 fixture 曾对目标路径做 reparse/存在性元数据检查，已修成纯词法保护常量和生成目录 mock，不能把早期 run 记为零路径访问。

- Parent: ENGINEERING_PLAN E4；TASK-347 B/C 已完成的限定 Full/fresh 证据。
- TASK-348 已用于历史停止证据，保留其编号；本卡使用未占用的 TASK-349。

## Execution Profiles

- Execution mode: main-session local preparation + read-only subagent history review and independent narrow review。
- Roles retain inherited model/reasoning；不声称取得不可见的 backend 配置元数据。
- 方案文档由主会话维护；本地 adapter 由单一 delegated Coder 写入独立目录，协议研究与独立审核只读。早期本地准备没有 Unity/MCP 或目标文件内容访问；后续现场基线由目标工程会话单一执行者采集。两类证据分开记录。

## Objective

为 E4 尚未完成的 Material 新增行准备一个最小现场方案：用户在已打开的目标 Unity 内执行一次原生 Duplicate，由真实 callback 驱动自动维护，再用正式五工具与正式磁盘记录验证 successor 和 fresh 读取。关闭的 Custom Tools 路线不参与。

## Historical baseline

| 切片 | 已有证据 | 未完成门槛 |
|---|---|---|
| [TASK-325](TASK-325-material-callback-chain.md) Material 修改 | 一次保存、callback、自动 successor，后续独立 fresh 读取 | 原不中断同桥门禁仍 STOP/PARTIAL |
| [TASK-326](TASK-326-animation-callback-chain.md) / [TASK-328](TASK-328-lock-contention-distribution.md) Animation 修改 | 326 零保存；328 保存一次、callback、internal Incremental、Complete stored successor、引用变化 | 328 final fresh 未提交，sharing violation 32 STOP 保留 |
| [TASK-331](TASK-331-material-addition-chain.md) Material 新增 | 旧方案本地验证完成 | 两次 admission 在复制前停止，零 CopyAsset |
| [TASK-347](TASK-347-freshness-next-field-plan.md) B/C | 2026-11-14 手动 Recovery/Full 后，限定 scope 的发布链和 fresh 读取通过 | 不证明当前 fresh、长期稳定或整个 E4 |

自动维护指 callback 引起的自动构建/发布；不得由 `Incremental` 标签推论已验收差分索引算法。worker request 的 `full/manual_full` 字段不能单独判断来源，应核对 lifecycle 的 `origin=internal`、`job_kind=Incremental` 和关联记录。

## Scope and authorization

- 用户“同意我们继续”及本卡后“继续”承接已对齐的离线准备：读取仓库源码/历史证据、编写方案与本地 adapter、范围内自检、修复和审核；本轮不进入现场。
- TASK-331 旧 addition 授权及历史 STOP 原文保留，不因新卡号撤销或复用旧尝试预算。本卡人工路线的路径/交互方式与旧方案不同；现场前须明确当前执行范围，不能把本卡当作授权。
- 未来目标只限 `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`、Unity `2022.3.62f3`、Formal Base、`Assets/ResdbSmoke`、Material/Animation。当前状态须重新核对。
- 未来 sole resource effect：一次 Unity Project 窗口 Duplicate，源 `Assets/ResdbSmoke/SmokeMaterial.mat`，目的 `Assets/ResdbSmoke/SmokeMaterial 1.mat` 及 Unity 生成的 `.meta`。目的 source/meta 任一已存在就停止，不改用其他名称。
- 直接保留默认名称，不再 Rename/Move；不写磁盘复制脚本、不生成 meta、不用 execute_code、旧 native query driver 或 `resdb_automation_v1` 代办。
- 现有资源和 meta、scope/profile、包/manifest/lock、注册、发布物、旧 generation、其他 Unity 工程及已有 dirty state 均保护。正常维护的 journal、队列、job、active/applied 等变化单列为预期运行时增量，不能要求全部 runtime 字节不变。
- 不启动/重启/杀 Unity 或 Service，不换端点、不重连，不做显式 Full/Recovery、Refresh/Reimport/SaveAssets fallback、安装、删除或自动回滚。
- 上述“未来 Material 新增路线”与后续另行授权的 Full 基线分开：一次人工 Full 已完成并发布，独立只读续验已结束，该预算不再使用。不会因本次文档收口再执行 Full/Recovery 或进入 Duplicate；Material 新增须另行明确一次资源变更范围并重新准入，历史 fresh 读取不充当未来准入。

## Hash-layer admission contract

现场准入必须把三层摘要分开保存和比较，不能把同名或相似字段直接等式化：

1. `UnityResDBSettings.SettingsHash` 是 Unity 运行时计算的权威设置摘要；
   `ProjectSettings/UnityResDBSettings.json` 是设置输入文件，不要求自身含有
   `SettingsHash` 字段。现场应使用正式 External project binding 记录中的
   `settings_hash` 作为已生成的权威摘要记录，并在存在另一份 External
   configuration 摘要时只与同层 `SettingsHash` 比较。
2. External project configuration 的 `ConfigurationHash` 是兼容投影摘要，
   其投影包含 `SettingsHash` 但不等于它；正式 status 的 `config_hash`、
   producer/head/owner/command 身份以及 Formal manifest scope hash 应与该
   `ConfigurationHash` 绑定。
3. worker `attempt_settings.settings_configuration_hash` 使用专用算法，
   单独校验，不能直接与 status `config_hash` 比较。

因此，`project.json.settings_hash == resdb_status.config_hash` 不是协议要求；
该比较会产生错误的配置漂移结论。同样，不能因为固定设置 JSON 没有
`SettingsHash` 字段就判定 hash 层未知；它只保存设置输入。准入只能在各自
字段来源、算法和绑定关系均明确时继续。该合同依据 `UnityResDBSettings.cs`、`ExternalControlStore.cs`、
`ExternalControlProtocol.cs` 和 `ProductionProjectService.cs` 的 Formal 路由实现。

## Proposed future sequence

以下是未来现场方案顺序，不是本轮执行指令；本地准备已完成，第 1 步前仍须对齐现场范围与授权。

现场执行方式也须在下一次准入前离线固定：正式工具元数据与调用使用 `functions.exec` 的 `ALL_TOOLS`/`tools`，Node REPL 仅用于文件读写、哈希和数据处理；不动态编译字符串。资源返回先完整封存，再区分 JSON 字符串、resource `contents[].text` 和 tool `structuredContent.result` 包装层。旧 helper 不直接重跑；本次通过的 Node 基线采集不等于原人工 Duplicate observer/完整保护流程已重新准入。

1. 建立新的独立 evidence root，固定本次调用和等待预算。先列 unityMCP 资源、读最新 instances，仅选完整 `ResdbTest_0@最新hash`；读 editor/state 和 project/info。目标缺失、路径/版本不匹配、非 idle、工具不足或 HTTP 502 均停止；不选 CodedbTest_9，不沿用旧 hash。
2. 确认正式 `unity_resdb` 恰为五个允许工具，并用只读本地身份/配置/owner/lease/producer/queue/active/head/applied 记录交叉绑定固定 ResDB bridge；Unity 的 active-instance 选择不等于切换 ResDB bridge。只靠 project_id、Editor ready 或历史截图不能证明 Ready/profile/fresh。
3. 只读 before：保护文件及旧 generation 清单/hash、原 source/meta、目的不存在、无 pending Full/Recovery/mutation window、同 epoch producer observing、owner 描述符 `leaseState=active` 及当前 heartbeat/身份、安装绑定、完整 Base/coverage/语义、observation 链和 applied baseline。owner 只读证据不等于取得或探测真实 lease 锁，不打开 `service.lock`；健康完整性和 fresh 任一缺证均不复制，不自行恢复。只读访问已发布数据库须避免锁冲突；不运行旧 helper 作试探。
4. 执行下表第 1 个 status，一次成功且当前完整 freshness 为 `fresh/caught_up`，与 before 的 generation/epoch/receipt 对齐后才准入。基线须恰含原 Material/Animation 两个支持资源，原 GUID 与当前 source/meta/DB 对应；scope 内其他类型排除项完整比对。历史 generation/epoch/hash 不作当前准入常量。
5. 在准入窗口内提示用户只选择源 Material，在 Project 窗口执行一次 Duplicate；不改名、不保存其他对象。记录人工动作前后时间及用户确认，并以已启动的前台 observer 保留实际新 source/meta 和发布记录。before capture 结束后 30 秒内开始第 1 次 status，完成后 15 秒内生成 evidence-only arm；用户动作及确认均限 arm 后 60 秒。若用户延迟导致窗口失效，停止该尝试，不以重复 status/重复点击延续。完整未来命令及人工回执格式见 [adapter README](../../.codex-artifacts/task349-material-add-plan/adapter/README.md)，本轮未执行。
6. 有界只读观察已有自动任务，预算固定为最多 180 秒、16 组观察；正常 queued/running 是等待状态，错误、gap、拒绝、身份漂移、额外资源变化或超时立即停止。不得用循环 status 查询等待，也不重复读取已失败工具。
7. 归档正式 callback journal suffix、producer/epoch head、request/lifecycle/result、source manifest、fence/prepared/applied、active pointer 和完整 successor。证明新增路径的真实 import、同 producer/queue epoch 的序列/chain 及 observed/applied 水位、parent→successor、internal Incremental 来源和完整发布；新 GUID 由实际 meta 绑定到 manifest/DB/查询。至少一个目的 import；无其他路径 import/delete/move。预期一个自动 job 和一个 successor，额外 job/代际变化不直接通过。缺失或已清理的必需记录不以猜测补齐。Formal Base 的 RunFormalAsync 不经过旧 ImportQueueV2 / incremental-v2 intent/outcome，后者不是本路线必需记录，也不能替代正式链。
8. 第 2–6 个核心调用严格串行，完整响应立即落盘，每份调用后用 `validate.py call` 通过才提交下一份；均在 after capture 结束后 60 秒内完成。最后只读 closeout capture 校验保护/epoch/head/applied/active/外部包/旧代与身份，不追加产品调用。独立审核仅使用冻结证据，不增加现场调用。

### Core call budget (proposed: six)

`resdb_status` 无 `require_fresh` 入参，必须检查响应中的完整 freshness。其余均显式 `require_fresh=true`；保持当前正式 schema，不使用 native/IPC query wrapper。现场前复核 schema，漂移即停止，不静默改参数。

| # | Tool | Arguments / oracle |
|---|---|---|
| 1 | resdb_status | `{}`；fresh baseline，before identity/generation/coverage/epoch/receipt 一致 |
| 2 | resdb_status | `{}`；完整 successor，fresh/caught_up，与归档 publication/observation 一致 |
| 3 | res_search_base | `{"query":"Assets/ResdbSmoke/","limit":200,"require_fresh":true}`；完整预期集合，无 next_cursor |
| 4 | res_get_base | `{"guid":"<实际新meta GUID>","require_fresh":true}`；Complete、新路径/hash、所有 Base 字段/诊断/deferred |
| 5 | res_base_dependencies | `{"guid":"<同一新GUID>","limit":200,"require_fresh":true}`；逐条 GUID/FileID/relation/field/source/target_state，无 next_cursor |
| 6 | res_base_references | `{"guid":"4d12663847ed4c4ead9e78989b0d1d52","limit":200,"require_fresh":true}`；White 反向完整逐字段匹配，target_in_base=false，无 next_cursor |

在严格两资源基线与旧关系均匹配时，候选预期为 coverage 3/3、新 Material 依赖 2、White 反向 3。这些条数不是 oracle 本身：由独立 pinned 源/关系预期和新 before 校验后形成期望增量，不把实际 after 当作期望。旧资源 source/meta/语义不变；四张 formal result/fact/diagnostic/deferred 表无 orphan，assets GUID 集合严格等于支持资源；完整 manifest/identity 集合明确排除 Smoke.shader 和 White.png 的 Base 索引，before 四条/after 五条完整核对 path/GUID/class/state/scope_root/source-meta 长度/行数/哈希，旧代保留。这里不声称审核了无关 DB 表。非预期 baseline 停止，不现场改矩阵。

### Manual evidence limit

人工 Duplicate 不提供 AI 原生调用回执，也不能证明与复制原子绑定的最后一刻 guard。证据仅为准入快照、用户动作记录和实际 source/meta/callback/发布链；不能报告执行过 `AssetDatabase.CopyAsset` API、AI mutation window 或同桥原生 gate。

Unity Duplicate 是否改写 Material `m_Name` 尚未现场确认。新 helper 须提前固定仅允许两种输入：原 source 字节完全复制；或仅 `m_Name` 从源名改为准确的新 basename `SmokeMaterial 1`，其余字节不变。新名称/source hash/所索引字段的期望由独立规则生成，不能运行后放宽。任何其他序列化差异 STOP 并保留新资产，不回滚或补操作。

## Local preparation completed

- [x] 新 `capture.py` / `protocol.py` / `validate.py`，不导入或执行旧现场 helper；generation/build epoch/owner/observation 动态绑定，原生 copy 回执与旧目的路径已剥离。
- [x] 完整保护 target Assets/Packages/ProjectSettings/.codex/runtime/config/profile 与旧 generations；工程外核心包由显式登记、manifest 字面匹配及完整 external byte inventory 保护，optional embedded 包由 Packages inventory 保护。合法 runtime 增量单列；不打开 service.lock，raw 共享读复制 SQLite 后仅在证据副本打开。
- [x] 固定人工 60 秒窗口、前台 observer 至多 16 组/180 秒、逐次核心 envelope 校验、查询 60 秒预算与必需 closeout；缺字段、gap、错代、新 job failure、读错误均拒绝且首异常后不追加读取。
- [x] 归档 source/meta/oracle 与真实 TASK-343 serializer 对照；49 项真实函数正控/变异负控覆盖完整 before/after/name-only、GUID、freshness、epoch、发布源、scope/seal、完整排除集合、DB orphan、保护、分页、人工过期、raw capture/observer/外包/closeout 与首 I/O 错误停止。
- [x] [本地 Result](../../.codex-artifacts/task349-material-add-plan/adapter/Result.md)、[源码/结果 hash 清单](../../.codex-artifacts/task349-material-add-plan/adapter/controls/stable-manifest.json)、[独立 adapter 复核](../../.codex-artifacts/task349-material-add-plan/adapter-review.md) 已封存。本地准备完成不等于现场 admission；下一步仍按实际授权核对最新目标、工具、健康状态及不变资源前置。

## Stop, ownership and acceptance

- 首个工具/协议/完整性错误立即停止该新尝试，保存原始错误，不重试/重连/换端点/追加产品调用；新授权尝试使用新 evidence root。历史 STOP 不回填。
- 复制前停止不创建资源。复制后停止保留准确路径/meta/GUID/已知终态，记录 target ownership 与待处理缺口；新增资源由 ResdbTest_0 持有，供后续单独 E4 move/delete，不自动删除。无首异常后追加的现场探查；仅封存已采集数据和已有人工确认，未知项明确保留。
- 通过本卡仅说明离线方案及准备缺口明确；通过未来新增切片还需真实 callback→自动完整 successor→fresh 核心读取、原资源/旧代保护和独立复核。其他 E4 行、长稳、性能、整工程和发布不随之通过。

## Verification / Result

2026-11-16 本地核对 TASK-325/326/328/331/347、正式五工具历史 schema 和 callback/维护源码；修正 TASK-347 两个跨仓库证据链接，并补充三层 hash 准入合同。未运行目标 helper、产品代码、构建或测试；纯方案改动只做链接/内容检查及独立窄审。独立审核结论见 [review](../../.codex-artifacts/task349-material-add-plan/review.md)。

后续用户“继续”推进本地 adapter 实现及负控。源码核对修正了初版 queue/intent/outcome 泛称：ProductionProjectService 的 Formal Base 分支直接进入 RunFormalAsync，以正式 observation pending/caught-up 状态驱动 SignalFormalBaseMaintenance；未经过旧 ImportQueueV2。初版审核记录及 hash 保留，不能作为新 adapter 的审核证明。

开发自检保留：初版 26 项 controls 中多项仅直接抛预设错误或在错误前置条件上退出，不构成声称的负控覆盖；旧 `run-1794795671821162700`、`run-1794795705585641300`、`run-1794795848628069600`、`run-1794795921237023400` 的 PASS 标签不作为本次验收证据。已以真实 before/after 完整生成样本、实际校验函数及准确拒绝码替换；失败与纠正过程保留，不回填历史输出。

最终有效本地 run：`generated-fixtures/run-1794797268241554800/result.json`，49/49，SHA256 `0792a5c859e9b5638ea57f0daac2e72cac760ad70ff062fe8c12732f5ef83142`。证据类别 `GENERATED_FIXTURE_WITH_ARCHIVED_SOURCE_BYTES`，`PASS_LOCAL_ONLY`。具体命令是 `python .codex-artifacts/task349-material-add-plan/adapter/controls.py`；会建立新本地 fixture run，不调用现场。通过后未扩大测试或执行安装/产品修改。初版方案 review 与修正版 adapter review 独立保留。

### Full baseline and independent read-only continuation — 2026-11-16

1. [Full 前准入](../../.codex-artifacts/task349-full-baseline-attempts/ATTEMPT-V3-REVIEWED-1794812914230-01c2ceab/Result.md) 达到 `WAIT_MANUAL_FULL`，声明 scope 为 `Assets/ResdbSmoke`，Material/Animation，profile `formal_base/1`，原支持资源 2 项。244 项 runtime manifest 文件逐项长度/hash、已知旧代及末尾守卫通过；这是该次采样，不是持续状态保证。
2. 用户手动 Full 一次，配置停止预算 `120000 ms`，约 2 秒发布 successor `c2509614-2b63-46e9-a835-3060a726737e`。随后执行器误对 snake_case coverage 排序求摘要，在 `prepared_coverage_digest` 首停，核心 post 调用为 0。[原 PostFull STOP](../../.codex-artifacts/task349-full-baseline-attempts/ATTEMPT-V3-REVIEWED-1794812914230-01c2ceab/PostFull-Result.md) 保持不变；其他历史准入 STOP 亦不回填。
3. [离线归因](../../.codex-artifacts/task349-full-baseline-attempts/OFFLINE-COVERAGE-DIGEST-1794814169918/Result.md) 的 8 项控制通过：正式摘要使用默认 `System.Text.Json.SerializeToUtf8Bytes(FormalBaseCoverage)`，PascalCase 属性按声明顺序、无结尾换行；不能用 sorted snake_case wire/result JSON 代替。封存 audit 的内部 coverage 与显式内部字段投影均得到 `e6d92137190bfde9e52fbd040be96c42a86525888f0284d0c88a15c6607409c0`，与 prepared 完全一致，旧错误摘要亦复现。因此该差异归于执行器校验，不据此修产品或重复 Full。JavaScript 重算只验证本次具体 ASCII 数据，不宣称通用 .NET serializer 等价。
4. 后续新建独立证据根执行[只读续验](../../.codex-artifacts/task349-full-baseline-attempts/READ-POST-FULL-1794814341069-06fc8ca1/Result.md)，结论 `PASS_INDEPENDENT_READ_ONLY_POST_FULL`。刷新最新 Unity 身份、路径、`2022.3.62f3` 及 idle/ready；57 个指定保护文件（含 8 份 source/meta、36 份旧 generation 固定文件）与 before 相符，successor active/manifest/数据库原字节及 applied/fence/prepared 与原 post 封存相符。producer/head、owner 当前心跳、指定 pending/mutation/gap 和 service 终态守卫通过。
5. 守卫后仅串行执行一次 `resdb_status({})`、一次原 Animation GUID `69d0a4f6256c41d7be0674095f08d181` 的 `require_fresh=true` get；[status 完整响应](../../.codex-artifacts/task349-full-baseline-attempts/READ-POST-FULL-1794814341069-06fc8ca1/31-status-envelope.json) 和 [Animation 完整响应](../../.codex-artifacts/task349-full-baseline-attempts/READ-POST-FULL-1794814341069-06fc8ca1/32-animation-fresh-envelope.json) 均为 `fresh / caught_up`，绑定该 successor、同一 applied receipt `3e098e1d1ff8730f8520a69abcddb01341d185c41fd0dd76e7829e917bf9e2a8`、producer/queue epochs 及 editor session；observed/applied 均为数值 `0`，Animation 为 Complete。第二次响应后没有追加现场读取。

限制：这是一次 Full 发布加另一次独立只读续验，不能合并为原不中断 post 流程通过；fresh 结论仅覆盖上述响应相对持久化 Unity import callbacks 的快照。续验未重读全部 runtime 内容，只有 runtime pointer/manifest/ownership/launcher 与 before 相符；57 个指定文件一致不等于全部工程文件不变。owner 仅描述符证据，未探测 OS 锁或真实 lease；采样非原子，未知目录未枚举。legacy coverage watermark 仍为 `not_observed`，不用它证明 fresh。不扩展为 Material 新增、整工程完整性、持续 fresh、性能、长稳或发布就绪。

### Offline executor refresh — 2026-11-16

用户对齐下一阶段后授权继续离线固定执行入口，本轮未进入现场。当前入口合同见 [EXECUTION.md](../../.codex-artifacts/task349-material-add-plan/adapter/EXECUTION.md)：正式工具仅由 `functions.exec` 派发，原始响应先封存再解包；Node REPL 不代发工具，资源与核心工具响应层分开。

adapter 从新 before 的 project 配置按正式兼容投影重算动态 config_hash，贯穿 DB、producer、seal、manifest、query、freshness 和 lifecycle，after/closeout 与 before 固定；worker settings 使用独立算法，coverage 保留 PascalCase 声明顺序及已验证 ASCII 子集。特别说明：Formal descriptor 中名为 `settings_hash` 的字段实际装入 ConfigurationHash，不能改为 Unity SettingsHash；本轮早期归因中对字段层级的误判已由正式源码和封存 Full 纠正，未据此改错比较关系。

人工回执采用 instruction→confirmation 的保守界限，不伪造点击时间；新增 receipt 校验入口在核心第 2 次调用前检查，新 GUID/实际 callback suffix 证明新增先于终态采集，允许用户确认稍晚于自动发布。原 60 秒人工窗口、16 组/180 秒 observer、六次串行核心调用和首异常停止边界保留。

最新 [69 项 adapter 控制](../../.codex-artifacts/task349-material-add-plan/adapter/generated-fixtures/run-1794816328274881900/result.json) 与 [15 项 transport 控制](../../.codex-artifacts/task349-material-add-plan/adapter/generated-fixtures/transport-1794816001721188200/result.json) 均通过，证据仅为生成样本/封存响应/源码核对。历史 49 项 run 及 stable-manifest v2 原样保留，只对应旧版本。worker effective-profile 摘要仅核对 request/result 一致性，未重实现其算法；本轮不证明现场准入、资源新增、当前 fresh 或完整 E4。

当前入口源码副本、摘要及两项独立窄复核结论已[独立封存](../../.codex-artifacts/task349-material-add-plan/offline-executor-1794816486585151100/Result.md)，verification.json 绑定对应 69/15 控制结果；本地修正和历史失败均不改写为现场证据。

Next: 基线准备阻断已在限定历史证据中解除，新的执行入口离线固定已完成。下一独立现场范围拟为用户一次 Duplicate `Assets/ResdbSmoke/SmokeMaterial.mat` → 默认 `SmokeMaterial 1.mat` 及 Unity 生成的 meta、自动维护及六次核心读取；仍须另行明确该资源新增范围并重新 admission。当前不发出 Duplicate/GO 指令，不重跑旧 helper，不提交资源修改或 Full/Recovery 请求。任一新尝试首异常仍封存停止。
