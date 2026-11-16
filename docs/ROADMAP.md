# UnityResDB 路线图

> **当前工程计划（2026-11-11）：以 [工程基线计划](ENGINEERING_PLAN.md) 为准。**
> 近期目标是 Material／Animation 完整构建与查询基线，下一任务为跨运行时集成基线收敛；
> 人工 Full 的有界大工程路线不以完整自动维护为无条件前置。
> 下方原第 0 节及后续阶段记录保留为 **2026-11-04 历史快照**，其中“当前／下一步”
> 不覆盖新计划，也不新增现场授权。

> 当前开发主线为外部源解析 → 完整 Base → 不可变快照发布 → 只读查询，
> 详细语义按实际需求另行增强。首批正式类型为 Material / Animation。
> 项目总体状态以 [当前进度](PROJECT_STATUS.md) 和下方第 0 节为准；历史图契约、
> 默认路线及性能实验不自动代表新 Base 路线已交付。

本文只记录通用产品边界、阶段和验收方法。具体消费者名称、资源路径、运行 ID、
哈希、进程或实例身份、端点和现场性能数据不进入版本库，统一保存在忽略的
`Library/ResDB` 报告或外部验收记录中。

## 0. 当前总体进度（2026-11-04）

最新增量：[G片诊断v2分发](tasks/TASK-189-g-heartbeat-diagnostic-distribution-20261104.md)
已通过本地离线候选清单和生成MCP控制。首次在线NuGet下载超时单独保留；新候选绑定
F片88项诊断/31项观察回归，不调整五秒阈值或gap拒绝。用户同意后已完成备份安装：
安装后wrapper漏算ownership文件的STOP保留，精确只读核对后沿用原授权仅补完package
指针，无重装或现场调用重试。新启动10秒观察通过后，v2记录producer心跳未推进
超过五秒而STOP；Service当次仍约240ms采样。原Base/输入/历史诊断保持，新增真实
调用/Full/worker均0；下一片先定位Unity端心跳路径停顿，freshness仍未通过。

[H片producer诊断](tasks/TASK-189-h-producer-heartbeat-diagnostics-20261104.md)已实现：固定
阶段/间隔及前次Tick上下文、实际entry身份和新建/复用三态，异常同epoch首次落盘。
95项producer检查、31项观察回归、88项Service诊断回归及18项Heartbeat配fixture分支
控制通过；66源Unity实际引用静态编译与正式配置构建通过。开发失败与修正均保留。
仍保留原五秒和gap锁存，不以后台线程存活替代import callback进度；未分发或重开
现场尝试，G的STOP及freshness未验收状态保持。下一步先准备新候选和有界现场卡。

TASK-189 I 已完成绑定H源码的新候选本地校验（152 package/244 runtime，无Harness）、14次
生成SDK/8次fake-pipe及采证组件离线控制；producer/Service诊断原文保留、完整worker
起点和精确ownership均有对应控制。真实baseline、身份pins、phase gates和安装包装尚需
获准后静默生成，完整现场admission并未完成。新安装/有界现场范围待确认，G仍STOP；
不把本地分发或工具fixture视为freshness证据。

I片后续获授权并完成一次备份安装、用户正常重开。新启动尚未完成10秒推进窗口即因
新Service gap停止；Service仍及时采样，producer诊断记录update入口间隔超过五秒，
而心跳Tick内部阶段耗时较短。证据缩小到Unity回调未及时执行，具体暂停来源未定。
晚到诊断另行封存；无新增工具调用/Full/worker，原Base/输入/旧诊断及完整worker集合
保持，自有观察器已退出。下一步先对齐update暂停的观察契约，不自动续跑、清gap或
放宽五秒阈值；freshness及自动维护仍未验收。

[J片显式恢复草案](tasks/TASK-189-j-explicit-observation-recovery-proposal-20261104.md)提出
保留原失效规则，增加同进程显式新epoch及后续人工Full的恢复路径，先补可用性缺口。
该阶段仅源码分析和方案文档，没有产品或现场操作。

用户随后同意[J本地实施](tasks/TASK-189-j-observation-recovery-execution-card-20261104.md)，
显式入口、Service调度屏障和Editor一次性新epoch已接线，恢复在线后仍要求用户Full。
119项恢复控制/31项观察回归、3次生成普通worker及67源Unity引用静态编译通过，正式
Service构建通过；锁竞争、部分写入、重放/过期、重启和历史回执已覆盖。未安装或新增
现场调用，下一步准备新候选；现场恢复和freshness仍待独立验收。

[K片恢复候选](tasks/TASK-189-k-recovery-distribution-and-live-card-20261104.md)已通过本地
离线分发：154个package文件/244个runtime清单项、14次生成SDK/8次fake-pipe控制，
J源码与新候选精确绑定，原dirty及无关文件保持。现场提案限定一次安装/正常重开、
一次显式恢复、新epoch另行人工Full及四调用；当前未获该新增范围授权，未访问消费者。
下一步先确认现场范围，并在任何外部变更前完成恢复gate/driver适配及当次pins；
旧STOP不续跑，新epoch新gap立即停止，不以本地候选或Service Ready替代freshness。

K范围已获授权并完成正常退出确认、34项备份和一次安装，363项保全及原代保持。
离线恢复/观察/驱动/安装工具及29项实际配置pins核对后，只读观察器已就绪，等待用户
正常重开；本次查询、显式恢复和Full仍为零，现场恢复与freshness尚未通过。

项目处于“工程底座和首批 Base 真实闭环完成，产品能力继续完善”阶段。
原目标仍是资源搜索、依赖与反向引用及可持续维护的工程索引；按 GUID 读取 Base
是当前基础交付，不能据此宣布整个产品完成，也不按任务编号或历史 PASS 数估算完成百分比。

| 主线 | 已有交付 | 当前边界 |
| --- | --- | --- |
| 工程底座 | 项目隔离、Service/Worker 所有权、绑定、安装、预算及退出机制 | 各阶段证据有自己的源码和运行范围，不等于全部异常/长期运行已验收 |
| 资源策略 | Material / Animation 的引用边界、身份、诊断及延期描述；生成和封存真实样本验证 | 其他类型的新 Base 接入与部分特殊引用真实覆盖尚未完成 |
| 正式存储与发布 | 既有单写入器、完整候选、身份/内容校验及原子 generation 发布 | SQLite 原生 user_version=5 与正式 Base schema_version=1 分别承担职责 |
| 首批真实链路 | 窄范围两资源构建、发布、Unity status/get_base 和正常退出通过 | 不代表整工程、真实 MCP 消费、freshness、性能或发布验收 |
| 首个 Base 消费入口 | TASK-187 目标 AI 注册工具五调用与独立协议验证分别通过；readiness 窄修复及用户截图确认 | 只覆盖现有两类型 Base；无 freshness 维护、长期稳定性或其他查询能力验收 |
| 产品查询 | TASK-188 搜索、公共分页及一跳依赖/反向引用已实现；消费者升级、窄范围实际协议12调用、三项用户UI及目标AI五工具12调用分别通过；v2保留、旧入口拒绝 | 真实覆盖仍为原两资源；没有递归图、整工程规模、性能或 freshness 验收 |
| 持续维护与规模 | TASK-189 A更新/替换、C观察/确认/v4核心及C2普通host单次正常生命周期生成控制完成 | 未做真实Unity捕获/维护、重启/kill crash现场；代表性规模、性能及长期运行仍需单独验证 |
| 按需增强 | 职责及延期数据已有设计和存储能力 | 无增强执行器交付，不用增强补齐基础引用缺失 |

首个 Base 消费入口与使用状态已按有界范围收口；建议后续完善必要类型、图查询和持续维护，
之后逐步扩大代表性规模验收。增强由具体消费者需求驱动。后续顺序是规划，
不构成已完成状态或真实工程操作指令。详细缺口和证据层级见 [当前进度](PROJECT_STATUS.md)。

[TASK-188](tasks/TASK-188-execution-card-20261103.md) 的冻结契约已完成开发与隔离验证，
随后按[现场执行卡](tasks/TASK-188-distribution-and-live-acceptance-20261103.md)完成本地
升级、窄范围协议及用户UI检查；目标AI新五工具12调用也已通过，保存的完整响应、调用
计划及前后保护证据经离线复核一致。本任务按有界范围收口；整工程性能、freshness、
长期稳定性和正式发布验收仍未完成。

下一阶段已形成 [TASK-189 更新与 freshness 提案](tasks/TASK-189-formal-base-refresh-freshness-proposal-20261103.md)：
先验证隔离小范围的完整候选替换正确性，再处理观察/确认、实时 freshness 与自动维护。
用户同意后，[A片](tasks/TASK-189-a-refresh-execution-card-20261103.md)已完成隔离小范围的
10组控制/17次实际普通worker执行，验证更新、旧代保持及空Base，现有产品无需修复。
[B片](tasks/TASK-189-b-observation-confirmation-contract-20261103.md)现已完成观察epoch、
外置发布应用凭据、查询A/B稳定性及v4证明包装契约设计，仅文档收口。
[C核心](tasks/TASK-189-c-maintenance-execution-card-20261103.md)现已实现观察/发布确认、
合并Full调度和五操作v4证明，并通过本卡记录的生成控制；旧v2/v3保持原契约。
该结果不等于完整Service循环、真实Unity捕获、实际安装、现场自动维护或长期/规模验收。

[C2生成host](tasks/TASK-189-c2-generated-host-lifecycle-20261103.md)随后另完成1个普通
Service、5个普通worker/4代及11次实际v4 pipe控制，验证单host自动合并、暂停/恢复、
失败保持/同head抑制、新epoch基线和正常退出；4库及导出摘要经离线开发自检。
没有产品修复或真实工程操作；重启、kill crash、真实捕获/维护与分发现场仍需后续验收。

[D片执行卡](tasks/TASK-189-d-distribution-live-maintenance-20261103.md)已冻结并完成本地
不可变候选与生成SDK验证。D1–D4获授权后已备份并安装，用户确认Ready及注册正常；
D2首次准入因启动首心跳超过5秒、producer锁存gap停止。实际工具调用/Index/新增worker
均为0，探针未创建，原Base及保护文件保持。需先解决启动观察边界，再继续现场维护；
当前不代表freshness验收通过，首失败及观察器文件竞态分别留证。

随后获同意的[启动观察窄修复](tasks/TASK-189-d-startup-observation-repair-20261103.md)已完成
源码、隔离维护/查询、Editor静态及观察器离线验证；新不可变本地候选校验通过。真实
升级已在用户正常退出后完成备份与安装，现等Unity重开重新准入；现场freshness尚未
通过，运行期gap契约未放宽。退出观察容量停止与当前退出快照分别留证。

新启动观察准入已通过，协议第一调用因驱动参数与status工具schema不符而停止。
[驱动及计划修正](tasks/TASK-189-d-protocol-plan-correction-20261103.md)已离线通过，真实
累计13次调用预算已获确认。新尝试2调用通过，唯一显式Full已发布新代并生成applied；
文件绑定和封存库原资源对比通过。取证读取异常后协议停止，累计3/13调用，显式Full
已用1/1，自动Full/UI/探针未用；freshness查询仍未执行。
[停止与续跑边界](tasks/TASK-189-d-post-full-evidence-stop-20261103.md)单列工具缺口及
剩余10调用新连接提案，不能将文件凭据核对替代现场freshness或持续维护验收。
用户授权该连接后，首个status数据完整匹配，但freshness返回observation_gap，已停止，
累计4/13调用，launcher正常退出。原代/资源/进程保护保持，无新增自动worker/UI/探针。
现有产品未保留首次gap锁存原因，下一步先做首因诊断与隔离复现，再决定行为修复。

后续[首因诊断片](tasks/TASK-189-d-observation-gap-diagnostics-20261104.md)已获同意并完成：
45项诊断检查及31项既有观察回归通过，保留首次阶段、路径、异常、时间和已知身份；
不改变五秒阈值或gap拒绝。诊断版尚未安装，旧现场首因仍不可回溯，freshness仍未通过。
后续应先对齐新的有界现场观察范围，不沿用失败attempt补写成功结果。

[E片执行卡](tasks/TASK-189-e-diagnostic-distribution-observation-card-20261104.md)的本地
诊断候选内容及实际候选生成SDK控制已通过。新现场拟限安装/新epoch、一次新增Full
及最多四调用；探针和自动维护
暂不推进。真实范围待候选校验后确认，不修改原STOP或声称首因已经定位。

随后用户明确同意E1–E3，正常退出后诊断版备份安装完成，原Base/输入/scope/profile/
注册及封存不可变文件保持。观察器已在请求重开前启动，尚待Ready/Validate确认；
新增Full与真实工具调用仍为0，不代表freshness或自动维护通过，旧失败证据保留。

E片后续已STOP；关闭后取得本次会话首条Service诊断，定位至心跳间隔超限锁存分支，
尚不能据此区分生产者和采样侧延迟。观察器到期及旧基线误判分别留证，工具修正版
仅完成离线控制。当前不重开、不Full、不查询，先分析该分支原因；freshness仍未通过。

后续正式DLL隔离探针确认Service读取中断可在生产者及时心跳时触发同类gap；现场
时序仍不完整，尚未定位具体停顿。建议仅增强前后序号/采样/推进诊断，保持五秒阈值
及锁存，提案未实施；无新增真实访问、Full或产品行为修复。

用户继续后，[F片](tasks/TASK-189-f-heartbeat-capture-diagnostics-20261104.md)完成诊断v2及
隔离验证：两处分支和前后采样/心跳上下文可区分，88项诊断与31项观察回归通过，
正式编译零警告零错误。未改变五秒/锁存或执行新现场操作，具体停顿和freshness仍待验证。

后文保留长期目标、既有契约及历史阶段记录。与当前工具列表、类型范围或验收状态
不一致的早期表述，应按历史上下文阅读，不能覆盖本节及对应的最新收口结果。

## 1. 产品目标

UnityResDB 为大型 Unity 项目提供项目隔离、可维护的资源引用索引，使 AI 和编辑器
工具无需反复扫描资源即可完成：

- 按名称、路径、GUID、资源类别和覆盖状态搜索资源；
- 查询资源的直接与递归依赖；
- 查询资源被哪些资源直接或递归引用；
- 在后续版本与代码、脚本和业务配置索引联查动态引用。

v1 正确性定义为：在明确声明的 Roots、Excludes、源格式、字段和关系类型内，
100% 提取 source-visible 引用，并让不支持、不透明、缺失、排除和失败的输入保持
可观察。它不宣称与 `AssetDatabase.GetDependencies`、Importer 或运行时语义完全
等价。

首期不处理字段级查询、sub-asset 精确身份、字符串动态引用、Shader include、
Lua/配置引用、全文搜索或 embedding。上述能力需要独立的版本化契约。

## 2. 冻结架构边界

### 2.1 进程与所有权

```text
Unity Project Control Window
  -> explicit initialization and first-full authority

Project Service
  -> Manifest/Reconcile and Unity import-callback queue
  -> at most one external Index Worker
       -> Stable Reader
       -> one selected Parser engine
       -> .meta / Unity YAML Providers
       -> bounded FactBatch channel
       -> one Aggregator and SQLite staging writer
  -> validate and atomically publish one immutable generation
  -> one shared Query Manager and read-only SQLite connection

AI client
  -> lightweight fixed-project stdio bridge
  -> project-local IPC
  -> bounded read-only query tools
```

- 项目初始化和首次完整索引必须由可见的 Unity Window 显式触发。
- 初始化后，一个 checkout 只有一个重型 Project Service，并且同时最多运行一个
  Index Worker。
- Parser 并发是单 Worker 内的有界线程池，不按文件、工具、请求或客户端创建进程。
- 一个 Project Query Manager 统一拥有有界队列、数据库 worker 和一个已验证的
  只读 SQLite connection。
- 每个客户端可以有轻量 stdio bridge，但 bridge 不打开数据库、不扫描资源、不缓存
  generation，也不执行构建或修复。
- Unity 主线程不承担生产解析、SQLite 写入或 MCP 查询。

完整边界见 [External Source Reference Index v1](contracts/external-source-reference-index-v1.md)、
[Index Worker Control v1](contracts/index-worker-control-v1.md) 和
[Production Project Runtime v1](contracts/production-project-runtime-v1.md)。大型 Unity YAML
的分级时间预算见 [Large Unity YAML Budget v1](contracts/large-unity-yaml-budget-v1.md)。

### 2.2 项目与 checkout 隔离

- `project_id` 是版本控制内的稳定项目身份。
- `instance_id` 绑定当前 checkout，不提交版本库。
- MCP 和所有重型进程必须显式绑定并校验一个项目根。
- 数据库、staging、runtime、lock、log、report 和控制状态全部位于该 checkout 的
  `Library/ResDB`。
- 不在用户目录保存项目数据库，不运行全局 daemon，不监听网络端口。
- ResDB MCP 的默认传输保持项目绑定的 stdio，不因 Full Rebuild 性能或 Unity MCP
  版本引入 HTTP；本机 loopback HTTP 仅作为后续 Relay/Controller 的独立候选，
  需要单独验证项目路由、断线重连、端口生命周期、隔离和清理，不能成为 ResDB
  功能或性能验收的硬门槛。
- 项目级 MCP 配置只能由显式 Unity Window 动作管理；安装、查询和后台维护不能改写
  用户级配置。
- 不同 checkout 不能隐式发现、复用或清理彼此的数据。

### 2.3 源范围与图语义

本节记录外部引用图的总体覆盖目标。当前正式 Base 首批只声明 Material / Animation；
下述初始 allowlist、可搜索节点及图遍历语义不代表所有类型已接入新路线。

- `.meta` 提供资源身份以及明确纳入契约的外部对象引用。
- 版本化 Unity YAML allowlist 的初始强制集合包含 `.prefab`、`.unity`、`.mat`、
  `.asset`、`.anim` 和 `.controller`。
- `.cs` 和 `.shader` 只读取 `.meta` 身份，作为可搜索且可接收入边的
  `reference_target`，不读取其源码或产生出边。
- 二进制资源在具有合格 `.meta` 时是可搜索的 opaque node；其出边覆盖必须明确标记。
- 文件夹不是图节点。缺失 `.meta`、缺失 target、Package 不可用、解析失败或明确排除
  都必须产生可观察状态，不能静默消失。
- 存储方向始终是 source 到 dependency；`References` 反向遍历同一组边。

Roots 和 Excludes 在文件进入 Parser 前应用。绝对排除规则无效，路径规则不能隐式
扩大到其他 checkout、PackageCache 或用户目录。改变支持格式、字段、关系类型、
Evidence、失败含义或 completeness 规则时，必须升级 coverage/schema 版本并完整重建。

## 3. 数据与协议

核心记录包括：

```text
AssetIdentity
  guid / logical_path / extension / resource_class / node_kind

ReferenceFact
  source_guid / target_guid / relation_kind / evidence

FileAttempt
  stable identity / coverage / outcome / diagnostics / provisional counts

IndexState
  project_id / instance_id / schema and coverage versions
  generation / sequence / completeness / freshness
  lifecycle / resource observations / last error
```

GUID 是文件级主身份，逻辑路径是可变属性。Provider 只产生临时 Facts；Aggregator
在 identity、coverage、Evidence、图结构、SQLite integrity 和 publication receipt
全部通过后才发布不可变 generation。失败、取消、hard pressure、source drift、receipt
不匹配或存储异常都不能暴露部分 Facts，旧 generation 必须保持可读。

生产默认只接受 `valid_complete`。任何 `valid_degraded` 或 coverage filter 都必须来自
显式、通用、版本化的产品策略，不能由某个消费者的 limits profile、一次超时或现场
数据临时启用。

## 4. 生命周期

### 4.1 初始化与首次完整索引

1. Unity Window 校验项目身份、Roots、Excludes、Provider 和项目级 runtime。
2. 用户显式初始化项目并启动首次完整索引。
3. Project Service 生成有界 Manifest，Worker 对每个 source/meta pair 做稳定读取。
4. Parser 和 Provider 流式产生临时 Facts，Aggregator 构建 staging SQLite。
5. 完整校验 candidate、receipt、数据库与项目身份。
6. 原子切换 active generation；旧读 session 继续固定在原 generation。

安装 Package、修改 settings、调用 MCP、打开 Editor 或收到 Unity 导入回调都不能替代
步骤 1-2 的显式权限门。

### 4.2 自动维护（Full Rebuild v2 目标）

- Unity 负责资源发现、导入时机、`.meta`、GUID 和导入回调；ResDB 只消费
  `AssetPostprocessor.OnPostprocessAllAssets` 产生的路径观察。
- Full Rebuild v2 不运行操作系统文件系统 Watcher，不轮询源树，也不从“没有收到回调”推断
  离线变化。Editor 未聚焦或关闭期间的外部变化，等待 Unity 重新聚焦或打开后的导入循环。
- Full Rebuild 期间，已收到的回调进入有界更新队列；Full Rebuild 拥有索引执行权，发布
  基线后再串行处理队列，不启动第二个 Worker 或多轮重建收敛。
- 修改、移动、GUID 替换和删除由 Unity 回调提供路径线索，最终 GUID、关系和删除语义仍由
  更新任务核对。
- 已知的回调写入/队列失败才进入错误处理；没有回调本身不产生 stale 或 unknown 诊断。
  用户怀疑遗漏时，显式手动 Full Rebuild 是 v2 恢复路径。

历史 Full Rebuild v1 的 Watcher、最终 Inventory 和有界收敛结论归属其原路线。
当前正式 Base 已有显式 full_rebuild_v2 的窄范围真实构建证据；这不代表本节的
自动维护、更新队列和 freshness 已在新路线整体验收。

### 4.3 恢复与停止

- lock、heartbeat、PID/start identity、command slot 和 staging ownership 必须可验证。
- Editor reload、Service 重启、Worker 异常退出和 publication crash window 都必须幂等恢复。
- 只清理能够证明由当前 checkout、当前组件拥有的生成物。
- 取消、内存/CPU/磁盘压力、总阶段超时或单文件超时必须在有界时间内停止工作，并保留
  旧 active generation。
- 源资源、`.meta`、Packages、ProjectSettings、VCS 文件和用户凭据绝不属于恢复或清理
  目标。

## 5. MCP 契约

当前正式 Base bridge 只暴露两个只读工具：

- `resdb_status`
- `res_get_base`

当前 v2 operation 为 `status` / `get_base`，首批按 GUID 读取一个 Material 或 Animation，
返回同一 generation 的完整身份、Facts、Diagnostics 和延期描述。正式契约及实施来源
见 [Base 消费者契约](analysis/task186-minimal-base-consumer-contract-draft-20261030.md)
和 [当前进度](PROJECT_STATUS.md)。真实 Unity 查询已验证，真实 MCP consumer 验收仍待完成。

旧 `res_search` / `res_get` / `res_dependencies` / `res_references` 以及旧协议入口
明确退役，不做静默 fallback。搜索、批量、图遍历和 generation-bound cursor 是后续
产品能力，不能从历史五工具契约推导为当前 Base 已支持。

查询不能接收项目切换、绝对路径、SQL、shell、build、refresh、reconcile 或 repair
请求，也不能调用或等待 Unity/AssetDatabase。当前 watermark=`not_observed`，
`require_fresh=true` 明确拒绝，不等待或触发更新。大小、队列、超时及取消均保持有界，
不能通过增加进程、连接、线程或无界任务缓解压力。

## 6. 大型结构化 YAML 决策

批准一个有限的“大型结构化 YAML 独立处理通道” POC，边界如下：

- 普通通道和大型文件通道使用同一个 YamlDotNet Parser、同一 Provider、Fact/Evidence
  契约和临时提交边界。
- 大文件读取阈值只选择稳定读取和文本供给方式，不自动改变解析预算。只有独立、通用、
  版本化的 `large-unity-yaml-budget/v1` profile 可以为合格 Provider 类型选择更大的有界
  单文件时间预算。
- 分级预算只调整合格文件的时间边界；内存、CPU、磁盘、阶段、取消、正确性和共存预算
  仍是独立硬门禁。
- 大型通道通过一个强身份 handle 同时向 SHA-256 和 Parser 解码供给字节，并在 EOF
  复核长度、哈希及 handle/path identity。
- 当前不集成场景专用或大型文件专用第二 Parser，不提供 runtime Parser fallback。
- 只有当同一 Parser 基线违反已锁定的正确性、资源、取消或共存边界时，才评估严格
  Unity streaming Parser challenger；评估与集成必须是独立决策切片。
- POC 和生产代码都不物理切分、复制、重写、重导、预处理或修改大型源资源来制造通过
  结果。

[Unity YAML Document-Range Parallelism v1](contracts/unity-yaml-document-range-parallelism-v1.md)
完整 boundary-index POC 已按锁定门禁拒绝。它要求在任何 Parser lane 启动前顺序完成完整
SHA-256、UTF-8 校验和全部 document boundary index；锁定尝试在完成该前置索引后达到共享
deadline，未完成 range 解析并提交零 Facts。该结果不重试、不提高 deadline，也不通过改变
lane 数重新解释。

历史上默认关闭的
[Unity YAML Size-Targeted Document-Range Parallelism v2](contracts/unity-yaml-document-range-parallelism-v2.md)
有限 POC 已被其锁定代表性尝试拒绝。v2 把逻辑 range 数与并发 worker 数分离：达到 `256 MiB`
的 `unity_yaml_scene` 按 `128 MiB` 目标大小规划 range，每个候选切点只在前后各 `16 MiB`
窗口内校准到完整 Unity YAML document header。小于 `64 MiB` 的尾段仅在合并后不超过
`192 MiB` 时并入前段；逻辑 range 最多 `32` 个，同时运行的 worker 和 range 最多 `4` 个。

v2 不再保留全部 document boundary，也不等待完整文件扫描结束后才启动 Parser。一个顺序
完整性任务与固定 worker pool 在同一 120 秒 deadline 内并发运行：完整性任务通过同一锁定
handle 计算标准 SHA-256、校验 UTF-8/envelope，并在到达每个已规划切点时渐进发布全局
document ordinal 和物理行号基值；range 获得基值后即可进入有界队列。所有 Facts/Evidence、
诊断、range receipt、source/meta 身份和资源账本仍必须完整汇总，任一失败整文件提交零
Facts。source 上限、Working Set 上限和 spill 上限分别锁定为 `2047 MiB`、`1 GiB` 和
`1 GiB`，不按 range 或 worker 数倍增。

[Unity YAML Isolated Document-Range Parallelism v3](contracts/unity-yaml-document-range-parallelism-v3.md)
移除了 v2 的共享 runtime queue 与单 Aggregator：四个独立 worker 各自持有 Parser、source
handle、batch 与 spill，全部结束后才按 range 顺序汇总。锁定代表性尝试证明四路 Parser
真实重叠且无 peer/shared-queue wait，但未在共享 deadline 内完成全部 ranges，因此固定四路
配置被拒绝。随后生成数据 closure 通过，只证明隔离架构和确定性汇总成立，不改变代表性
失败，也不批准生产集成。

已接受新的设计合同
[Unity YAML Automatic Document-Range Parallelism v4](contracts/unity-yaml-document-range-parallelism-v4.md)，
其生成数据实现已完成 profile、Provider admission、自动 planning、capacity/start gate、回滚收据、
独立完整性与确定性汇总、校准及 fault injection。首个锁定 Scene profile 的一次性代表性尝试
在 bounded planning 阶段被拒绝，未启动 worker、Parser 或完整性通道，也未改变生产策略。
v4 只配置
`parallel_activation_threshold_bytes`、`target_range_bytes`、
绝对 boundary/tail/merged-range 限制及资源预算；不配置 worker 或 Parser 数量。最终完整
document range 数直接决定 worker 与 Parser 数，保持 `1 range = 1 worker = 1 Parser`。
`ceil(size / target)` 只用于预估，最终计划来自锁定 source 长度与 YAML document 边界，
不按百分比切片，也不修改、复制或物理拆分源文件。

v4 引擎保留不可配置的 `32` lane 结构上限；最终 range 数超过上限时明确返回
`parallel_capacity_exceeded`，不得静默压缩并发、改配置或退回普通 Parser。进程内一次只
允许一个大型并行 session，全部资源和 worker context 必须在一次性 start gate 释放前完成
admission/ready；释放后各 Parser 数据通道不得共享队列、Parser、stream、锁、semaphore 或
peer wait。独立完整性通道与 Parser 并发执行标准 SHA-256、严格 UTF-8/envelope 及全局坐标
校验，最终按原始 range 顺序完整汇总。任一失败提交零 Facts、保留旧 active generation、
完整 join/cleanup，并通过结构化 admission receipt 暴露根因、回滚和未释放资源。

该机制按 Provider capability 默认拒绝：首个候选仅为经校准 profile 显式启用的 Scene；
Prefab 预留为下一项独立证据候选但保持关闭，其他结构化 YAML、代码、shader、opaque、binary
和未知类型均不得自动进入。初始 Scene 阈值、target range、内存预留公式及共享资源预算保持
`OPEN`，必须先由生成数据校准和 fault injection 锁定，不能直接继承旧版本或按消费者调参。

当前已接受
[Unity YAML Document-Range v4 Scene Profile v2 Calibration](contracts/unity-yaml-document-range-v4-scene-profile-v2-calibration.md)
生成数据切片。它保留 v4 引擎和 32 lane 硬边界，按绝对 256 MiB 至 2047 MiB 来源大小、
64/96/128 MiB target、4/8/16/32 MiB boundary 窗口、稀疏 document、31/32/33 lane、
高 Fact/diagnostic 密度及 spill/取消/清理门禁分阶段筛选新的 `profile_version = 2` 候选。
它不读取代表性来源、不启用 Scene、不扩展 Prefab；生成通过只允许单独 profile 评审。

`.unity` 仍属于 v1 强制覆盖范围。普通场景使用 30 秒单文件预算；经校准并激活的
`unity_yaml_scene` profile 可以按锁定文件大小阈值选择更大的固定预算。场景达到其有效
per-file timeout 时，应记录为明确的项目覆盖边界：该文件提交零临时 Facts，不把资源归类
为缺陷，也不要求项目组缩小或修改场景。生产默认仍要求 `valid_complete`；预算扩展不
自动授权降级发布。任何 coverage filter 或 degraded publication 都必须来自独立、通用、
版本化且在 status/completeness 中可见的 policy。

预算机制按 Provider 类型保持通用，但 v1 只授权 Scene profile 在校准后启用。
`unity_yaml_prefab` 和其他类型预留 profile 形状但默认关闭；启用它们需要独立的锁定证据
和版本化决策，也不能自动扩大 timeout degradation allowlist。

v1 拒绝已经使
[Manual Large Scene v1](contracts/manual-large-scene-v1.md) fallback 获得启用资格，但尚未
启用。当前 v4 Scene profile v2 的一次性代表性 `FAIL` 已拒绝该版本。该结果不自动改变
manual policy。fallback 仍需显式、版本化启用，默认
`large_scene_mode = automatic`，一次 timeout 或失败不能自动切换模式。`manual` 模式只把
达到锁定阈值的 Scene 在 Parser admission 前标记为
`manual_required`；它不是 `file_timeout`，不会自动重试。普通资产继续维护，旧 Scene Facts
标 stale，新 Scene outgoing coverage 标 unknown。该模式必须与只允许
`manual_required` 的窄范围 degraded publication policy 原子绑定，否则 `require_complete`
仍会阻止候选发布。手动解析只能由 Unity Window 或 Project Service control 显式触发，
只读 MCP 不获得控制能力；成功结果只在下一 generation 中恢复 freshness，Scene 再次变化
后重新回到 `manual_required`。

## 7. 分阶段路线

### Phase 0：协议、隔离与只读查询基础

- 冻结项目/checkout 身份、生成物所有权、Asset/Edge/State 与查询契约。
- 建立不可变 generation、SQLite read index、稳定分页、freshness 和恢复模型。
- 验证项目隔离、旧 generation 连续可读和只读 MCP 边界。

退出条件：协议能表达完整、失败、陈旧、移动、删除、GUID 替换和不支持状态；查询不会
修改项目或跨 checkout 读取数据。

### Phase 1：外部 Stable Reader、Parser 与 Provider

- 冻结 `.meta` 和 Unity YAML 的语法、字段、关系、Evidence 与 coverage 语义。
- 使用 managed Parser 基线完成合成 corpus、异常、取消和资源发现 POC。
- 建立同一 Parser 的大型结构化 YAML 独立处理通道。
- 保留已拒绝的 v1 完整 boundary-index 结果，不重试或调参。
- 执行 v2 固定字节目标、多逻辑 range、最多 4-worker 的 document-boundary POC，验证渐进
  坐标基值、共享 deadline、资源归零、完整聚合和语义等价。
- v2 通过后只进入集成规划；v2 拒绝后 manual fallback 仍只具备显式启用资格。
- 仅在已锁定多维预算失败时触发 strict Parser challenger 评估。

退出条件：声明范围内正确率 100%，所有失败可观察，临时 Facts 不会越过失败边界，
依赖和生成物保持项目本地。

### Phase 2：Aggregator、Worker 与不可变发布

- 建立有界 FactBatch、单 reader/single writer、SQLite staging 和完整 candidate 校验。
- 建立 Worker command、heartbeat、取消、hard pressure、staging recovery 和旧读连续性。
- 将 Parser/Provider/Aggregator 连接为一个外部生产管线。

退出条件：成功只发布完整且一致的 generation；任何 fatal failure 保留旧 active，
不会残留不可归属的进程、lock、staging 或 partial Facts。

### Phase 3：Project Service 与回调驱动维护（v2 目标）

- 建立显式 bootstrap、单 Service/Worker 所有权、Unity import-callback queue 和 Manifest/Reconcile。
- 完成回调队列的 tail coalescing、draining、idle stop 和恢复；不以操作系统 Watcher
  或离线源树扫描替代 Unity 导入。
- 统一 Query Manager、项目本地 IPC 与多个轻量 stdio bridge。

退出条件：首次构建权限不能被后台路径绕过；自动维护最终收敛；并发客户端不增加重型
进程、数据库连接或 writer。

### Phase 4：仓库自有夹具验收

- 通过合成合同测试和仓库自有 Unity fixture 验证首次构建、cold/warm、查询、自动维护、
  恢复、取消和旧 generation 连续性。
- 普通测试与显式 capacity test 分开；unexpected skip 失败。
- 具体次数、耗时和机器资源只进入生成报告。

退出条件：功能、隔离、失败原子性和项目级 MCP 边界通过；这不自动批准任意消费者或
代表性大型项目。

### Phase 5：代表性大型项目验收

- 先做只读 Manifest、资源分层和覆盖分析，再执行有界 Parser/Provider/Worker 验收。
- TASK-020 已完成一次脱敏代表性 Dataset capture：完整性、源不可变、取消/清理和结构化
  telemetry 均可用，但总耗时远高于用户 Full Rebuild 的 10 分钟目标，因此只记为“技术闭环完成、
  产品性能未通过”。后续先完成 Fast Full Rebuild 重构和投影门禁，不直接重复真实完整运行。
- 当前 External Worker 路线进入代表性工程前，必须先完成一次独立的分阶段耗时基线；该基线与历史 Phase 5/10A shadow measurement 分开，不得互相替代。
- 分阶段基线至少覆盖 admission/identity、Manifest 与 source-meta read、planning、Parser/Provider、integrity/reduction、Aggregator/SQLite publication、cleanup/recovery，并同时记录 inclusive 与 exclusive wall time，避免嵌套阶段重复计时。
- 只有在分阶段基线完成、生命周期证据和 runtime 版本 Gate 关闭后，才可进入代表性工程预评估；预评估通过后仍需用户明确授权一次完整运行。
- TODO（非阻塞）：记录代表性工程 Stage A admission 的独立墙钟与分阶段耗时，至少区分
  Runtime identity、control/profile binding、quiescence/lease、resource headroom 和 output
  containment；AI 会话、工具往返、人工等待与产品检查时间必须分开。先取得重复基线，再决定
  是否增加一次调用、只读、fail-closed 的批量 admission receipt；该工具不得枚举或读取资源树，
  也不得成为当前 Stage 4A、Dataset capture 或完整运行的前置阻断开发项。
- 按预先锁定的 cold/warm、内存、CPU、磁盘、超时、取消、查询和 Editor 共存矩阵执行。
- 分开验证首次完整索引、重新聚焦/重开后的 Unity 导入回调维护、Service/Worker 恢复和查询
  连续性。
- 记录大型场景或其他文件级异常为产品覆盖边界，不修改消费者资源来追求指标。
- 未完成、超时或人工停止的运行只能记为 `INCOMPLETE`/`DEFERRED`；不得根据中途百分比线性外推完整耗时，也不得把部分结果写成性能通过。
- 若 manual fallback 已按合同启用，任何仍为 `manual_required` 的 Scene 覆盖记为
  `DEFERRED`，不能写成完整 Scene coverage PASS。
- filter、degraded publication、严格 Parser 或搜索索引变更必须另行版本化设计。

退出条件：所有硬门和锁定预算通过，且遗留覆盖边界已明确接受；否则保持
`BLOCKED/DEFERRED`，不以合成成绩或缩小消费者数据代替。

### Phase 6：发布与长期维护

- 已冻结本地发布布局：`dist/<version>-<release-id>/` 包含 `release.json`、
  `package/com.rice.unity-resdb/` 与 `runtime/win-x64/`，产物不提交 Git。
  先在开发工作目录构建验证一次，再将同一发布副本安装到测试工程；安装端无需
  开发源码、SDK 或重新构建。现有 publisher/installer 的拆分适配和本地安装验收
  尚待实施，详见 [Runtime 发布合同 2.1](contracts/production-project-runtime-v1.md#21-workspace-local-release-layout---2026-10-08)。
  先验证本地 UPM 发布副本与配套 Runtime，后续再接固定 tag/commit 的 Git URL；
  Runtime 随包分发或从对应 Release 获取的方式另行确定。
- [TASK-072](tasks/TASK-072-local-release-install.md) 已授权源码/本地分发/生成安装闭环：
  publisher 输出工作目录 dist，独立 installer 消费已验证包与 Runtime，真实生产产物
  通过生成消费者的安装、校验、更新与失败保护验证后独立复核。真实 Fixture UPM
  切换和 Runtime 安装待下一操作阶段；TASK-071 状态语义与恢复事项独立保留。
  TASK-072 已生成真实本地发布产物，安装验证9/9通过。独立复核返回FAIL/WARNING：
  新正常安装路径与制品通过，但旧Test-RuntimeSideBySide仍调用已移除参数，属于
  非BLOCKER的相邻验证入口回归；待User决定迁移、明确退役或接受延期。未安装真实工程。
  User已选择明确退役旧入口：默认及Diagnostic仅返回退役提示和exit64，新入口定向验证
  8/8通过且未重新构建/发布；同一Verifier finding-only复核PASS/COMPLETE，原P1关闭。
  TASK-072源码/本地分发/生成安装范围DONE；原FAIL保留，真实Unity安装与产品验收仍待进行。
- 冻结支持矩阵、离线自包含分发、移除/清理流程和迁移策略。
- 将监控指标、诊断、版本兼容与弃用政策纳入发布门。
- TODO（非阻塞）：统一 SQLite 诊断与分发边界。只使用随 Runtime 发布并经版本校验的
  SQLite 引擎执行正式只读完整性检查；将不支持 `STRICT` 表的旧外部客户端明确分类为
  `inspection_client_incompatible`。离线发布前验证固定版本原生库可用；SQLite 升级或额外
  打包 `sqlite3` CLI 必须基于安全、兼容性或离线需求另行评审，不因外部客户端过旧而触发。
- 只把可跨项目复用的结论写回产品文档；现场证据保留在外部记录。

## 8. 验收指标

以下是通用目标，正式验收前仍需基于 bounded discovery 锁定绝对值、趋势阈值和机器
headroom；通过后不能为一次失败提高上限、删除样本或隐式缩小 coverage。

- 声明覆盖内的身份、直接依赖、反向引用与 Evidence 正确率 100%。
- 任何失败、取消或 hard pressure 都不提交 partial Facts。
- 单资源变化在稳定后 2 秒内收敛；100 个资源批次在 10 秒内收敛。
- `search`/`get` p95 目标低于 50 ms。
- `dependencies`/`references` p95 目标低于 100 ms。
- Service 在已有可用 generation 且无 pending 时启动目标低于 2 秒。
- 代表性 100,000+ 资源的用户 Full Rebuild 正式目标不超过 10 分钟；约 5 分钟保留为
  后续优化目标。这是一个独立验收维度，不是自动 timeout，也不能抵消内存、CPU、磁盘、
  取消、正确性或 Editor 共存失败。诊断用 Forensic Capture 不受该产品时间目标约束。
- 构建与查询并行时，Unity 和 AI 工作必须保留已锁定的可用内存、CPU 和磁盘 headroom。
- 删除当前 checkout 的 `Library/ResDB` 后能够经显式权限门完整重建。
- Unity/Service 不在线时只能报告明确的 offline/stale 状态，不能声称 `fresh`。
- 索引、自动维护和查询期间，源文件、`.meta`、Packages、ProjectSettings、VCS 和
  用户级配置保持不变。

所有指标独立成立，不计算加权总分。更快的实现不能用速度抵消峰值内存、磁盘放大、
长尾或 Editor 干扰。

### 8.1 时间口径与发布层级

- `compile/build time` 只表示 Package、Project Service 或验证程序集的编译/还原时间；
  `index build time` 从 admission/Manifest 开始，覆盖读取、解析、聚合、SQLite、发布和
  cleanup；`end-to-end wall time` 还必须单独说明用户确认、Unity 操作和观察等待。
- 用户 Full Rebuild 的正式目标是 10 分钟以内，约 5 分钟是后续优化目标；诊断用
  Forensic Capture 必须独立标识，不能转化为产品性能承诺。正式发布仍需设置有界硬停止线，
  但该安全上限不等于目标耗时。开发验证 profile 的较长 timeout 也只用于诊断。
- 每个完整运行必须有逐阶段 receipt；缺少阶段边界、只记录总耗时或混入用户等待的结果，
  只能作为观测数据，不能作为性能 Gate 证据。
- 任一步骤预计或实际超过 10 分钟时，先通知 User，不启动额外检查；是否继续代表性运行
  由 User 单独决定，不能自动重试、切换 Parser 或放宽安全边界。

## 9. 硬停止条件

出现以下任一情况时停止当前切片并重新评估：

- 声明覆盖内正确率不足 100%，或不支持/失败输入被静默遗漏。
- 为通过验收而修改、物理切分、复制、重导、缩小或替换消费者资源；已批准 POC 的只读
  虚拟 document range 不属于物理切分。
- 生成物、runtime、cache、lock 或报告无法完全约束在当前 checkout 的
  `Library/ResDB`。
- 工作流必须改写用户级 MCP/认证配置、运行全局 daemon、监听网络端口或访问凭据。
- Worker、Parser、线程、队列、FactBatch、SQLite connection、返回数据或任务数量无界
  增长。
- 单文件或全阶段内存、CPU、磁盘、时间、取消或共存预算失败，且没有足够 headroom。
- 失败或恢复路径可能发布 partial Facts、删除旧 active、清理非本组件生成物或错误报告
  `fresh`。
- Unity 回调观察队列写入失败、证据损坏，或已收到的更新无法通过 authoritative reconcile
  收敛。ResDB 不以操作系统 Watcher 兜底。
- MCP 必须写数据库、扫描原始资源、调用或等待 Unity，或触发 build/reconcile。
- managed Parser 失败后自动切换第二 Parser，而没有独立评估、版本和全量回归。
- consumer-specific limits、coverage 或 degraded profile 被提交为通用默认值。
- tracked 文档、配置或报告包含具体消费者身份、资源内容或现场运行证据。

## 10. 当前决策状态

本节及之后为历史决策/实验记录，保留原阶段语境。当前总体状态见第 0 节和
[当前进度](PROJECT_STATUS.md)，不能将下列“当前/已激活”等历史措辞当作新的 Base 验收。

当前生产方向是外部只读 Stable Reader + 单一 managed Parser + Provider + Aggregator +
SQLite publication，由 Project Service 管理单 Worker 和共享 Query Manager。旧
AssetDatabase producer 不再作为大型项目生产路线。

大型结构化 YAML 采用同一 Parser engine 的独立处理通道；不批准第二 Parser engine 直接
集成。`large-unity-yaml-budget/v1` 保持已接受语义基线：普通 Scene 使用 30 秒，只有经锁定
校准的 `unity_yaml_scene` profile 可以获得更大的固定预算；Prefab 与其他类型保持关闭。
预算必须固定、有界且不放宽其他资源门禁，不能为一次失败临时提高。

`unity-yaml-document-range-parallelism/v1`、`v2` 与锁定代表性 `v3` 均已拒绝；v3 的
生成数据 closure 只确认独立 worker/Parser 架构成立。v4 已实现自动 range/worker 规划、
Provider capability filter、32 lane 硬上限、资源 admission、一次性 start gate、独立完整性
通道、确定性汇总、回滚与高风险收据。首个 2-16 MiB 生成矩阵、fault injection 和 profile
review 已完成，但锁定 profile 在一次性代表性 planning 中同时暴露稀疏 document boundary
与 GiB 来源容量不兼容，因此保持拒绝且不得重试。

为获得可比较的完整文件基线，已新增独立的
[`unity-yaml-document-range-v3-four-parser-completion-baseline/v1`](contracts/unity-yaml-document-range-v3-completion-baseline.md)。
它不重开 v3 的 120 秒 marker，不改变 4 worker/Parser、128 MiB target range、spill、内存、
identity、reduction 或 cleanup 边界；仅使用新 identity 将完成时间测量安全上限固定为 600 秒，
并保留 660 秒外层清理 guard。deadline 尚未开放为运行时参数，后续只能通过经过评审且有硬上限的
profile 配置化。generated contract 已以 9/9 通过；随后经提前通知和单独授权完成唯一一次正式
measurement。锁定来源共 1,969,754,613 bytes，完整 attempt 为 141,490 ms，其中 Parser 阶段
134,777 ms、4 Parser overlap 96,492 ms、reduction 3,924 ms；process CPU 439,062.500 ms，
平均约 3.103 cores。15 个完整 ranges、3,323,482 个 YAML documents 和 1,612,141 个 Facts
全部汇总提交，spill 736,396,544 bytes、Peak Working Set 73,121,792 bytes，资源归零且无残留
临时产物。source/meta identity 保持不变，Unity 未启动，正式 marker 已消费且不得重试。该结果
冻结为单次完整文件比较基准，不是性能 SLO，也不改变 v3 的正式拒绝或生产状态。

`unity-yaml-document-range-v4-scene-profile-v2-calibration-matrix/v1` 已完成两次正式生成校准。
首个 candidate 因把 worker 生命周期累计 allocation 当作同时驻留内存而被独立审查拒绝，
该 hash 保持不可修改、不可重试。修订实现已分离 allocation churn 与 per-lane Working Set
份额，并加入不可配置的运行时进程内存硬门禁。第二次 schema v2 校准分阶段覆盖 256 MiB 至
2047 MiB 来源、绝对 target/window、稀疏 document、31/32/33 lane、高密度输出和完整资源
故障路径；新 candidate 的 canonical hash 与资源算术已经独立复核，10,334,765,056-byte
process ceiling 同时低于固定 16 GiB 校准边界和运行时 GC 进程内存上限。该 candidate 仅获准
进入独立锁定切片。v2 profile 随后按 exact identity/hash 冻结，generated entry contract
以 6/6 通过，并使用包含 profile version 与完整 hash 的新 marker 路径；旧 v1 marker 保持不变。
绑定该 hash 的唯一一次代表性大型 Scene 验收已经执行并拒绝 profile v2：planning 成功产生
15 个完整 document ranges，15 个独立 worker/Parser 全部并行启动且无 peer/shared-data-path
等待，但 worker 8 在任一 range 完成前耗尽其确定性 worker-local spill 份额。其余 lanes 按合同
取消，零 Facts 提交。该失败发生在 80 秒 deadline 与进程 Working Set 上限以内，因此不能归因为
超时或内存压力，也不能把部分耗时解释为完整文件性能通过。15 个 worker 全部 join/dispose，
所有资源账本平衡，临时产物清零，旧 active generation 和 source/meta identity 均保持不变。
v2 one-shot marker 已消费，禁止同 hash 重试、调参或 fallback；当前仍不启用生产 Scene、不扩展
Prefab。

generated-only
[spill capacity/observability](contracts/unity-yaml-document-range-v4-spill-capacity-observability.md)
切片已经完成。每个 worker 的 terminal receipt 现在即使
没有完成 range result，也会保留 spill budget、尝试/成功 reservation、实际写入、item count、
失败 reservation、exhausted 状态与根因；超限明确返回
`parallel_spill_capacity_exceeded`，不再压缩成 `io_error`。generated contract 在
1/4/15/32 lanes 上覆盖 exact 与 one-byte-over 边界，分别覆盖 Fact/diagnostic 热 lane，并以一个
128 MiB generated range 验证 4096 Facts、4096 diagnostics 和 262144-byte exact spill。
capacity 14/14、rollback 12/12、integrity/reduction 16/16、fault matrix 88/88 均通过，零 partial
commit、完整 join/dispose、资源平衡与 generated-artifact 清理保持成立；未读取代表性来源，也未
启动 Unity。

v4 replacement profile 的历史 generated-only `/v1` 合同与正式拒绝证据保持不可修改。当前合同和
矩阵已分别版本化为
`unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration/v2` 与
`unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration-matrix/v2`。逐 lane calibration receipt
与独立 replacement proposal 已实现，compact generated contract 通过 9/9，历史 profile v2 matrix
保持 13/13、capacity admission 保持 14/14。reviewed deadline 与不可配置的 600000 ms engine 上限
也已实现，replacement contract 通过 12/12、profile schema/promotion 通过 11/11；正式 calibration
矩阵进一步冻结为已评审的 128 MiB 候选轴、256 MiB/1 GiB/2047 MiB 三阶段，以及独立 16 MiB
绝对 range 的 1/4/15/32-lane 四类 density/skew 单元。formal harness contract 现通过 18/18，
绝对 byte density segment、精确生成 oracle、固定 planning、88-case fault、spill capacity、
三阶段执行、独立双性能门禁与 v3 report/candidate 路径均已实现；`/v2` compact policy checkpoint
为 `20260805T104750607Z`。正式 generated fail-fast 校准
`20260805T101307925Z` 在 clean commit `8711469d4caaabe44f436d6dc4747a21620ddea8`
上完成 planning 12/12、fault 88/88、density 16/16、capacity 4/4 与 source release 34/34；
`semantic_256m` 两类 workload 的 warm ratio 几何均值为 0.958978，高于历史 `/v1` 固定 0.95 门禁，
因此合法返回 `reject_document_range_v4_scene_profile_v3_calibration`，未物化 1 GiB/2047 MiB
阶段，也未产生 candidate/hash。该报告及决定不追溯改写。`/v2` 将性能合同修订为每个 workload
ratio 均不高于 1.00，且同阶段几何均值不高于 0.97；两个包含边界必须独立通过，其余语义、容量、
资源、故障与清理门禁不变。只有新的 clean formal run 可以产生 `/v2` candidate。独立 5 Parser
实验尚未到达。新的 clean `/v2` formal run `20260805T105039279Z` 在 commit
`adbaa921c28ac962ef83712c60cdfea7299ad952` 上完成 planning 12/12、fault 88/88、density
16/16、capacity 4/4 与 source release 34/34；low-density ratio 为 1.136296，high-density
ratio 为 0.874335，几何均值为 0.996746。因此单项 1.00 与均值 0.97 两条门禁均失败，正式返回
`reject_document_range_v4_scene_profile_v3_calibration`。该 run 耗时 353.419 秒，未物化
1 GiB/2047 MiB 阶段，corpus 清空且未产生 candidate/hash。`/v2` identity 保持拒绝证据，
不在原 identity 上重试或调参；5 Parser 实验仍未到达。
热 lane 证据已经
证明“最大成功 total spill × 2”无法约束单 lane 偏斜，因此后续公式必须基于成功样本的 per-lane
峰值与不可变 32-lane 结构上限；合同固定 2/1 headroom、1 MiB per-lane rounding，并以 checked
`32 × reviewed_per_lane_spill_bytes` 得到 session 值。不能根据单个现场失败直接提高
32 MiB。`TODO(document-range-v3)` 的 deadline 配置化已在该 replacement-profile 切片完成：
reviewed deadline 只能由正式 first-touch 证据推导并写入验证后的 profile，600000 ms engine 上限
不可配置。非法或超限 deadline 返回 `parallel_profile_invalid`、保留旧 active profile 且启动零
Parser；未增加裸 CLI deadline 参数，也未修改 v3 的 120 秒或 completion baseline identity。
只有最终 profile version/hash 同时通过语义、容量、资源与性能门禁后，
才可再次申请代表性读取授权。当前 `/v2` formal calibration 已因上述双性能门禁正式拒绝，
没有产生 replacement candidate。
下一步已改为独立、非裁决的
`unity-yaml-document-range-v4-crossover-measurement/v1`：保持现有 128 MiB v4 轴，按
256 MiB、512 MiB、1 GiB、2047 MiB 和 low/high-density 两类 generated workload 形成 8 个
cell，对应约 2/4/8/16 lanes。每个 cell 先记录一次 first-touch pair，再以
`AB / BA / BA / AB` 记录四组 warm pair；保存全部原始 attempt、paired ratio、median、min/max、
MAD 与 relative span。该 identity 不使用性能阈值，普通退化或 route failure 只进入结果并继续后续
cell；仅 source/meta 变化、partial commit、清理失败、超过 32 lanes、resource/storage guard、
固定 600000 ms deadline 或 telemetry 失真可中止。结果只允许
`measurement_completed`、`measurement_completed_with_route_failures`、
`measurement_aborted_by_safety_guard`、`measurement_invalid`。该任务不产生 candidate，不选择
activation threshold，不进入 5 Parser，也不读取代表性 Scene 或启动 Unity。完整 generated baseline
记录后，才评审是否需要独立 5 Parser 实验。compact generated contract 已通过 8/8，正式 8-cell
measurement `20260805T125507353Z` 已在 clean commit `18e27cc` 上以
`measurement_completed` 完成：耗时 916.607 秒，8/8 cells、80/80 attempts、32/32 warm pairs，
2/4/8/16 lanes 全部匹配，route/safety/telemetry failures 均为零，storage 9/9、source release
8/8 且 corpus 为空。low/high-density paired median 从 256 MiB 到 2047 MiB 依次为
0.881247/0.840031、0.892226/0.835202、0.898346/0.878877、0.947046/0.941209；最后一个
high-density cell 保留一组 1.112576 的较慢样本与 0.192472 relative span。最大 Peak Working Set
为 1316409344 bytes，最大 v4 logical source-read amplification 为 2.468981。该结果只建立基准，
未选择 threshold 或 Parser 数量；该基准自身不能隔离 4 到 5 lanes 的边际影响。报告 SHA-256 为
`868e46535e05c6024267e4e07f67e29d64ef52f448b535218206f079a8ee69eb`。
后续评审已接受独立、非裁决的
`unity-yaml-document-range-v4-four-to-five-lane-measurement/v1`。该合同在每个 pair 内固定同一
640 MiB generated source、workload、Parser/Provider、boundary/tail/merged-range、batch、spill、
deadline、integrity、reduction、环境与遥测；唯一外部 treatment difference 是
`target_range_bytes`：160 MiB 必须产生 4 个完整 range/worker/Parser，128 MiB 必须产生 5 个。
range 大小、增加的 worker-local data path、planning probes、调度、CPU、I/O、内存、spill、
reduction 输入数和 wall time 均作为 4 到 5 的因果结果记录，不作为额外实验轴。每类 low/high
density workload 先执行 first-touch `AB`，再执行 warm `AB / BA / BA / AB`；主结果为
`five_lane_wall / four_lane_wall`。性能不设通过阈值，只有正确性、source/meta 稳定、partial
commit、资源与清理、32-lane 上限、storage/deadline 和 telemetry 可以中止。
compact generated contract `20260806T023902234Z` 已通过 8/8：同一 20 MiB source 上 10 次
attempt 精确产生 4/5 lanes 与相同的最大 Parser 并发，语义、source/meta identity、终态 ownership
和 generated cleanup 全部通过。正式 640 MiB measurement 尚未执行，未读取代表性来源、未启动
Unity、未产生 candidate 或 threshold。
经提前通知后，clean commit `cf67d7f` 上的正式 generated run `20260806T024306816Z` 已以
`measurement_completed` 完成 2/2 cells、20/20 attempts 与 8/8 warm pairs；4/5 lane 规划和
最大 Parser 并发全部精确，route/safety/telemetry failures 为零，storage 3/3、source release
2/2 且 corpus 为空。low/high-density 的 `five_lane_wall / four_lane_wall` paired median 分别为
`1.017763` 与 `1.016555`，对应范围 `0.996541..1.029285` 与 `1.008622..1.026693`。在这两个
固定 640 MiB generated workload 上，5 lanes 均未降低完整 wall time，但该 identity 不以性能
裁决，也不据此选择生产 lane 数。low-density Parser span 中位数从 `3.820680s` 降至
`3.041078s`，high-density 从 `3.189748s` 变为 `3.473318s`；第五个 planned boundary 使逻辑
source-read amplification 从约 `2.30` 增至 `2.40`，独立 integrity lane 仍约 `6.1s`。这说明
内部因果链已被完整记录，不能把结果推广为“4 lanes 全局最优”。报告 SHA-256 为
`94cd5398300f18998c5500f6b9a986cdd2412b0980ded364d55989144dfc5cd2`，未读取代表性来源、
未启动 Unity、未产生 candidate、threshold 或 publication。
该测量数据已接受，当前版本后续开发与验收比较回归到精确 4 range/worker/Parser 作为参考基线；
5+ lanes 的性能优化移入后续独立版本迭代。该决定不把 4 lanes 写成引擎上限或生产最优值，
不激活 profile，也不改变 `target_range_bytes` 自动规划和不可配置的 32-lane 安全边界。
用户参数边界现已冻结为 `unity-yaml-document-range-v4-user-settings/v1`：处理模式与 Provider
触发大小属于普通设置，`target_range_bytes` 与有界 deadline 位于默认折叠的 Advanced 区域。
高级 override 可以产生 5+ lanes，并继续受正确性、安全、32-lane capacity 与完整失败合同约束，
但当前版本不提供对应性能承诺；原始 `worker_count`、`parser_count` 与内部资源参数仍不开放。
`manual-large-scene/v1` 已具备资格但仍默认关闭，持续暴露
`manual_required`、stale/unknown 和最后手动结果，并把未完成 Scene 覆盖记为 `DEFERRED`。

当前开发阶段将大型 Scene 路线标记为 `development_accepted`：已有的完整文件基线、
同一 Parser 的独立 range/worker/Parser 安全合同、4 range/worker/Parser 比较基线以及
4 到 5 lane 的控制变量测量足以支持回到主线开发，不再要求新的独立 Scene 性能实验。
该标记只接受开发路线和当前验收策略，不等同于 `Acceptance B PASS`、生产 profile 激活、
性能 SLO 或正式 `0.3.0` 发布批准。后续代表性工程验收只需在完整流程中验证正确性、资源
归零、失败原子性、恢复和 Editor 共存，并记录耗时；只有明显的资源、截止时间或完整性异常
才重新打开该边界。新的 strict Parser challenger 保持 deferred，除非出现新的、可复现的
正确性证据触发它。

用户设置 storage/schema、effective candidate 合成、Unity Window 与生成/EditMode 覆盖已经完成；
`resdb-index-worker-request-v3` 已在 Manifest 工作前同时固定 execution profile 的 ID/version/hash/epoch/完整
limits 快照，以及 settings hash/epoch 与独立的 effective-profile hash。automatic admission、planning、
单 session gate、integrity/reduction、单次原子 Provider attempt
与有界收据现已接入 Worker：`off`、`manual_only`、阈值以下和 Provider capability 未授权均保留普通
路线且不启动 v4 Parser；一旦准入，planning、执行、取消、cleanup、receipt 或 Aggregator 失败均以
零 v4 Facts 终止 Worker，不允许退回普通 Parser。`resdb-index-worker-result-v3` 保留固定形状的
settings identity、路由/终态计数、有限 reason counts 和顺序无关摘要；只有成功准入的来源写独立
详细收据，单份硬上限为 256 KiB。新增生成合同与既有回归在接入端到端发布用例后通过 78/78，
未读取代表性大型来源，也未启动 Unity。

当前完整 Worker 在 v4 admission 前仍先通过 Stable Reader 完整读取并封存 source/meta pair，随后
v4 执行自己的 planning、Parser、integrity 与 reduction 读取；详细收据以 `identity_read_bytes` 单独
记录前者。因此独立 v4 measurement 不能直接视为完整 Worker 耗时。完整 external Worker 到
immutable generation publication 已通过有界 256 MiB 生成输入接通：两个完整 YAML documents 精确
规划为 2 range/worker/Parser，2 个 Parser 并发完成后汇总为单次 `unity_yaml_v1` Provider attempt，
发布一个 `valid_complete` generation。result-v3、详细收据、零 fallback、source/meta identity、
SQLite integrity、终态 ownership 与进程退出后的及时删除均通过，生成大型来源残留为零。

当前执行顺序固定为：先完成生命周期修复及 focused recheck，再完成一次更新 runtime 的
Fixture focused recheck；随后建立当前 External Worker 的分阶段耗时基线，基于数据决定校验、
重复读取或 I/O 的优化；最后才进行代表性工程的只读预评估和一次手动授权运行。该顺序不授权
在前置 Gate 关闭前重复 Full Index、部署旧 runtime 或启动大型工程。

下一主线继续仓库 fixture 与代表性工程的覆盖、资源、自动维护和恢复验收。任何代表性大型来源读取
仍需提前通知并单独授权，且功能通过、性能通过和已接受的覆盖边界必须分别记录；合成或仓库 fixture
结果不能替代该阶段结论。

代表性工程完整构建前的 Stage 4A 入口现冻结为
`resdb-representative-project-entry/v1`。它只消费预先锁定的脱敏 JSON，绑定产品/runtime/settings
identity、数据集聚合锁、`target_range_bytes` 驱动的自动 lane 预估、不可配置的 32-lane capacity、
执行 profile、memory/disk/deadline headroom、rollback/freshness 与单次授权。4 lane 仍只是当前比较
基线，不是固定 worker/Parser 数；任何 capacity、资源、identity、freshness 或授权失败均返回明确的
fail-closed reason，不 clamp、改 target 或 fallback。该合同本身不扫描工程、不读取大型来源、不启动
Unity/Worker 或完整构建。离线 harness、严格 codec、canonical aggregate/profile hash、项目本地原子
报告与 11 个入口合同用例现已接通。

Stage 4A 的私有数据集准备器现按
`resdb-representative-dataset-manifest/v1` 接通：调用方显式提供非重叠 root 与 production exclude，
pre/post inventory 经有界外部排序后必须逐字节一致；每个 `.meta`/source 以单一活动内容流和强 Windows
file identity 完整哈希，indexed pair 在 source 后再次复核 `.meta` seal，最后逐路径重新打开并比较强
identity。失败、取消、reparse、同长度漂移、越界或既有输出均清理 owned staging 且不替换最终目录；
成功只通过同卷目录 rename 发布 `manifest.json` 与 `records-by-path.jsonl`。该命令不推导 settings、
routing、profile、资源余量或授权，也不启动 Unity/Service/Worker/Parser。

8 个纯生成、项目本地 fixture 已覆盖确定性、聚合、missing/orphan、源不可变与句柄释放、identity drift、
取消清理、containment/nonreplacement 和 reparse 拒绝。独立的
`resdb-representative-project-entry-composition-request/v1` 现已把同一 capture 下的锁定 dataset、显式审核
输入、生产 Project Control/parallel settings 和不可变的 `ProductionIndexJob` Worker limits 只读 observation
合成为 `entry.json`：composer 只推导 Provider/routing/lane projection、canonical dataset/profile lock、精确
资源需求/非负余量和 freshness expiry；不读取 project source，不猜 database estimate、safety、authorization
或 execution limits，不 clamp 33-lane estimate，也不覆盖既有 entry。request 中完整的 reviewed locked profile
必须先通过自身 canonical hash；entry 数值来自实际生产 limits 和 settings。现有 4 GiB Worker input limit 等
阻断会原样进入 entry 并由 preflight 返回稳定 reason，而不是被 composer 自动抬高或写成已激活 profile。

5 个 composition fixture 已覆盖 100k-resource 投影、源文件独占时零 source access、实际 4-lane 与保留的
33-lane 估算、settings/profile drift、input/resource pressure、严格 request/JSONL、manifest lock、canonical
顺序、同 capture containment、nonreplacement、staging cleanup 与 CLI dispatch。完整 Project Service 合同
通过 102/102，Sidecar 离线生产嵌入回归通过 44/44，编译为 0 warning/0 error。独立授权的私有 dataset
capture 仍保持本地且未被 composer fixture 消费；真实 entry 组合与完整构建仍是分离步骤，并继续服从
各自的 observation、通知、授权和 fail-closed 边界。

当前切片冻结 `resdb-production-execution-profile/v1`：package-owned registry 中的每个 ID/version/hash/完整
Worker limits tuple 均不可变，项目本地只保存原子 active binding 与单调 epoch，Worker request 固定完整快照，
Composer 与生产 request creation 必须解析同一个 active tuple。当前 `acceptance_pending/v1` 保持原值作为
bootstrap；开发阶段允许通过新的审核 profile 放宽累计 input、单 source、candidate database 与完整构建
deadline，以先跑通 package 完整链路，但不得放宽单 Worker、lane capacity、实时 memory/disk、取消、句柄
释放、staging ownership、源不可变、原子发布和回滚边界。未知、损坏、漂移或激活失败必须保留旧 profile
并明确失败，不允许静默回退。

package registry 现已加入默认不激活的 `development_validation/v1`：其 canonical hash 为
`f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9`，只把累计 input 提升到
128 GiB、candidate database 提升到 8 GiB、完整构建目标提升到 30 分钟、hard elapsed 提升到 2 小时；
单 source 仍为 4 GiB、Working Set 仍为 2 GiB，其余并发、内存、磁盘、取消、发布边界与 bootstrap
逐项相同。缺失 active binding 时仍严格选择 `acceptance_pending/v1` epoch 0。生成 Composer fixture 与
生产 external Worker fixture 均通过 activation kernel 观察并固定同一个 development tuple；注册本身不
激活 profile。Representative Entry 与 composition request 的时间协议上限已同步到 2 小时，避免 Worker
接受而 evidence 拒绝同一 tuple；该 registry 切片本身不提供实际激活入口。
完整 Project Service 生成合同通过 114/114，发布编译为 0 warning/0 error；测试中的 Composer 与 external
Worker 均未读取代表性大型来源、未启动 Unity 或 AssetDatabase。真实工程 profile 激活和完整构建仍需独立入口、
通知与授权。

正式 profile 激活现已接入独立的一深 Project Service request/claim/ack channel，不扩展既有三个普通命令槽。
request 固定 expected active ID/version/hash/epoch、目标 ID/version/hash 与完整项目/config/package identity；
Service 按 Editor observation、cancel、run control、profile activation、index admission 的顺序处理，并复用既有
idle、双 Worker lock、空 staging 与原子 active binding gate。stale CAS 与 running Worker 均写明确 rejected ack
且保留旧 profile；同目标返回 unchanged 且不改文件或 epoch；active binding 已发布但 ack 未写的恢复只接受精确
`expected epoch + 1`，不得产生第二次激活。畸形、foreign、未知或 hash 不匹配的 request 在原槽保持未 claim，
由 bounded status fail closed。Unity Window 后续只能生成该 request，不能直接写 `active.json`；CLI 与 MCP 仍无
激活权限。新增 7 个生成 fixture 后完整 Project Service 合同通过 121/121，编译为 0 warning/0 error；未启动
Unity、AssetDatabase、真实 Worker 构建或代表性来源读取。

Project Control 的 production producer 现已接入同一 channel：Setup 默认只显示 active tuple/epoch、queued 或
applying target 与最新 ack，固定 registry 选择和容量明细收在默认折叠的 Advanced；变更前显示当前与目标容量
确认。configuration、service status、control slot 或 profile 状态错误、running/draining、request/claim 已占用
或目标未变化时禁止提交。一次确认只 create-new 写 request，Window 不写 `active.json`。Supervisor 在首次完整
generation 前可由合法且项目绑定的 activation request 或 claim 启动；畸形、noncanonical、unknown、hash
mismatch 或 foreign 状态在启动前 fail closed，ack 本身不是启动原因。CLI 与 MCP 仍不获得激活权限。

该 producer slice 已通过 Unity 2022.3 实际 Bee/Roslyn 编译、0 error/warning Console 检查、39/39 个不读取资源的
EditMode 控制面回归和 121/121 个完整生成 Project Service 合同；Project Control 可从正式菜单打开。验收未发出
索引命令、未打开 Scene、未运行真实 Worker 构建，也未读取代表性来源。

### 10.1 Fast Full Rebuild 重构路线

TASK-021 的规范合同已冻结于
[Fast Full Rebuild Contract v1](contracts/fast-full-rebuild-v1.md)。该合同只定义
Fast/Forensic 边界、Evidence、Source Epoch、容量、迁移和投影门禁；实现与真实运行仍按
后续任务和单独授权推进。

现行 Fixture Runtime 已激活 v1；后继
[Full Rebuild v2](contracts/fast-full-rebuild-v2.md) 统一承接 Unity 导入回调和
`.meta` 覆盖的新语义，仍未激活。以下历史 v1 设计与验收数字保持原口径；
v2 的执行范围以自身合同及 TASK-066、TASK-065 的当前任务定义为准。

TASK-020 的一次脱敏代表性 capture 共耗时 `3295.344s`，其中 `stable_capture` 为
`3009.985s`（`91.34%`）。receipt 记录读取 `72.581 GiB`，平均吞吐
`22.554 MiB/s`；opaque source 约 `41.961 GiB`，占 source bytes 的 `58.66%`。
该证据说明主要问题不是外围复核门槛，而是当前稳定读取策略对不需要正文解析的资源仍执行了
完整内容读取。TASK-020 自身已完成且数据可信，但不能作为 Full Rebuild 性能 PASS。

产品运行模式拆分为两条明确路径：

- **Fast Full Rebuild** 是默认用户路径，必须保持完整索引语义、源不可变、失败原子性和
  generation publication 正确性，并满足 `<=600s` 目标。
- **Forensic Capture** 是显式诊断路径，可以执行更强的逐文件内容封存与复核；其耗时不得
  混入或替代 Fast Full Rebuild 的产品指标。
- 两条路径必须拥有不同的 command/profile/result identity，禁止静默从 Fast 降级到 Forensic。

第一版 source route 与 Evidence 冻结如下：

- `.meta` 单次流式读取，同时完成解析和完整内容 SHA-256；最终稳定性只复核强身份。
- allowlisted 普通 Unity YAML 使用一个 source 流同时完成严格 UTF-8、Parser、SHA-256 和
  稳定性确认，不再由 Stable Reader 与 Provider 重复完整读取。
- `.cs`、`.shader`、`.lua` 属于 `code_target`，仅记录强身份，不读取正文；不解析 Lua 动态、
  配置或字符串引用。
- `.luac` 与普通二进制资源属于 `opaque`，默认只记录强身份。无法取得完整强身份时只允许
  版本化的有界 prefix probe 降级，并必须显式标记 Evidence 类型。
- 大型 Unity YAML 第一版继续复用现有 v4 独立策略，只补统一 route、容量与 telemetry；是否
  重构大型 YAML 数据路径由新 benchmark 决定，不作为 Fast 路线首个实现的前置条件。
  当前 Full Rebuild v1 已进一步冻结为 `full_rebuild_coverage_v1`：大型 YAML
  只保留身份并明确暂缓解析；其引用覆盖不被伪称完整。下文早期 v4 路由投影描述
  是历史设计输入，不能替代现行 v1 覆盖合同。

新 generation 统一使用 `source_evidence_kind`、`source_evidence_digest` 和
`source_length`。YAML 使用 `content_sha256_v1`，identity-only/opaque 使用
`strong_identity_v1`，有界二进制探针降级使用 `strong_identity_prefix_v1`，`.meta` digest
仍是真实完整内容 SHA-256。旧 generation 只读兼容；新旧 Evidence schema 不做混合增量，首次
新 schema Full Rebuild 通过完整 candidate 原子切换。

正确性与并发边界保持不降级：

- Facts 先写入 provisional staging，只有 source/meta 最终验证通过后才允许事务提升。
- v2 Unity import-callback queue 必须早于唯一初始轻量 Inventory 接入；Manifest/candidate
  复用该 Inventory，构建期间已收到的事件持久排队，发布后串行更新。每个源的稳定性
  失败仍 fail closed，未收到回调不被 ResDB 解释为源状态。
- v1 历史最终轻量 Inventory 只比较路径与紧凑强身份，不重新完整读取 opaque/code
  source；v2 不执行该最终 Inventory。
- 引入 Worker 进程级 Global Capacity Governor，统一管理 `metadata_io`、`content_stream`、
  `parser` 与 `memory`。普通 source-heavy lane 与大型 YAML session 第一版互斥。
- 保留单 SQLite Writer、有界 FactBatch/backpressure、单 Worker publication ownership；不向
  用户暴露 Worker 或 Parser 数量。

性能判断先走合成与投影门禁：identity-only 并发比较 `1/2/4/8`，ordinary YAML 比较
`1/2/4`，大型 YAML 只回归现有四 Parser 路线，并增加 mixed synthetic benchmark。允许只读
现有 Dataset JSONL 生成脱敏的后缀与大小桶 histogram，但不得为投影重新打开 source。预测
`<=600s` 才进入一次人工授权的真实 Full Rebuild；`>600s` 且 `<=750s` 继续优化最大卡点；`>750s`
停止真实运行计划并返回架构优化。这是旧严格投影合同；TASK-064 已另行实现
明确不确定性的 v1 advisory 风险判断，未改变旧严格 Stage B 的历史语义。
v2 的真实运行准入改由 User 基于正确性、资源余量、可观测性、取消和停止边界作有依据
的风险判断；`<=600s` 仍是完成后实测的产品目标，不是预测数值硬门槛。
正确性合同始终是硬门，不因投影或速度放宽。

当前路线按能力里程碑维护；TASK 编号只在任务卡实际创建时分配，不再为未来 backlog 预占编号。临时插入的
修复或验证任务不得迫使已完成任务改号，也不得改变产品能力的依赖顺序。状态统一使用 `DONE`、`NEXT`、
`PLANNED`、`CONDITIONAL` 和 `DEFERRED`。

已完成的合同、数据通道与验证基础设施：

1. `TASK-020-representative-stage4a-observability-attempt`：`DONE`，技术闭环完成、性能未通过。
2. `TASK-021-fast-full-rebuild-contract`：`DONE`，Fast/Forensic、Evidence、Epoch 与失败合同已冻结。
3. `TASK-022-rebuild-measurement-foundation`：`DONE`，建立可比较的分层 measurement 基础。
4. `TASK-023-source-evidence-schema`：`DONE`，新 Evidence schema 与 generation 迁移边界已完成聚焦验收。
5. `TASK-024-identity-only-lane`：`DONE`，code/opaque 强身份通道已完成聚焦验收。
6. `TASK-025-ordinary-yaml-single-stream`：`DONE`，普通 YAML 单流读取、解析、哈希、稳定验证和超时边界已完成聚焦验收。
7. `TASK-026-validation-storage-lifecycle`：`DONE`，作为临时插入的跨任务验证基础设施，已完成共享缓存、
   run 隔离、容量准入、严格 ownership、终态清理和有界 evidence；它不替代 Source Epoch 产品能力。

后续产品主线保持以下能力顺序：

1. **Source Epoch Convergence**：`DONE` 于当前生产主线。TASK-027 的 kernel、TASK-029 的生产路由
   集成和后续 TASK-031/052 闭合共同承接此能力；TASK-028 的早期失败历史不被追溯改写。
2. **Global Capacity Governor**：`DONE`，由 TASK-030 完成生产集成；用户界面仍不暴露
   Worker/Parser 数量。
3. **Full Rebuild v1 Production Activation**：`DONE` 于 Fixture 范围。TASK-052 激活用户入口，
   TASK-059/060/062 完成 v1 覆盖、查询和计时闭环；TASK-063 的真实 Fixture 操作获得功能 `PASS`，
   User 已接受其证据 `WARNING`。这不等于代表性工程 Runtime 或性能通过。
4. **Representative Projection Admission**：`DEFERRED`。TASK-064 的 v1 source-free advisory
   机制及生成夹具验收已完成，但未对私有 Dataset 执行，未取得代表性工程的实际投影结论。
   TASK-033 Stage A 已通过；旧严格 Stage B 缺少同一 capture 的 route/settings evidence。
   TASK-055 的集成捕获能力已验收，但 TASK-056 的唯一代表性 capture 在 3,600 秒
   deadline 取消，未发布新 Dataset。旧严格 Stage B 保持原有 BLOCKED 语义。
5. **Representative Full Rebuild v1 acceptance**：`DEFERRED`，TASK-064 已收束一次失败的有界尝试。
   TASK-064 已完成 Stage A advisory 与受控 Runtime 发布、准入；User 在 Project Control
   中只点击一次 `First Full Index`。该 external `full_rebuild_v1` 于约 131 秒后以
   `source_epoch_route_failure` 失败，未发布 generation，未进入 query-ready。
   这是正确性/覆盖路径的失败，不是完整重建耗时证据；`<=600s` 目标仍未验收，
   TASK-064 不授权重跑。当前 Runtime 仍执行 `full_rebuild_coverage_v1`。
6. **Full Rebuild v2 Unity import and meta coverage**：`NEXT`，设计合同见
   [Full Rebuild v2](contracts/fast-full-rebuild-v2.md)，整体尚未完成或激活。
   TASK-066 已按源码范围 `DONE` / `PASS` / evidence `COMPLETE` 关闭：实际 Editor
   writer 到 Service reader 的持久回调队列、fence 和单次 Inventory 边界已验收，
   focused queue `6/6`、相邻 lifecycle `9/9`；真实 Unity 回调与 Runtime 激活未验收。
   TASK-065 已按源码/生成 focused 范围 `DONE` / `PASS` / evidence `COMPLETE`
   关闭：缺失/冲突 `.meta`、基线发布、真实 path-scoped 增量 Fact 替换、持久队列
   确认、查询完整性/新鲜度和 Project Control 状态已形成源码集成闭环。Attempt 8
   统一 generation-control 内容比较并补齐 v2 查询字段，关闭 Query Manager 身份
   finding；构建 `0 warnings/errors`，TASK-065 `7/7`、TASK-066 `6/6`、相邻 v1
   `2/2`，合计 `15/15`，独立只读 Verifier `PASS`。旧失败与历史合同证据保留。
   v1 历史行为及已发布 generation 保持兼容；源码尚未提交，该源码阶段未改变 Runtime。
   下一能力门为 [TASK-067](tasks/TASK-067-fixture-v2-activation.md)。Stage A
   Attempt 1 已按唯一验证链停止为功能 `FAIL` / 证据 `PARTIAL`：restore/build
   通过（`0 warnings/errors`），首个 primary fixture 在读取 Source Epoch receipt
   时失败（`0/1`），其余五项主测试与四项相邻回归未运行。Coder 已停止，未准入
   Verifier、未重试。有界只读归因确认 fixture 在检查 Worker 发布成功前读取
   receipt，旧证据未保留 Worker outcome/reason，因此生产根因仍未确定。
   Attempt 2 已完成 fixture-only 诊断修正和唯一验证链，仍为 `FAIL` / `PARTIAL`：
   restore/build `0 warnings/errors`，首项 `0/1`，明确捕获 Worker
   `published=false / blocked / fast_full_rebuild_launch_failure`，receipt 不存在。
   其余五项主测试和四项相邻回归未运行，Coder 已停止，未准入 Verifier。
   Attempt 3 已补齐脱敏启动诊断并按唯一链停止为 `FAIL` / `PARTIAL`：restore/build
   `0 warnings/errors`，首项 `0/1`，明确定位 `Process.Start` 的 Win32 错误 `267`
   （目录名无效），生成 working directory 为 `289` 字符。长度/布局是候选根因，
   尚未通过路径修正验证；其余五项及四项相邻回归未运行，未派发 Verifier。
   Attempt 4 已仅修正受控生成目录及对应 ownership/cleanup，生产行为/断言未改。
   目录 `289 -> 213` 字符，最长案例 `221`，原 Win32 `267` 未复现；Worker 报告
   `published=true / converged` 且 receipt 存在。但严格终态
   `CompleteActiveFastIndex` 报 `external_index_recovery_identity_mismatch`，
   首项仍为 `0/1`、整体 `FAIL` / `PARTIAL`。restore/build `0 warnings/errors`，
   其余未运行，Coder 已停止，未派发 Verifier。有界只读归因已确认首个比较
   使用 record-instance equality，v2 ordered conflict-path collection 在独立
   canonical 读取后具有不同引用，导致相同内容被拒绝；这是既有合同下的内容
   比较缺陷，不改变产品语义，也不证明后续身份/哈希谓词已通过。Attempt 5
   已实现完整终态内容比较及七个紧邻子例，restore/build `0 warnings/errors`，
   空列表子例通过真实 adapter；非空子例的生成 resource path 使用 `.meta`
   后缀，违反既有路径规则，在 fixture 构造阶段失败。首组 `0/1`、其余未运行，
   整体 `FAIL` / `PARTIAL`，owned run 已清理。Coder 已停止，未派发 Verifier，
   未重试。Attempt 6 仅修正九处生成诊断路径 literal，生产代码未变；构建
   `0 warnings/errors`，前四主组及子例 1-5 PASS，第五主组的顺序子例却要求
   故意倒序的数据先通过 canonical validity，与既有 sorted-list 合同矛盾。
   主组 `4/5`，最后主组、四相邻及子例 7 未运行；整体 `FAIL` / `PARTIAL`，
   owned run 已清理，未派发 Verifier。按 workflow 完成有界只读归因：生产排序
   规则不变。Attempt 7 仅修正倒序子例的 validity 期待，保留精确拒绝、内容
   不等和真实 adapter claim/no-success-ack 检查；生产代码不变，构建
   `0 warnings/errors`，唯一原链 `6/6 + 4/4`、七子例全部 PASS，清理及不变
   状态通过。独立只读 Stage A Verifier 已返回 `FAIL` / `COMPLETE`，唯一
   `BLOCKER` 为 published v3 result 在 count=0 时允许缺失必填 conflict-path/
   truncation 字段，恢复时两次读取同一不完整文件仍可成功 ack/claim retirement。
   内容比较及既有六主组边界已确认，无其他冻结 finding；Stage A 尚未接受。
   Attempt 8 已仅修复 published v3 必填诊断字段存在性，并补齐同一 malformed
   persisted result 的 recovery 及紧邻缺失字段回归；保留 v1/non-published
   语义和全部校验。唯一原链 `6/6 + 4/4`、13 新旧子例全部 PASS，构建
   `0 warnings/errors`、cleanup `removed`，稳定状态不变。独立 finding-only
   Verifier 已返回 `PASS` / `COMPLETE`，原 `BLOCKER` 已关闭，无新紧邻 finding。
   结合此前完整复核已确认范围，TASK-067 Stage A 源码/生成前置闭环已接受；
   历史失败保留，未重启全审、不授权部署或实跑。真实 Fixture 激活仍未完成。
   接下来的
   Stage B 受支持 Runtime 发布与 live admission、Stage C 唯一一次手工 Fixture
   重建及有界 Unity 回调实测、Stage D 只读查询/SQLite/计时/后继链复核均保留
   各自授权门。User 已单独授权 Stage B 一次受支持发布、launcher 校验及随后
   有界 live admission；Stage B Attempt 1 已在预检驱动的非规范 source-hash
   排序处停止为 `INCONCLUSIVE` / `PARTIAL`，不构成产品缺陷或源码漂移证据。
   Attempt 2 直接复用原 helper，源码快照、工程绑定/opt-in、九 locks 均 PASS，
   但 protected-state 驱动因 `.meta` 路径名停止为 `INCONCLUSIVE` / `PARTIAL`；
   保护集合未完成校验，发布/launcher/live 仍未运行，writer 已释放。
   Planner 已做有界静态归因；User 接受仅固定八个保护文件（含其 `.meta`）
   的行政只读哈希核对，资源扫描/解析/修改仍禁止，并授权恢复 Stage B Attempt 3。
   原发布完整性、冻结身份和旧 Runtime/证据保护保持不变；尚无操作激活。
   原八条清单及缺失标记已从既有记录恢复并写入任务卡。Attempt 3 全部发布前置
   已通过：六个现存保护文件共 `18,204` bytes、两条既有删除态保持，规范汇总匹配。
   唯一受支持发布已 `PASS`，exit `0` / `33,295 ms`；新 release 为
   `20261002T132240379Z-9a016f75c706`，manifest/pointer `245/245` 和唯一
   launcher `-ValidateOnly` 均 PASS。最终 post-invariance 驱动在解析阶段报错，
   命令体未执行；整体证据 `PARTIAL`、Stage B closure `INCONCLUSIVE`，writer
   已释放。未证明源码/保护态漂移，也不构成 Runtime 发布失败。拟仅补一次独立
   只读 post-invariance；User 已授权的独立补证已停止为 `INCONCLUSIVE` / `PARTIAL`。
   整轮 `670.627s`，预算守卫在 AST/body 前触发，没有任何新 invariance 证据。
   这是验证准备/预算编排耗时，不是 Runtime 或索引耗时。两角色已停止；Planner
   暂停同类补证派发。User 已接受本任务的行政 owner 调整；Planner 的固定核对
   已通过：287-path source、九 lock 逐项、八项保护身份、pointer/manifest 绑定
   均匹配，单次进程/冲突快照为 Unity/Service/Worker `0/0/0`、旧 bridges `4`，
   request/claim/三类 staging 全 `0`。三组执行耗时合计 `1,208 ms`，不含准备和
   沟通，不作为总轮预算或索引耗时。遗漏行政证据已补齐，不重发、不重跑成功链。
   User 已报告正常打开 Fixture；独立 single live 准入已完成为 `NOT ADMITTED` /
   `PARTIAL`（约 `197s`）。ResDB status成功，新 selected Service Runtime 实际
   在运行且 owner/heartbeat 有效、idle、Worker和request/claim/staging全0；
   但既有 `unity_fixture` project/resources 指向 Balance，不能证明Fixture
   编译 readiness。这是连接前置不匹配，不是产品失败，旧Result不改写。
   后续诊断确认两个工程共享既有服务器；User授权的一次客户端实例选择已成功，
   当前真实project-info为FixtureProject，canonical状态不编译/不reload、idle、
   ready且不stale。该前置仅在父客户端已纠正；User 授权的独立 finding-only
   复核已在唯一 project-info probe 首错停止：Verifier 客户端仍指向 Balance。
   结论 `NOT ADMITTED` / `PARTIAL`，probe `0.1s`（不含准备），未继续
   readiness/Console/ResDB/live 检查；Verifier 已停止。这是客户端路由前置，
   不是产品故障，也不否定父客户端成功证据。User 后续授权的 Verifier 自己
   客户端一次 Fixture 选择及有界复核已 `PASS / COMPLETE`，总耗时约
   `124.257s`（含准备）。路由/readiness finding 已关闭，Console error `0`，
   selected live Service 有效且 idle，Worker/request/claim/staging 全 `0`。
   当前可见 bridges `4` 均为旧 release，未证明具体 transport bridge 归属，
   按已披露 side-by-side 限制保留。Planner 结合此前接受的发布/行政证据
   接受 Stage B；角色均停止，不重跑源码/发布、不启动重建或激活 v2。
   历史v1 generation证据保留。User 最新已报告唯一一次手工 Full Rebuild 点击，
   独立早期只读证据已确认 external manual baseline 终态 published、唯一
   Worker launch/最大并发 `1/1`，并区分此前 internal Incremental，无需 Cancel。
   独立最终报告为 baseline 功能 `PASS` / 证据 `PARTIAL`：canonical
   `full_rebuild_v2`、v3 发布链/coverage v2、SQLite `user_version=7` 且
   integrity/quick check `ok`、有界查询 schema `3`/caught_up 均确认。
   Service job `1.2979414s`、Worker result `868ms`、Worker peak 约 `56.73 MiB`。
   复核报告准备超过 `600s`，Planner 已停止补证并仅收回已有观察；不是重建超时。
   Worker phase `worker_timing_missing`、post-run Console 归属缺口及
   project/query edge-count 口径 FOLLOW-UP 明确保留，未推断索引损坏。
   Verifier 已停止，完整 callback/激活闭环仍未完成，不重跑 baseline。
   [TASK-068](tasks/TASK-068-rebuild-diagnostics.md) 已按源码/生成范围
   `DONE / PASS / COMPLETE` 关闭：v3 handoff/result 的 Worker phase receipt
   生成与 Service canonical identity 接收、诊断故障隔离及 staging 外保留已闭合。
   project `edge_count` 修正为 published database 去重关系数，query evidence
   和 Worker facts 保持各自单位，不把 `21/21/11` 差异推断为损坏。最终 focused
   `6/6 + 9/9`、构建 `0 warnings/errors`、cleanup `removed`，独立 standard
   Verifier `PASS`；`10/10` 文件和 `9/9` lock 哈希精确匹配，复核在硬预算内返回。
   TASK-068 两个源码角色均停止，TASK-067 历史 `PARTIAL` 不改写。
   User 已授权 TASK-067 的新诊断 Runtime 更新 → 人工正常重开 → 三个小资源
   回调实测及清理 → 独立只读复核串行链。R1 已发布新诊断 Runtime，`PASS / COMPLETE`：
   publish exit `0` / `33,001 ms`、manifest `245/245`、pointer 绑定及一次 launcher
   校验通过；保护状态、旧 releases/bridges 和 generation/queue 保留。Coder 已停止，
   User 已报告 Fixture 重开；L1 在首次 inventory gate 停止为 `NOT ADMITTED /
   PARTIAL`，现有客户端只见 Balance、不见 Fixture，selection `0`，未 probe 后续
   readiness/live Service/Console。该失败保留为外部前置而非产品 FAIL。
   User 于 2026-10-04 授权的 L1 Attempt 2 已证明 exact Fixture selection、
   工程就绪、实际 live Service 使用新诊断 Runtime 和 v2 查询兼容。后续 canonical
   evidence reader 在 PowerShell 解析阶段失败，未重试；owner/heartbeat 与完整
   idle/Worker/queue/staging 闭环未证明，仍为 `NOT ADMITTED / INCONCLUSIVE /
   PARTIAL`。L1 Attempt 3 corrected reader 语法校验后唯一执行通过，完整 owner/
   heartbeat、idle/Worker/queue/staging 准入已闭合，`PASS / ADMITTED / COMPLETE`。
   Coder 已释放 writer；既有 C1 创建前 exact-root ownership guard 已 `PASS /
   COMPLETE`。User 于 2026-10-05 将第一步委托给 assistant：使用现有 native Unity
   MCP 工具创建约定小资源及 Prefab-to-A。首轮 folder/两 Material/Cube/shared-A
   成功，Prefab 工具按新 Cube 返回 ID 定位失败，首次失败即停且未重试。仅本次
   新建对象/资产已全部 native cleanup，root/meta absent；callback/query 证据
   `MISSING / NOT RUN`，结果 `INCONCLUSIVE / PARTIAL`，writer 已释放。等待明确
   Prefab target contract 与新限域尝试决策。User 已授权 C1 step 1 Attempt 2：
   同一 Coder 已只读确认 Prefab 仅按 exact name 定位、不支持 raw ID；计划按唯一
   name 与新建 ID 绑定。Attempt 2 首个 create_folder 却遇到 catalog/filesystem
   不一致：磁盘 root/meta absent，工具用旧已删除目录 GUID 报 Unknown/non-folder。
   首次失败即停，创建数 `0`，无需清理，结果 `INCONCLUSIVE / PARTIAL`，writer
   已释放；等待目录存在性/GUID 语义的只读归因或人工路径决策，不叠加 Attempt 3。
   User 后续授权既有 MCP 功能在 frozen C1 范围直接串行推进。Planner 只读确认
   create_folder 把 recently-deleted GUID 当作存在资产；existing-only GUID为空且
   loaded asset/folder均不存在，无需 catalog/产品修复。使用受限 MCP 内存标准
   Editor API 仅创建原固定目录，然后回到原 native 材质/Prefab 操作；每步真实
   callback/query PASS 后才推进下一步，缺证据即停。R1 不重跑，不修改源码/配置。
   Attempt 3 创建三资源与精确 ID 临时 Cube 清理成功，但自然观察 queue head/
   observations/ack 均为 `0`，generation 未推进，查询未找到三资源。保留 owned
   三资源用于诊断，`INCONCLUSIVE / PARTIAL / NOT ADMITTED`，writer 已释放；
   Planner 仅做有界只读回调归因，不继续修改/移动/删除，不强制刷新或启动 D1。
   后续 frozen C1 MCP 常规操作无需逐项批准，但前一步真实证据门必须通过。
   只读归因已闭合：旧 producer activation 文件缺失会令回调提前返回，且 Editor
   settings 与外部 production config 的 project identity 不一致会令后续 ingress
   拒绝。等待 User 对 v2 正式入口的启用/身份一致性源码修复决策，不补旧 marker。
   User 已冻结 [Project Binding and Admission v2](contracts/project-binding-and-admission-v2.md)
   的目标身份/启用/校验原则（`INACTIVE / NOT IMPLEMENTED`）：单一工程身份来源、
   统一本地副本身份规则，分离 legacy 前置并保留写入/跨进程正确性检查。当前继续
   对齐 admission/capture/result/notification 职责及迁移边界，未派发源码修复。
   User 已确认 `Initialize Project` 同时接入并启用变化记录，但不枚举/读取资源树
   或自动建索引；First Full Index/Full Rebuild 是独立执行动作。当前仅合同落盘，
   本地启用/版本格式及具体迁移保存机制仍待落地，不实际初始化或重写配置。
   User 已冻结开发阶段显式换代：沿用权威工程 ID，旧配置/索引/receipt 保留原身份
   与摘要；不匹配新绑定时提示需要新基线，另行授权 Full Rebuild。复杂自动无损
   迁移与 ID alias 延后，当前仅设计落盘，不执行迁移或清理。
   User 已确认显式 Initialize 可以使轻量 Service 就绪，但不能自动开始首次索引；
   接入/变化记录与 Service 就绪分别报告。就绪失败保留身份、队列及既有索引，
   提供有界 Retry Service 与明确原因，复用正常启动入口，不把 MCP Repair、删
   Library、改 ID 或强制重开客户端作为兜底。多 bridge/单 Query Manager 架构保留；
   身份换代必须同步 Service/bridge 的 pipe 与握手，验收同副本多会话及跨副本隔离。
   以上仍为未激活设计，不授权启动/重试、源码修改或新建索引。
   User 已冻结具体格式/结果原则：沿用 ProjectSettings 权威身份，版本化升级本地
   control/project.json 承载绑定、实例规则版本及 capture_enabled，不加并行 marker；
   共用现有 settings 实例算法。启用/暂停/重试不改变索引兼容性指纹，但启用变化
   使回调缓存失效，文件完整性与旧 config_hash/摘要语义保留。录入明确返回
   recorded/ignored/not_enabled/failed，sequence 不再充当 PendingCount。
   [TASK-069](tasks/TASK-069-project-adoption-closure.md) 已授权为 DOING：统一版本化
   binding/指纹、Initialize/Service 恢复、真实回调录入及多会话消费者兼容，源码/
   生成范围，两个 deep Profile 串行。原两次验证均在 Sidecar locked restore 报
   `NU1004`。新授权的图隔离 Attempt 3 已返回：Harness restore PASS，首次 Harness
   build 为 0 warnings / 5 errors；共享身份方法声明类型与调用方不一致，相邻 fixture
   缺 settings 类型命名空间引用。Sidecar 生产 restore/build 及 focused `12 + 6`
   均 NOT RUN，旧 `NU1004` 尚未证明关闭，overall `FAIL / PARTIAL`；cleanup `removed`。
   同任务三文件修复的 Attempt 4 已返回：Harness restore/build PASS，0 warnings /
   0 errors；原编译接线已闭合，但随后产物校验的集合形态导致 `.Count` 属性错误。
   Sidecar 生产 restore/build 与 `12 + 6` 仍 NOT RUN，overall `INCONCLUSIVE / PARTIAL`，
   cleanup `removed`，预执行卡片归档保留，该次 writer 已释放、Verifier 未准入。
   Attempt 5 已停止：集合归一化通过五个 Harness 输出校验，Harness restore/build PASS；
   production Sidecar locked restore PASS，旧 `NU1004` 在该快照闭合。但真实 production
   build 因 Program 两处 Harness 测试类引用不可用而失败，上层 `MSB4181` 为后果；
   `12 + 6` NOT RUN、Verifier 未准入。wrapper 50.195s，完整准备/取证/报告收口约
   762.262s，超 600s 预算，overall `FAIL / PARTIAL`，cleanup `removed`，writer 已释放。
   User 已接受三条测试/生产构建职责约束，先写入 workflow/card，再完成同任务
   Attempt 6：现有 project-binding selector 的 Harness 边界已修正，真实双图
   restore/build 与每图五模块产物校验均 PASS、0 warnings/errors。主组 `10/12`，
   两项 Service readiness/retry 因 Query Manager reachable timeout 失败；相邻
   `0/6 NOT RUN`。overall `FAIL / COMPLETE`，完整验证/报告331.757s、wrapper51.158s，
   cleanup `removed`、writer 已释放、Verifier 未准入。只读归因已收敛：初始 processing
   `Stopped` 被 host 当作退出，刚建的 broker 随即释放。已授权的 Attempt 7 完成
   host 生命周期和两组 fixture 早退诊断修复，双图 restore/build/产物均通过，
   `0 warnings/errors`、主组 `12/12`、相邻 `6/6`、生命周期子边界 `4/4`，cleanup
   `removed`，Coder `PASS / COMPLETE`；wrapper35.256s、完整验证交接168.237s。
   首次完整独立 S1-S4 复核为 `FAIL / COMPLETE`：唯一 P1 是换代保留的旧身份队列
   仍占唯一 capture root，新的正式 binding 后续录入被旧 head 身份拒绝。host/
   shutdown/Pause 修复已确认，不能凭 tests PASS 关闭整体任务。复核529.515s，
   超target300但未超hard600。User 已批准开发期显式重置，已同步 workflow/合同/
   TASK-069 当前验收：保留一个固定队列，不要求旧队列兼容或无损迁移；显式不兼容
   换代可重置完整队列有效状态，需证明新 capture/Service 读取闭环。普通初始化/
   Retry/启停不自动清空；丢弃未应用变化不能冒充 caught_up，需明确 baseline/rebuild。
   原 FAIL/P1 保留；User 已授权同任务 Attempt 8 源码/生成修复及稳定 PASS 后独立
   finding-only 复审，覆盖固定队列和旧可复用应用进度，不做迁移或多 namespace。
   唯一双图12+6链已停止为 `FAIL / PARTIAL`：两图 build 均0 warnings/errors、
   五输出 provenance通过，primary11/12；transition未知 observation归属断言失败，
   adjacent0/6 NOT RUN。receipt/归档/单次重建绑定一致，cleanup removed，writer已释放。
   未重试、未准入Verifier；失败原因待有界归因，不自动 Attempt 9。未删除真实队列、
   未放松身份校验或自动索引；原P1未关闭，C1仍为 NOT ADMITTED。
   有界只读归因确认 fixture期待了未到达的后续错误文本。User已授权Attempt9：
   只对齐该fixture精确预期/诊断，生产不变；一条原12+6链，完整稳定PASS后独立
   原finding/紧邻回归复审。无重试或自动Attempt10，真实C1仍不准入。
   Attempt9现已稳定 `PASS / COMPLETE`：两图零warning/error、primary12/12、adjacent6/6、
   cleanup removed；独立finding-only复审 `PASS / COMPLETE`，原P1 CLOSED、无新紧邻finding。
   TASK-069源码/生成范围DONE，复核358.032s超target300但未超hard600；真实C1仍NOT ADMITTED。
   TASK-067已落盘连续R2 -> C1r -> D1：受支持Runtime更新、正式Initialize/显式旧开发队列
   重置、复用保留资源的修改/移动/删除/查询及只读复审；User已明确授权执行与后续独立
   复审，User已确认正常关闭Fixture Unity。R2 Attempt1在只读预检驱动误录lock摘要处停止，
   为INCONCLUSIVE/PARTIAL；真实摘要与冻结handoff一致，不构成产品/lock漂移结论。
   Attempt2的冻结lock映射检查通过，但临时驱动将337个历史manifest目录误判为活跃任务，
   再次停止为INCONCLUSIVE/PARTIAL。发布器两次均未调用，build/Initialize/launcher均NOT RUN。
   User批准边界修订后的Attempt3仍在临时PowerShell语法解析处停止，发布器三次均未调用。
   writer已释放。完整600s窗口合规未证实，编排接收检查点约714s，不是构建/索引性能证据。
   User现已批准publication-only例外，由本会话Planner直接执行一次受支持的Attempt4，
   保留必要检查/完整计时/证据及原后续独立复核，仍无Full Rebuild授权。
   Attempt4现已实际发布成功：exit0，245文件distribution校验，manifest/pointer绑定与10locks/
   当前source helper前后一致；旧release及4bridges保留。600s在postflight时耗尽，报告证据PARTIAL。
   User已确认正常重开/编译完成；原deep Coder续接在既有unity_fixture的8082 MCP启动握手
   首败停止，未读取工程身份/Editor状态，未Initialize/launcher或改资源。writer已释放，
   remaining R2为INCONCLUSIVE/PARTIAL，C1r NOT ADMITTED，D1未启动；不重复发布/Full Rebuild。
   User请求的新只读复检已恢复既有MCP连接，精确Fixture身份及Editor idle通过；未执行
   Initialize/launcher。User授权同deep Profile新Coder后，Resume2当前准入PASS，但现有MCP
   无原生Initialize按钮调用能力，已稳定释放writer。User现已完成一次Initialize；新正式
   binding与权威settings一致，但旧parallel settings/profile ack仍绑定保留的旧身份。
   只读归因确认辅助状态衔接缺口，现有UI无适用的完整rebind入口；Service ready未证实，
   launcher0/1，C1r NOT ADMITTED。User已冻结旧辅助配置作废与显式恢复语义：一次完整转换覆盖
   parallel/profile有效状态及ack、队列进度、Service/查询状态；已提交新binding的中间态可收尾，
   保留新身份有效工作，重复Initialize幂等。合同新修订DESIGN FROZEN / IMPLEMENTATION PENDING，
   已创建并授权[TASK-070](tasks/TASK-070-binding-state-retirement.md)一个连贯源码闭环，
   deep Coder -> stable-pass independent Verifier串行；默认profile冻结为现有acceptance_pending/v1，
   真实重置/Runtime发布/Full Rebuild仍未执行或新增授权。
   TASK-070 Coder两图零warning/error、primary16/16+adjacent6/6；R1编译接线错误保留。
   独立复核FAIL/PARTIAL：唯一P1为profile active/ack逐文件退役中断后的显式恢复被一致性检查
   阻断；非BLOCKER。两角色均停止，待User/Planner决定finding-only修复，不推进live。
   User已批准该P1窄修复，原deep Coder续接，稳定PASS后仅复核原finding和紧邻回归。
   修复现已PASS：16/16+6/6、两图零warning/error、cleanup removed；独立finding-only复查
   PASS/COMPLETE，原P1 CLOSED，无新finding。TASK-070源码/生成范围DONE；后续回TASK-067
   单独对齐Runtime发布和显式live恢复，不能把source PASS当作当前工程已修复。
   TASK-067 R3操作计划已备妥：人工正常关闭 -> 一次受支持生产发布 -> 人工重开编译 ->
   一次Initialize显式收尾 -> readiness/launcher/基线检查。当前Fixture仍打开且Runtime为旧版，
   等待正常关闭及本轮执行确认；未发布、未恢复、无Full Rebuild授权。
   User已确认关闭并授权R3；Attempt1实际准入仍发现精确FixtureProject的Unity进程，
   在调用publisher前停止，publication/completion/launcher均0/1。writer已释放；
   等待目标Unity完整退出后的续接，不将本次前置失败记作产品或发布器失败。
   User再次确认后R3 Attempt2已PASS/COMPLETE：publisher唯一调用exit0，新Runtime发布，
   245文件manifest/pointer一致、303文件input及10locks前后不变，旧release与2bridges保留。
   publication1/1，completion/launcher仍0/1；当前等User正常重开编译，不重复发布。
   User已正常重开且未点按钮；reopen只读准入在既有unity_fixture transport send error停止，
   未取得current Editor payload。连接前提NOT ADMITTED/PARTIAL，不视作产品失败；
   publication PASS保留，completion/launcher均0/1，等既有MCP恢复后再一次有界准入。
   不重跑源码验证；旧baseline兼容性或应用连续性不成立时，停在新的Fixture Full Rebuild
   授权门，不自动运行。绑定合同状态同步为SOURCE ACCEPTED / NOT LIVE-ACTIVATED。
   队列历史枚举的校验时机仅为待设计项，不视作已批准移除或已证明的性能瓶颈。
   Fixture回调闭环之后再单独授权 ZT Full Rebuild；本链不自动重跑任何 baseline。
   User 保留 Unity 正常关闭/重开职责。
   2026-10-08：R3 Initialize 后新Runtime的Service与查询已就绪，launcher校验通过。
   User另行授权的一次Fixture Full Rebuild已发布新generation，但旧身份固定ack阻断
   当前命令收尾，claim仍保留；TASK-067整体尚未通过，C1r继续暂停。
   已批准[TASK-071](tasks/TASK-071-command-state-recovery.md)：统一命令槽位退役、
   已发布命令恢复及准确UI状态；源码/generated Coder -> independent Verifier连续执行。
   现场保留，Runtime部署和真实恢复在源码复核后另行进入操作阶段，不重复Full Rebuild。
   TASK-071 C3两图零warning/error、primary18/18+adjacent6/6通过；独立源码复核
   PASS/COMPLETE，存在一个非阻塞UI归属FOLLOW-UP：恢复提示需证明当前claim已发布，
   不能仅凭存在旧active baseline。User已批准D1统一Service状态来源：发布且命令收尾
   才算完成，已发布未收尾显示待恢复；已知旧ack直接退役并记录日志，不强制归档。
   D1普通重启丢失恢复入口finding及D2失败历史保留。D3诊断确认生成测试的Worker证据
   路径与生产Host不同；修正夹具路径和计数后，两图零warning/error、20/20+6/6通过。
   独立finding-only复核PASS/COMPLETE，原UI归属与重启恢复问题均关闭，无剩余finding。
   TASK-071源码/generated范围DONE；下一步是新本地发布及另行授权Fixture安装/恢复，
   既有发布包不覆盖，现场未部署，不需要新增Full Rebuild来修复这次命令收尾。
   2026-10-08 R4已在User关闭Fixture后完成新本地发布及Package/Runtime安装：
   package137文件、runtime244文件校验通过，launcher只读校验通过；旧Runtime/bridge
   与现有索引/claim/ack保留。当前等待User重新打开Unity完成编译；真实命令恢复尚未执行。
   R4重开准入通过，但用户恢复按钮请求未完成：实际Sidecar service CLI不接收/传递
   --recover-published-command，生成测试仅覆盖内部Host。已记录真实入口FAIL及自动重启
   循环，索引/claim/ack仍保留；待决策正式CLI与启动失败处理闭环，禁止绕路重建。
   User已关闭Fixture并批准[TASK-073](tasks/TASK-073-recovery-entry-closure.md)：
   统一正式恢复参数、失败后停止自动重试、保留实际启动错误，补真实Sidecar入口验收。
   源码/generated Coder->Verifier连续执行；现场恢复与新发布仍为后续操作阶段。
   TASK-073源码/generated已DONE：两图零warning/error、22/22+6/6、真实生产Sidecar
   入口生成验收通过，独立Verifier PASS/COMPLETE无finding。待新本地发布、Fixture安装
   与一次正式入口恢复；既有R4现场FAIL保留，不由源码PASS替代。
   R5已完成一次本地发布及Fixture Package/Runtime安装：package141/runtime244文件，
   Runtime校验与launcher ValidateOnly通过；12项已审源码、9个lock、8项受保护文件
   未变化，两个旧bridge保留。当前等待人工重开Fixture编译，再做只读准入和正式恢复；
   尚未进行现场恢复或Full Rebuild，TASK-067继续DOING。
   R5人工重开后只读准入PASS：精确Fixture连接、Editor idle、Console error0、UPM已解析
   R5，7项现场保护文件未变。Supervisor已记录等待显式恢复，未见继续自动启动；当前
   等待一次Complete Published Command操作，旧published/pending状态不视为恢复成功。
   用户随后完成显式恢复，R5真实Sidecar入口只读核验PASS：当前ack与terminal lifecycle
   身份/hash一致、claim退役、Service idle且published/completed；原generation/DB未变，
   Worker launch仍为1，未重跑Full Rebuild。恢复阻塞关闭；C1r callback/query及D1仍待完成，
   TASK-067整体继续DOING，此结果不替代后续独立验收。
   C1r实际A到B引用修改及同GUID移动的查询验收通过；随后删除步骤FAIL/PARTIAL：
   回调4同时记录文件夹和Prefab删除，intent已写但outcome/ack未形成，水位4/3且
   unavailable，fresh查询正确拒绝。既有索引保留；已停止清理及后续D1，待有界归因。
   有界归因定位异步计数终态缺口及异常丢失，User授权TASK-074源码修复。首次实现完成，
   Harness/生产双图零warning/error；唯一验证在生成配置缺少正式绑定字段时停止，
   primary0/4未进入行为断言，meta7/queue6未运行，PARTIAL且未准入Verifier。
   下一步仅需决策fixture绑定修正及同范围新验证；现场未部署、未重试。
   TASK-074 Attempt3双图构建通过，延迟写入的单文件及目录子文件删除2项通过；另2项
   在测试基线阶段失败，尚未进入取消/诊断断言。只读归因确认测试扩展名/内容不匹配、
   production fixture注入未注册profile两处准备矛盾；待统一fixture修正，Verifier未启动。
   TASK-074最终Attempt5已4/4+7/7+6/6及真实双图零warning/error通过；独立Verifier
   PASS/COMPLETE无finding，异步终态计数/失败诊断源码闭环DONE。
   R6已完成工作目录本地发布（78,000ms，package141/runtime244，保护状态未变），
   Fixture关闭后R6安装及launcher验证PASS，全部文件hash匹配、队列/索引保留，
   人工重开后R6真实Service已自动处理保留删除回调，fresh4/4、Prefab/旧引用移除、
   successor/DB闭合PASS；人工清理后fresh5/5、全部探针GUID移除、DB闭合PASS，
   C1r稳定完成；D1 Attempt1解析失败PARTIAL历史保留，授权修正后Attempt2
   PASS/COMPLETE_FOR_DECLARED_D1_SCOPE，无finding，108.984s；TASK-067在声明的
   Fixture操作范围DONE。原现场FAIL及未采集创建回调/ack时间追踪等证据限制保留。
   Stage C手工baseline与实际引用修改/移动/删除恢复/清理的callback/query闭环已接受；
   baseline SQLite历史检查ok，D1未对后继DB重跑PRAGMA；显示差异继续延期。
   TASK-075已创建，复用同一R6发布包开展代表性v2闭环：有依据的风险准入 ->
   安装/现场身份 -> 唯一一次Full Rebuild -> 耗时/内存归因及独立复核。
   scope维持Assets/exclude **/AIWork/**，大型YAML延期解析；目标600s、750s请求Cancel。
   User继续授权后已完成关闭目标的有界配置/占用检查及同一R6安装，244文件hash匹配；
   重开后R6解析及MCP身份通过；授权adoption首次因 **/AIWork/** 与生产设置路径前缀
   语法不兼容而停止PARTIAL，新增无效配置已精确撤回、旧身份/资源保留。
   需统一排除规则语义后再做正式adoption；
   User确认任意层级AIWork目录都排除；TASK-076 Attempt3双图构建及5+22+6测试通过，
   独立复核FAIL保留；对齐后确认watcher缺陷属旧路线、延期且不阻塞v2，v2不启用OS
   watcher。真实Editor设置入口证据仍OPEN。TASK-076下一源码阶段已准备：新增真实
   设置EditMode测试及原finding定向复核 -> 新不可变发布/Fixture安装 -> 四项Editor
   验收 -> TASK-075同包ZT安装/初始化/代表性运行；各阶段授权分别记录，不拆碎任务。
   S4 Attempt4已完成并独立SOURCE PASS/READY_FOR_FIXTURE，无finding；新增四项真实
   Editor设置测试。S5新本地发布task076-s5-20261009及Fixture安装/ValidateOnly通过，
   R6/设置/绑定/既有DB保留；临时独立四测试包不进入产品发布。待User正常重开
   Fixture后继续已授权S6四项验收/独立复核，Unity执行仍PENDING。
   S6已实际Editor4/4并独立PASS，无finding，临时验证依赖/lock已清理，设置/绑定/DB
   未变；TASK-076按v2排除语义/Fixture设置范围DONE。TASK-075待对齐同一S5版本
   的ZT安装/初始化。TASK-075 Stage B Attempt2已授权并完成同包ZT关闭状态安装，
   Runtime244hash匹配、R6/旧绑定保留；User重开后已完成一次正式Initialize/readiness，
   Stage B Attempt2 PASS：原project ID/Assets保留，**/AIWork/**生效，同S5轻量Service
   ready、尚无首次索引基线；三个旧终态ack保留退役摘要。Stage C/D单次运行/分析/
   独立Verifier链已获User授权；User负责Start及750s未完成时Cancel，Planner采证。
   运行前快照已保存，当前Waiting for first full index/无错误、无活Service或Worker；
   正式请求负责正常启动Service，不重复Initialize。User唯一点击已执行：Worker约
   305.073s因resource_elapsed_time失败，真实handoff仍有300s硬上限，未发布索引。
   Service另有Access denied/exit1并由产品重启后恢复failed ack/lifecycle；User报告
   Cancel不可用，未伪称取消成功。request/claim/staging清零、无active基线；冻结证据
   已完成独立Stage D复核：证据解释PASS，实测Functional FAIL / Performance
   INCONCLUSIVE / Evidence PARTIAL-WARNING，无新BLOCKER。回User/Planner合并处置
   300s真实限制、Service异常及Cancel不可用，不自动修复或重跑。
   User已确认目标/停止预算分离；创建TASK-077统一运行预算、任务/Cancel状态、原job
   恢复与异常/耗时诊断闭环，PLANNED未派发。600s仍为完整正确结果目标，750s仅本次
   测试取消边界；替代默认停止策略及恢复预算先冻结，再实现，不靠改大数字反复试跑。
   TASK-077已获有界只读Coder设计归因授权并派发deep子agent，Planner等待报告；
   实现/测试/Runtime部署/新实测仍未授权，不再扩大为前置全仓审核。
   只读设计归因COMPLETE：多处独立预算/恢复重新起表，UI及Service取消漏掉claimed
   live job，顶层异常丢栈；已有原job恢复与计量producer可复用。下一步冻结显式有限
   停止预算和恢复accounting；600s仍验收目标，Coder候选600s硬停/300s判线未获批准。
   User已接受显式有限停止预算、admission起算、Service恢复不重置且停机计时。
   TASK-077实现Attempt1及成功后的独立Verifier串行链已授权；无预算显式选择时提示
   配置，不暗设通用600/750s硬停。源码/生成验证与后续部署/实测分开，未授权新ZT运行。
   TASK-077 Attempt1源码已落地，唯一wrapper39397ms：Harness/production图build通过，
   首个primary在ActivationHarness配置准入失败（invalid v2 binding contract），0/1；
   其余9 primary及25 adjacent未跑、Verifier未派发。结果PARTIAL，owned run已清理，
   冻结原错/快照返回User/Planner，不重试、不弱化binding检查、不宣称源码接受。
   User已授权TASK-077 Attempt2窄归因/fixture绑定修复及一次新focused链，通过后
   自动独立Verifier；同一Coder继续，不改严格契约、不扩展功能、不操作真实工程。
   中断后占用核对并恢复同Attempt2；正式settings helper修复单个ActivationHarness
   构造。唯一新wrapper43ms在dotnet版本探测因PTY/StandardOutputEncoding失败，
   restore/build/10主+25相邻均NOT RUN，cleanup removed，无retry/Verifier。
   Attempt2 PARTIAL，待处置验证启动环境，不归因产品或继续打功能补丁。
   Attempt3非PTY SDK/locked restore通过，Harness build在fixture两处未限定namespace
   的shared settings type报CS0103停止（0warning/2error）；22792ms，cleanup removed。
   未执行测试/production图/Verifier，产品行为未验收；下一步仅fixture类型引用收口。
   Attempt4一行类型alias修复，双图build0warning/0error，主8/9后另一ExternalControl
   harness重复invalid v2 binding失败；其余/25相邻未跑，无retry/Verifier。返回测试
   构造设计收束：统一直接参与harness的正式binding producer，避免逐fixture补丁。
   User提升持久环境变量污染为P1，先暂停TASK-077并处理TASK-078：备份并精确清理
   用户PATH中的ResDB生成目录，六个SDK入口统一禁止全局工具PATH注册并核对持久
   环境。小规模工具链验证11/11，环境未变、探测目录已清理；未恢复TASK-077构建或
   测试，未部署或重跑真实索引。User已重启Codex，只读确认Process/User/Machine PATH
   均无ResDB残留；回到TASK-077 binding构造设计收束，未授权新的Attempt5执行。
   User随后授权Attempt5：ExternalControlHarness接入正式settings producer，双图
   build均0warning/0error；主8/9在历史JSON特殊字符路径不符合正式asset-path规则时
   停止，35475ms，cleanup removed、持久环境未变。PARTIAL，无retry/Verifier；需
   区分正式绑定正向fixture与codec特殊字符测试，不修改生产路径规则来迁就fixture。
   Attempt6按合法Unicode路径收敛后仍在正式settings helper拒绝`Assets/美术/**`
   非递归排除语法处停止；双图build0warning/0error，主8/9，32256ms，cleanup
   removed且持久环境未变。PARTIAL，无retry/Verifier；需按正式`**/<目录>/**`
   语法再授权Attempt7，不放宽生产合同。Attempt7改用正式递归排除后，正向fixture
   仍因roots `Assets` 与 `Assets/美术` 重叠/嵌套被settings helper拒绝；双图build
   0warning/0error，主8/9，36615ms，cleanup removed且持久环境未变。PARTIAL，无
   retry/Verifier；Attempt8保留单一正式binding后，adapter进一步证明synthetic
   project还必须有权威`ProjectSettings/UnityResDBSettings.json`；仅写generated
   configuration不足。Attempt8双图build0warning/0error，主8/9，35933ms，cleanup
   removed且持久环境未变。下一次只应在owned synthetic root内用正式producer落盘并
   Load settings后再写configuration，不得触碰真实FixtureProject或绕过准入。
   Attempt9补齐synthetic权威settings并正式Load后，主10/10 PASS，首次相邻Worker
   terminal convergence为4/6；两项仍用旧ReadStatus读取现行v3状态，被command字段
   严格校验拒绝。双图build0warning/0error，39256ms，cleanup removed、环境未变。
   PARTIAL；剩余4+6+9相邻NOT RUN，无retry/Verifier。下一步集中对齐直接参与的
   fixture状态读取契约，保持既有断言及v3生产语义，不再逐字段放宽或降级producer。
   Attempt10已将Worker terminal convergence读者统一到v3并通过6/6；主10/10继续
   PASS。Fast terminal repair首项仍调用旧ReadStatus，在v3 `command`字段处停止，
   0/1，双图build0warning/0error，36400ms，cleanup removed且环境未变；其余
   Fast/6+9相邻NOT RUN，无retry/Verifier。下一步仅对齐本selector直接参与的Fast
   正向读者并保留legacy/malformed意图，需新授权Attempt11。
   Attempt11按授权将三个Fast terminal repair正向读者统一到ReadStatusV3，主10/10、
   Worker6/6、Fast4/4均通过；双图build0warning/0error，37080ms。链路在相邻
   Full Rebuild v2 activation第3项停止（2/3）：`v2_blocked_ack_binds_persisted_result_v3`
   仍调用旧ReadStatus，严格读取现行v3 `command`字段失败。结果PARTIAL，cleanup
   removed、环境未变，无retry/Verifier；不得放宽v3严格校验，下一次仅对齐直接参与
   的正向v2读取器，保留legacy/malformed负向意图并重新取得授权。
   Attempt12完成同一正向v2读取器对齐后，focused链完整通过：主10/10、Worker6/6、
   Fast4/4、v2 activation6/6、phase timing9/9；双图build0warning/0error，
   44303ms，cleanup removed、环境未变。只读Verifier给出PASS_WITH_FOLLOW_UP，
   无新增阻断finding；源码快照与receipt一致。Unity/Runtime/真实资源/性能和旧
   Access denied归因仍是单独后续门禁，不由本次synthetic/source结果替代。
   2026-10-10：TASK-077新本地release发布/安装已完成，ZT实际Package及Runtime
   指向task077-attempt12-r1-20261009；Editor idle、Supervisor等待首次索引、
   无活Service/Worker、无request/claim或staging。User单独授权TASK-075 Stage C
   Attempt2唯一Full Rebuild及后续有界采证/独立只读复核；目标600s，显式停止预算
   750s，User负责Start/Cancel，Planner有限快照采证。唯一运行已由User取消，
   约715s终态cancelled、未发布；600s目标未达（实际~682s仍构建中）。原Service
   alive/idle、Worker退出、request/claim移除、三staging0；750s到期未实测。
   Worker714.244s中candidate占671.419s/94.004%，manifest42.762s，峰值494.094MiB；
   生产route/read/parse/write成本仍未分解；独立只读证据解释复核PASS、无新finding，
   不代表Full Rebuild/性能PASS。TASK-075仍DOING，下一步对齐candidate内部成本/设计。
   不自动重试、修复或重复Initialize，旧真实FAIL保持不变。
   既有33/33与Editor4/4保持分层，不作实测PASS。
   当前唯一代表性运行含 `<=600s` 性能验收、750s取消边界；不自动重试或派发修复。
   TASK-064 的操作授权不自动延续，源码 PASS 不代表 v2 已激活或
   真实工程已通过；Fixture 耗时仅为小工程基线。
7. **Productization And Release**：`PLANNED`。在代表性验收通过后收敛 Unity UI、高级配置、文档、
   package 验证、一次完整回归和发布候选验收；约 `300s` 继续作为后续优化目标，不阻断首个 `<=600s` 版本。

每个实现切片默认只运行直接相关的 focused synthetic 验收；组合 synthetic 只在 Integration Closure 执行，
并发矩阵只在 Projection Gate 执行，完整回归只在发布收敛阶段执行。Coder/Verifier 不主动启动或创建 Unity 工程；
需要 Unity、Runtime 部署或真实资源读取时必须先通知 User 并取得该阶段的单独授权。

以下内容保留为非阻断 `DEFERRED` 队列，不抢占当前产品主线：validation run 的 colliding-RunId 分配竞态、
deadline 配置化、外部 SQLite 诊断工具兼容性、Stage A admission 耗时、独立的大型 YAML v4 后续优化，
以及 extension policy/高级 UI。只有它们成为当前阶段的实际阻断，或由 User 明确提升优先级时，才创建任务卡并分配 TASK 编号。

当前任务同步：TASK-063 已由 User 接受为 Fixture 功能 `PASS` / 证据 `WARNING` 并关闭。
TASK-056 保留 `PARTIAL` 的 60 分钟 deadline 结果，不重试、不采用部分 Dataset。
TASK-033 旧严格 Stage B 与 TASK-054 旧 Dataset backfill 仍未解除。TASK-064 已收束为
一次代表性 v1 `FAIL`，不得按原任务重跑。TASK-066 与 TASK-065 均已按源码范围
`DONE` / `PASS` 关闭；TASK-065 Attempt 8 `15/15` 和独立 Verifier PASS 关闭读端
身份问题。下一能力门 TASK-067 Stage A Attempt 1 为 `FAIL` / `PARTIAL`，历史
结果不变；Attempt 2 同样以 `FAIL` / `PARTIAL` 停止，fixture 诊断已暴露
`fast_full_rebuild_launch_failure`。Attempt 3 同样以 `FAIL` / `PARTIAL` 停止，
已定位 `Process.Start` / Win32 native error `267`，生成工作目录 `289` 字符；
restore/build 通过，首项 `0/1`，其余未运行。Attempt 4 越过原启动失败，Worker
报告发布成功并生成 receipt，但严格终态身份校验仍失败；整体 `FAIL` / `PARTIAL`。
有界 `external_index_recovery_identity_mismatch` 归因已确认 collection 的引用
比较缺陷。Attempt 5 已按唯一链停止为 `FAIL` / `PARTIAL`：restore/build 通过，
真实 adapter 的空列表子例 PASS；非空子例因生成 resource path 以 `.meta`
结尾而构造失败。首组 `0/1`，其余五主组、四相邻和子例 3-7 均未运行。
Coder 已释放 writer，未派发 Verifier，owned run 已清理。Attempt 6 保持生产代码
不变，构建通过、主组 `4/5`、子例 1-5 PASS；倒序子例的 validity 期待与排序
合同矛盾，整体 `FAIL` / `PARTIAL`。有界只读归因后，Attempt 7 已仅修正该
fixture 的 validity 期待，保留排序、完整比较和真实 adapter 拒绝；构建
`0 warnings/errors`、原 `6+4` 与全部七子例完整稳定 PASS，owned cleanup
`removed`。独立 Stage A Verifier 已完成并停止，结论 `FAIL` / `COMPLETE`：
published v3 required diagnostics 存在性缺口使同一 malformed persisted result
可通过 recovery；记录唯一 `BLOCKER`，其余冻结边界已确认。User 授权的
Attempt 8 必填字段存在性窄修复及 durable/recovery 回归已完成，原 `6+4`
与 13 新旧子例完整稳定 PASS，构建 `0 warnings/errors`，owned cleanup
`removed`。独立原 finding-only Verifier 已 `PASS` / `COMPLETE`，原 `BLOCKER`
已关闭，无新紧邻 finding；结合此前完整复核，Stage A 源码前置 `PASS` 已接受。
Stage A 两个角色均停止，writer 已释放；TASK-067 保持开放。User 最新单独授权
Stage B 受支持 Runtime 发布、launcher 校验与有界 live admission。Attempt 1
已在非规范 source-digest 预检驱动处停止为 `INCONCLUSIVE` / `PARTIAL`；
不能据此断言源码漂移，发布/launcher/live 均 `NOT RUN`，writer 已释放。
Corrected Stage B Attempt 2 已通过原 source-digest helper、Fixture 绑定和九 locks，
随后在 `.meta` 保护路径拒绝处停止为 `INCONCLUSIVE` / `PARTIAL`；
八条保护身份未完成，发布/launcher/live 均未运行，writer 已释放。
User 已接受固定八个保护文件（含其 `.meta`）的有限行政哈希读取范围，
并授权 Stage B Attempt 3 恢复原发布链；资源扫描/解析/修改仍禁止。
原发布目标、完整性要求、冻结身份与旧 Runtime/证据保护不变；历史失败保留。
原八条保护清单及 `missing` 编码已恢复；Attempt 3 发布前置全部 PASS，
唯一 publication、`245/245` manifest/pointer 与唯一 launcher 均 PASS；
最终 post-invariance 驱动解析失败，未执行读取，整体证据 `PARTIAL`、
Stage B closure `INCONCLUSIVE`。Coder 已停止并释放 writer；User 已授权
仅针对现有 release 的独立只读补证，但该轮准备耗时 `670.627s`，
预算守卫在检查体前触发，结论 `INCONCLUSIVE` / `PARTIAL`，没有新补证。
Verifier 已停止。User 已接受行政 owner 调整；Planner 已完成固定行政核对：
源码/九 locks/八项保护身份/最小 pointer 绑定均 PASS，唯一进程/冲突快照
Unity/Service/Worker `0/0/0`、旧 bridges `4`、request/claim/staging 全 `0`。
行政遗漏证据已关闭，旧 PARTIAL 不改写；整项 Stage B 的 live gate 尚未完成。
User 已正常打开 Fixture；single live 准入已停止为 `NOT ADMITTED` / `PARTIAL`。
新 selected Service Runtime、实际ResDB连通/有效owner/idle和零冲突已观察；
但 `unity_fixture` 连接归属Balance，Fixture编译readiness尚未获可归因证明。
Verifier已停止，旧NOT ADMITTED不改写。User随后授权的一次实例选择及只读确认
已成功：现有unity_fixture真实指向Fixture，canonical编译/readiness为ready/idle。
路由前置仅在父客户端已纠正；授权的独立 finding-only closure 已返回
`NOT ADMITTED` / `PARTIAL`，唯一实际 project-info probe 仍识别 Balance，
因此首错即停，未继续 readiness/Console/ResDB/live snapshot。Verifier 已停止，
Planner 等待时已接收并记录结果；没有重复探测。User 最新已授权并派发独立客户端
自己的唯一 Fixture 选择及一次 `<=600s` 有界复核；该轮已完成
`PASS / COMPLETE`，routing finding `CLOSED`、bounded live admission `ADMITTED`。
独立 Fixture readiness、Console error `0`、所选 Service Runtime 和当前零冲突
均已证明；总耗时约 `124.257s`。当前四个可见 bridges 均为旧 release，
具体 transport bridge 未暴露，限制明确保留，不猜测或判作产品失败。
Planner 接受 Stage B（结合此前已接受发布/行政证据），不改 endpoint/配置，
不重启 Unity/Codex、不重跑全审或成功链。User 最新报告 Stage C 唯一手工
Fixture baseline 已点击并功能通过：external `full_rebuild_v2`、唯一 Worker、
v3 发布链/coverage v2、SQLite version `7`/integrity及quick check `ok`，
status/search/get/dependencies/references 有界调用均 schema `3`、caught_up。
Service job `1.2979414s`、Worker result `868ms`、Worker reported peak
`59,486,208 bytes`（约 `56.73 MiB`），不加总，不采用 Service uptime。
这不是 ZT 性能或 UI click-to-ready 的测量。证据 `PARTIAL`：只读复核报告准备
超过原 `600s` 预算，Planner 已停止后续检查并要求 report-only wrap；
既有证据在截止前取得，没有续跑。Worker phase timing missing、post-run Console
未归属及 project/query edge-count `21/11`（query evidence `21`）口径未归因；
后者是非阻断 FOLLOW-UP，未证明索引损坏。角色已停止，User/Planner 决定限域处置。
TASK-068 已按 frozen source/generated `DONE / PASS / COMPLETE` 收束，Worker
timing v3 身份与 fault isolation、去重关系/证据计数口径和 client-local evidence
handoff 已完成；最终 `6/6 + 9/9` 与独立只读 Verifier PASS，两个角色均停止。
诊断源码已通过 TASK-067 R1 发布至 Fixture，publish/manifest/pointer/launcher
`PASS / COMPLETE`，L1 Attempt 2 已证明实际 live Service 运行新版本。TASK-067 保持开放，历史
baseline `PASS / PARTIAL` 不改写。三个小资源的真实回调/清理及独立复核已授权且
范围已冻结；L1 首次 inventory 只见 Balance、不见 Fixture，`NOT ADMITTED /
PARTIAL` 后停止，未 selection/readiness/live probe，原结果保持不变。L1 Attempt 2
已完成 Fixture selection/readiness/live Runtime 与 v2 query compatibility，但 evidence
reader 解析失败，owner/heartbeat 和完整 conflict proof 未证明；保留 `INCONCLUSIVE /
NOT ADMITTED / PARTIAL`，不归为已证明的产品失败。L1 Attempt 3 已以唯一 corrected
reader 补齐只读证明，`PASS / ADMITTED / COMPLETE`；既有 C1 exact-root ownership
guard 已 `PASS / COMPLETE`。User 于 2026-10-05 委托 native Unity MCP 执行第一步
创建及 callback/query 检查。首轮 Prefab exact-ID targeting 失败，已按首次失败停止
为 `INCONCLUSIVE / PARTIAL`，本次新建 Cube/两 Material/目录均安全清理，writer
已释放；Prefab 未创建，真实 callback/query 证明仍缺失。User 已授权 C1 step 1
Attempt 2 已确认 native Prefab target 为 exact name 而非 raw ID，但首个 create_folder
因 retained deleted-folder GUID / absent filesystem 状态矛盾停止，创建 `0`、无待清理
资产，`INCONCLUSIVE / PARTIAL`，writer 已释放。等待只读归因或原人工路径决策，
两次失败均保留，不归为已证明的 ResDB 产品缺陷。User 最新授权 scope 内既有 MCP
功能可直接推进；只读工具归因已闭合，开始受限标准 Editor API 目录适配后的 C1
串行 continuation，真实 callback/query 硬断言保持，不据 MCP 可用扩大产品/配置范围。
Attempt 3 API creation 成功，临时 Cube 已清理；callback queue 仍为 `0/0/0`、generation
未推进、三 GUID 查询为空，因此 `INCONCLUSIVE / PARTIAL / NOT ADMITTED`。三资源保留，
writer 已释放。有界只读归因确认旧 producer activation 门与外部 production identity
未对齐：marker 缺失且 settings/config project identity 不同；等待统一 v2 回调启用与
绑定的源码修复授权，不做测试配置绕过。后续修改/移动/删除未派发；D1 保留在完整
callback/cleanup Result 之后，R1 不重跑。
User 已冻结目标 [身份与准入原则](contracts/project-binding-and-admission-v2.md)，仅文档
落盘、不激活新行为。当前讨论职责与二义性：旧 activation 门、v2 capture 与 legacy
state/fence 混合、默认 notifier 操作旧 coordinator、PendingCount 混用序号与数量。
尚未授权实现；旧证据/配置/owned 三资源保持。User 已冻结 Initialize Project 接入并
启用 capture、绝不自动扫描/建索引的动作语义；开发阶段显式迁移策略也已冻结：
旧身份/摘要不改写，不匹配的新绑定需要独立授权的新基线，自动无损迁移/ID alias 延后。
当前仅收束版本化 binding/result/legacy 隔离及具体保存机制，不派发源码修复，
不实际初始化、迁移或重写配置。
User 已冻结 Initialize 后轻量 Service 就绪与显式失败恢复边界：启动失败不撤销
有效接入，不清队列/索引；Retry Service 复用正常启动路径并有界返回原因，不新增
Full Rebuild 请求或强制重启客户端。保留多 bridge 共用 Query Manager，并将实例
换代的端点/握手兼容性纳入同一接入闭环；CodeDB 路由不在本次修改范围。
合同仍为 INACTIVE / NOT IMPLEMENTED，未派发、启动、重试或实际迁移。
User 已冻结绑定存储及四类录入结果：现有 project.json 做版本化升级，共用 settings
实例算法；capture_enabled 与索引兼容性指纹分离，变更使缓存失效但不取消完整性
校验或重写旧摘要。Initialize 成功以绑定提交为界，Service 就绪另报；生产整合及
精确格式/换代机制已收束为 [TASK-069](tasks/TASK-069-project-adoption-closure.md)，
源码/生成 DOING、两个 deep Profile 串行。原两次 Sidecar locked restore 失败保留。
新授权的图隔离 Attempt 3 已停止：Harness restore PASS，Harness build 0 warnings /
5 errors，现有共享方法接线和相邻 fixture 类型引用未闭合；Sidecar 生产 restore/build
与 `12 + 6` 均 NOT RUN，旧 `NU1004` 未证明关闭。overall `FAIL / PARTIAL`，cleanup
`removed`。同任务统一接线修复 Attempt 4 已返回：Harness restore/build PASS，0
warnings/errors，但后续产物集合校验报 `.Count` 属性错误；Sidecar 生产 restore/build
与 `12 + 6` 仍未运行。overall `INCONCLUSIVE / PARTIAL`，cleanup `removed`、卡片归档
保留、该次 writer 已释放、Verifier 未准入。Attempt 5 已返回：集合边界及 Harness
五模块输出校验通过；production locked restore PASS，旧 `NU1004` 在该快照闭合。
production build 在 Program 的两处测试类引用失败，并产生上层 `MSB4181`；`12 + 6`
未运行。wrapper 50.195s，不代表完整预算；准备/取证/报告收口约 762.262s，超过600s，
overall `FAIL / PARTIAL`，cleanup `removed`、writer none、Verifier 未准入。只收尾现有
证据。User 已接受并要求先落盘三条测试/生产构建职责约束，同任务 Attempt 6 已
修正现有 Harness-only selector 的编译边界，真实双图 restore/build 与每图五模块
产物均 PASS、0 warnings/errors；主组10/12，两项 Service readiness/retry 报 Query
Manager reachable timeout，相邻0/6 NOT RUN。overall `FAIL / COMPLETE`，完整验证/
报告331.757s、wrapper51.158s，cleanup removed、writer none、Verifier未准入；
静态归因确认初始 processing Stopped 被误当作 host 退出，刚建 broker 随即释放。
Attempt 7 已修正 host 退出边界与两组 fixture 早退诊断，保留既有 EditorClosing/
draining/cancellation/Pause、不自动索引；唯一双图restore/build/五模块产物均通过，
0warnings/errors、主组12/12、相邻6/6、生命周期子边界4/4、cleanup removed，Coder
PASS/COMPLETE，wrapper35.256s、完整验证交接168.237s。首次完整独立S1-S4复核为
FAIL/COMPLETE，唯一P1：旧身份队列保留在唯一capture root，换代后的新binding
无法录入。host/shutdown/Pause与其他已复核边界保留；复核529.515s，超target300
但在hard600内。User 已批准并落盘开发期显式重置：一个固定队列，不做旧队列迁移/
兼容或多 namespace；不兼容显式换代重置完整有效状态，并验证正式 capture 与
Service 读取。匹配 Initialize/Retry/启停不清空，损失应用连续性需 baseline/rebuild，
不自动索引。原 FAIL/P1 与历史证据不改写；User 已授权同任务 Attempt 8，限定
显式换代、固定队列/可复用应用进度和生产 capture/reader fixture，一条双图12+6，
hard600s、首败停止。Attempt 8 已收口 `FAIL / PARTIAL`：两图build/五输出检查通过、
primary11/12，transition未知 observation归属断言首败；adjacent未运行，cleanup removed。
源/归档/receipt重建绑定一致，writer已释放；无重试或Verifier准入。User/Planner决定
有界归因或新授权，不自动Attempt 9，不把未归因断言当作已确认的生产缺陷。
未授权真实队列清理、Unity/Runtime/index，原P1未关闭，C1仍未通过。
只读归因已确认先行ReadHead拒绝与fixture错误文本预期不同；User授权Attempt9仅修
fixture及诊断，生产代码不动，一次原12+6验证，稳定完整PASS后独立finding-only复审。
两个deep子agent串行，首败停止、无自动Attempt10；既有FAIL与真实C1状态不变。
Attempt9与独立原finding/紧邻回归复审均 `PASS / COMPLETE`，原P1 CLOSED，TASK-069源码/
生成范围DONE。复审超target300未超hard600；既有FAIL保留，未重跑或开放真实操作。
当前继续同一TASK-067的R2 -> C1r -> D1连续方案，User已授权执行及后续独立复审；当前
R2 Attempt1在User正常关闭确认后，因只读预检驱动误录lock摘要停止为INCONCLUSIVE/PARTIAL。
真实lock与冻结handoff一致。Attempt2关闭摘要抄写误报，但将337个历史manifest目录错误视作
活跃任务，首败停止；两次均未调用发布器，也未build/Initialize/launcher。writer已释放。
User批准准入修订后的Attempt3在临时PowerShell语法解析处停止；三次均未运行发布器，
writer已释放。准备至Parent接收检查点约714s，完整预算合规未证实，不是Runtime/索引性能。
User现已明确批准Planner直接操作一次现有发布入口的Attempt4例外；旧结果保留，
无临时验证程序、生产改动、历史清理或Full Rebuild，后续C1r/D1授权门不变。
Attempt4发布exit0，245文件及manifest/pointer闭包通过，旧release/4bridges保留。新Runtime已安装，
但整体live激活未完成；600s报告窗口未闭合，Evidence PARTIAL。User已确认正常重开与编译完成，
原Coder live续接在既有unity_fixture的8082 MCP启动握手首败停止，未取得工程身份或Editor状态。
正式Initialize/launcher均0/1，资源未变；remaining R2为INCONCLUSIVE/PARTIAL，writer已释放，
当前由User/Planner处理现有工具连接前置，不推导ResDB产品FAIL或自动重连/重试。
最新User请求只读复检已PASS：既有unity_fixture正确指向FixtureProject，Editor idle且工具就绪。
User已授权同deep Profile新Coder完成Resume2：当前准入PASS，原生Initialize能力缺失，
INCONCLUSIVE/PARTIAL；writer已释放。User已点击Initialize一次，新正式绑定已commit；旧parallel
settings/profile ack保留旧身份，Service无匹配的新ready证据。User已同意并冻结辅助状态退役与
中间态显式恢复设计，区分身份变化与普通配置/Runtime更新/重启，保留新身份有效状态及历史证据。
绑定合同新增修订尚未实现/验收；TASK-070已创建并派发deep Coder，完整PASS后同授权独立复核。
本链仅源码/生成验证，不重复Initialize/Retry或自动Full Rebuild。
TASK-070源码实现与16+6验证完成，独立复核返回唯一P1：profile半退役状态不可恢复，
当前FAIL/PARTIAL；快照与receipt闭合，原错误保留，待修复范围决策，writer已释放。
User批准的P1窄修复已16+6 PASS；独立finding-only复查PASS/COMPLETE、原P1 CLOSED，
TASK-070当前DONE（源码/生成范围），原FAIL历史保留。两角色停止，待TASK-067操作对齐。
正式绑定
及必要的已确认归属旧开发队列重置后，先判断baseline兼容性和应用连续性，再做保留
资源的实际回调/查询/清理。不能沿用时停在另行明确授权的Fixture Full Rebuild门，
不把历史数据库存在或空队列当作caught_up；源码合同已验收，真实激活仍待证明。
之后才进入
单独授权的 ZT实跑，不借本链新增 Full Rebuild 或性能验收。
无需 Cancel；点击时间未知，不用消息时间冒充 job start。
旧已完成 Verifier 句柄释放后，沿用同 profile 的新只读子agent；未启动第二次重建。
不重新发布、不重跑成功链、不自动启动 Unity/MCP 或删除必要检查。
该授权不包含真实 callback 创建/导入/移动/删除/清理，其他 Stage C/D 扩展仍须授权。
代表性正确性、Unity 回调实测和 `<=600s` 性能目标尚未验收，
不自动触发任何实跑。
此前源码授权本身不授权 Runtime 部署或真实资源；本次 Runtime 变化来自独立
授权的 Stage B 发布，仍不授权新的真实资源运行。

## 2026-10-11 TASK-081 candidate writer batching experiment

TASK-075 Attempt 4 reached the finite 750-second stop budget without publishing
an index. The new diagnostics identify candidate build as the dominant phase;
the next work is deliberately narrowed to an offline comparison of the current
single-writer transaction batching with a bounded queue-fill window. TASK-081
does not authorize another ZT run, Full Rebuild, Runtime operation, parser
concurrency change, schema change, or correctness-check removal. Its result is
only a design decision for a possible later production change.

TASK-081 Attempt 1 stopped as PARTIAL: both build graphs passed, primary 5/6,
but the generated production handoff used an incompatible deferred-YAML flag
and failed before any measured comparison sample. Nearest regression NOT RUN;
owned output removed and persistent environment unchanged. No performance
conclusion or production adoption; a fixture-only new allowance is pending
User/Planner. The primary runner also evaluated later cases after its first
failure, violating the case-level stop rule; the proposed fixture-only repair
includes immediate first-failure return. No real Full Rebuild is authorized.

TASK-081 Attempt 2 is PARTIAL/PARTIAL: both build graphs passed; all four
generated ABBA samples converged/published individually, then canonical/count
equivalence failed. Primary 0/1, remaining five and adjacent eleven NOT RUN;
first-failure stop observed, owned output removed, writer none, Verifier not
admitted. No retained performance comparison. Planner read-only attribution
found that separately generated physical source files carry distinct strong
identity evidence, which is included in the complete candidate digest; equal
bytes/GUIDs alone do not meet the comparison precondition. Actual sample
digests/counts were not retained, so additional differences remain unresolved.
Proposed, not authorized: one immutable owned source tree with fresh candidate
databases per sample and bounded diagnostics retained before assertions and
cleanup, preserving complete equality and all bounds. User/Planner decides
the next allowance; no new run or production adoption is implied.

TASK-081 Attempt 3 is PARTIAL/PARTIAL. Both Release graphs/five outputs passed;
first primary failed at handoff physical-root admission before any ABBA sample
ran (0/4). Remaining five primary and eleven adjacent NOT RUN, cleanup removed,
environment unchanged, writer none, Verifier not admitted. Shared generated
source was passed as production source, which the fixture marks non-synthetic;
the production Assets-root validation correctly rejected its owned Library
location. Planner proposes explicit test-only shared synthetic-source support,
separating source provenance from per-fixture cleanup ownership. This local
Harness repair and a new bounded acceptance allowance await User decision;
no product contract change, performance conclusion or real-project run.

TASK-081 Attempt 4 and independent frozen-scope review are PASS/COMPLETE;
TASK-081 DONE for the generated experiment. Dual Release graphs/five outputs
passed with zero warnings/errors; primary 6/6, adjacent 11/11. All four ABBA
samples have identical complete canonical content and exact asset/edge/route
counts. Cleanup removed, environment unchanged, writer none; no findings.
Commits reduced 3504 -> 2230 (36.36%), but aggregate candidate time only
37.684 -> 37.227 seconds (1.21%), with pair 2 effectively neutral/slower.
Bounded fill is a candidate for separate production design review, not an
adopted optimization. Production default stays zero; real-project <=600s,
deployment and another Full Rebuild remain unproven/not authorized. Next align
one coherent performance slice addressing commit reduction versus collection
wait cost; no further task, validation or Git publication dispatched here.

## 2026-10-12 TASK-082 bounded producer batching

User accepted explicit bounded producer batches as the next coherent direction.
TASK-082-aggregator-producer-batch is TODO, writer none, pending execution
authorization. Integrate ordered grouping into the existing sequential Worker/
bridge/writer path, collect before transactions, preserve 32-operation/4-MiB
limits and jointly bound producer/queue/in-flight ownership. Compare baseline
with grouping at zero timed fill using the same immutable generated source and
four fixed ABBA samples. Scope includes implementation, eight focused cases,
eleven existing adjacent cases, metrics and independent read-only review.
The proposed execution grant includes bounded initial/corrective self-checks
to avoid per-compiler-error dispatch. No implementation or validation has begun;
production activation, Runtime publication, ZT/Unity runs and the real 600-second
Full Rebuild target retain separate acceptance/authorization boundaries.

TASK-082 execution authorized by User on 2026-10-12. State DOING, sole writer
resdb.coder.deep; one initial and at most one eligible corrective validation
chain, each hard 600 seconds and cumulatively at most 1200 seconds. Stable
complete PASS releases writer and admits independent read-only Verifier under
the same grant. Real-project operation, activation/deployment and Git
publication are not included; parent waits through the serial chain.

TASK-082 execution ended `INCONCLUSIVE / PARTIAL`. The producer-batch
implementation compiled in both Harness/Production graphs (0 warnings/errors,
5/5 outputs each), but the initial chain stopped on a resource-observation
fixture handoff (`0/1`) and the sole corrective chain reached its 600-second
wrapper timeout before any primary summary. Cleanup was removed and persistent
environment unchanged; writer released; Verifier not admitted. No correctness,
candidate-equivalence, bounded-runtime or performance result exists and the
producer mode is not adopted. The two-chain allowance is consumed; any further
work requires a new design/diagnostic decision and authorization. Real ZT,
Runtime, Unity and Full Rebuild remain unaffected.

## 2026-10-12 TASK-083 timeout phase diagnostics

TASK-083 is TODO and pending execution authorization. It is a bounded diagnostic
slice for TASK-082's missing timeout attribution: persist the last ABBA sample,
fixed terminal phase and monotonic elapsed milestone before cleanup, and retain
bounded child output on wrapper timeout. It will not modify producer batching,
queue capacity, SQLite, parser, route behavior or production defaults. One
initial and at most one in-scope corrective diagnostic chain are proposed;
stable PASS admits read-only Verifier. No TASK-082 retry, real project, Unity,
Runtime, Full Rebuild or production adoption is included.

TASK-083 execution authorized on 2026-10-12. Coder is the sole writer for the
bounded phase-diagnostic slice; one initial plus at most one eligible corrective
chain is allowed, each hard 600 seconds and cumulative 1200 seconds. Stable
complete PASS admits independent read-only Verifier. No TASK-082 retry,
producer-batch change, real project, Unity, Runtime, Full Rebuild or Git
publication is included.

Planner attribution: the corrective timeout has no child log tail or primary
summary. Existing grouped code has bounded logical-slot admission, producer
gate, queue completion and cancellation, so the timeout alone does not prove a
deadlock or product performance failure. Missing per-sample/phase heartbeats
leave producer backpressure, route execution, candidate drain/publication and
evidence capture unresolved. Recommended next slice (not authorized) is fixed
milestone diagnostics with current ABBA sample/terminal phase retained on
timeout, plus an isolated completion watchdog only if needed; no batching,
SQLite, parser or production-default change before the boundary is identified.

TASK-083 Coder completed `PASS / COMPLETE`. The new Harness-only selector built
both locked Release graphs with zero warnings/errors and passed its frozen five
cases. The controlled watchdog retained `aggregator_drain`; the single grouped
512 ordinary/64 identity generated probe completed in about 17.94 seconds with
durable milestones through `completed`. Wrapper receipts now retain a bounded
child tail and `last_durable_phase` on outer timeout; wrapper/reporting/cleanup
attribution remains explicitly unresolved when it cannot be proven. No
TASK-082 batching/default, producer/queue/SQLite/parser/route/publication
behavior or historical receipt changed. This diagnostic result does not accept
TASK-082 or make a performance/adoption claim. Writer released; the stable
snapshot is admitted to the declared independent read-only Verifier.

TASK-083 initial independent review returned `FAIL / PARTIAL`, without a
product BLOCKER: session disposal was mislabeled publication and the controlled
watchdog waited on a placeholder rather than a real grouped completion.
User authorized a finding-only repair. Attempt 2 Coder reports `PASS /
COMPLETE`: genuine publication callbacks now supply milestones; a run-owned
grouped completion watchdog retains flushed diagnostics before cleanup.
The single corrective chain passed 5/5 in 61960 ms with both Release graphs
clean and persistent environment unchanged. Stable snapshot is admitted to
finding-only read-only recheck. Historical TASK-082 timeout remains unresolved,
producer mode remains unadopted, and real wrapper-stop proof must be stated
separately from in-process/file-retention evidence. No real-project run or Git
publication is included.

TASK-083 Attempt 2 independent finding-only review returned `PASS / COMPLETE`,
with both original findings closed and no new findings or product BLOCKER.
The real grouped completion/cancellation and pre-cleanup durable file evidence
are verified; the real outer-wrapper hard-timeout child-stop branch is NOT RUN.
Planner closes the authorized TASK-083 chain as DONE and preserves this limit.
TASK-082 remains `INCONCLUSIVE / PARTIAL`, its historical timeout cause is
unresolved, and producer batching is `DO NOT ADOPT`. No retry, deployment,
Unity/Full Rebuild or Git publication is triggered by this closure.

## 2026-10-12 TASK-084 producer batch attribution and closure

User aligned one coherent successor to TASK-082:
`TASK-084-producer-batch-closure` is TODO, writer none, execution pending.
Reuse corrected diagnostics on the actual original chain; run seven behavioral
cases and eleven unchanged adjacent cases first, then conditionally the original
four-sample production-route ABBA comparison. Preserve the eight primary
requirements, inputs and assertion meaning. Demonstrated local defects may be
repaired within the future bounded grant; contract/strategy changes return to
User/Planner. The proposed maximum is two 600-second chains, cumulative 1200
seconds, with evidence retained before cleanup and no blind/success reruns.
Functional closure and performance/adoption interpretation remain separate.
TASK-082's historical timeout stays unresolved until attributable evidence
exists; defaults remain unadopted. No subagent dispatch, validation, deployment,
real-resource/Unity/Full Rebuild run or Git publication starts with card creation.

TASK-084 execution authorized by User on 2026-10-12. State DOING, sole writer
resdb.coder.deep; one initial and at most one eligible corrective chain, hard
600 seconds each and cumulative 1200 seconds. Stable complete functional PASS
and comparison evidence admit independent read-only Verifier automatically;
parent waits through both roles. No default/adoption activation, real-project
run, Unity/Runtime/Full Rebuild or Git publication is included.

TASK-084 execution ended `FAIL / PARTIAL`; writer released, Verifier not
admitted. Initial chain timed out at 600075 ms in the first behavior fixture;
a held artificial writer gate plus synchronous publication beyond 64 logical
slots explained that local Harness self-block and was corrected. The only
corrective chain ended after 42681 ms on the original tail/barrier assertion,
with 2/8 primary passed, adjacent 0/11 NOT RUN and ABBA 0/4 NOT RUN. Both
Harness/Production builds and five output checks per graph passed in each
chain; cleanup removed and persistent environment unchanged. Cumulative
validation 642756 ms; both chains consumed. The composite assertion's exact
failed predicate is not retained, so production ordering/root cause is not
claimed. No canonical/performance/adoption result exists; batching remains
DO NOT ADOPT and TASK-082's historical timeout remains unresolved. Any next
execution needs alignment/new authorization; no third chain or Git publication.

## 2026-10-12 TASK-085 tail/barrier failure attribution

User requested a separate diagnostic task for the TASK-084 corrective failure.
`TASK-085-tail-barrier-attribution` is TODO, writer none, pending execution
authorization. It will split the composite tail/barrier assertion into named
predicates, retain actual metrics and ordered batch/message observations, and
identify whether the mismatch is test expectation/metric semantics or an
Aggregator ordering defect. It will not change production batching or rerun
TASK-084's exhausted chains. Proposed allowance is one 300-second chain plus
one 300-second in-scope correction; no adjacent suite, ABBA, Unity, Runtime,
real resources or Git publication.

TASK-085 execution authorized by User on 2026-10-12. State DOING, sole writer
resdb.coder.standard; one initial plus at most one eligible corrective chain,
300 seconds each and cumulative 600 seconds. Stable complete attribution PASS
admits the declared read-only Verifier. No TASK-084 rerun, ABBA, Unity,
Runtime, real-resource operation or Git publication is included.

TASK-085 attribution completed. The isolated fixture reported asset 3/3,
catalog completion 1/1, producer batches 2/2 and logical messages 4/4. Only
`db_commit_count` differed: expected 1, actual 5. Static mapping shows the
counter includes the producer writer commit plus ResolveTargetStates,
FinalizeCandidateState, staging metadata validation and PRAGMA optimize
autocommit commits. This is a test expectation/metric-semantic mismatch, not
evidence of tail/barrier ordering failure. Harness/Production builds passed,
cleanup removed and environment unchanged. Coder result is `FAIL / COMPLETE`
for the original predicate with complete attribution; Planner closes TASK-085
as diagnostic DONE, does not admit Verifier or run a corrective chain. TASK-084
remains FAIL/PARTIAL and batching remains DO NOT ADOPT. A future metric-contract
revision needs a new task and authorization.

## 2026-10-12 TASK-086 producer metrics and behavior closure

User agreed to a coherent successor combining metric semantics and producer
batch behavior closure. `TASK-086-producer-metrics-closure` is TODO, writer none,
pending execution authorization. It will distinguish total lifecycle
`CommitCount` from writer `CommittedBatchCount` and producer publication
counts, correct only the test/contract expectation, then run behavior `7/7`,
adjacent `11/11`, and conditional ABBA in that order. Existing TASK-084/085
results remain immutable. Proposed allowance is two fresh 600-second chains,
cumulative 1200 seconds; no production default change, real project, Unity,
Runtime, Full Rebuild or Git publication starts with card creation.

TASK-086 execution authorized by User on 2026-10-12. State DOING, sole writer
resdb.coder.deep; one initial and at most one eligible corrective 600-second
chain, cumulative validation at most 1200 seconds. Frozen metric meanings and
test/report corrections precede behavior 7/7, adjacent 11/11 and conditional
ABBA. Stable complete Coder PASS admits declared read-only Verifier under the
same grant; parent waits through the serial chain. No production semantics,
default/adoption activation, real-project/Unity/Runtime/Full Rebuild operation
or Git publication is included.

## 2026-10-12 TASK-086 generated closure disposition

TASK-086 is DONE. Initial chain passed once in 118926 ms: behavior 7/7,
unchanged Candidate Cost adjacent 11/11, ABBA 4/4, primary 8/8; both locked
Release graphs had zero warnings/errors and output checks 5/5. Independent
read-only Verifier returned PASS_WITH_FOLLOW_UP with no frozen-scope finding.
Writer released, cleanup removed, persistent environment unchanged; no
corrective or success rerun. Historical cards and available prior receipt
hashes match; missing prior hashes for three historical receipts remain an
evidence limitation rather than a repair gate.

The metric conflict is closed: tail input reports lifecycle CommitCount 5,
writer committed batches 1, producer batches 2 and logical messages 4.
Producer batching remains DO NOT ADOPT: recorded lifecycle commit/autocommit
counts decreased 81.23%, while aggregate candidate time regressed 5.83%
(pair regressions 7.98% and 3.61%). Production defaults remain disabled.
Generated closure does not accept the real Full Rebuild <=600s target.
Next: align a cost investigation from existing ABBA evidence before selecting
another optimization. No real-project run, Unity, Runtime activation or Git
publication is included in this closure.

## 2026-10-12 TASK-087 producer cost attribution plan

User agreed to continue with one coherent cost-attribution closure.
TASK-087-producer-cost-attribution is TODO, writer none, execution pending.
Existing sample records collect Provider/bridge, writer/transaction/commit and
wait durations, but TASK-086's summary/receipt tail did not retain the complete
four-sample breakdown. TASK-087 will persist existing measurements as bounded,
run/source-bound structured evidence outside timed candidate intervals, reuse
the existing behavior 7 -> adjacent 11 -> ABBA 4 selector, then rank measured
costs and paired deltas without summing nested/concurrent intervals. No new
production instrumentation or optimization is included. Proposed budget is
one initial plus at most one in-scope reporting corrective chain, 600 seconds
each and cumulative 1200 seconds. Task execution includes serial deep Coder
and read-only Verifier only after an explicit grant. Batching remains unadopted;
no real-project/Unity/Runtime/Full Rebuild or Git publication starts with card
creation.

## 2026-10-12 TASK-087 disposition

TASK-087 is DONE. The initial chain stopped at Harness compile `CS7036` after
19846 ms; the one authorized in-scope corrective chain passed in 108556 ms,
with cumulative 128402 ms. Harness/Production outputs were 5/5, behavior 7/7,
adjacent 11/11, ABBA 4/4 and primary 8/8. A durable four-sample structured
artifact survived cleanup (complete 4/4, SHA-256
`92112daa590d10fb8f3210f4a6aef7347c3d6b8b9c4a78912833be06f95d50e2`).
Independent read-only Verifier returned PASS with no finding. The report keeps
inclusive and concurrent intervals separate and identifies the missing
critical-path overlap/blocking observation.

The corrective generated samples showed 3.67585% lower mean candidate time,
while TASK-086's two-pair experiment regressed 5.83129%; this is not stable
adoption evidence. Producer batching remains `DO NOT ADOPT`, production defaults
remain unchanged, and the real Full Rebuild `<=600s` target is unverified.
No Unity, Runtime, real-project Full Rebuild, commit or push was performed.

## 2026-10-12 TASK-088 producer critical-path attribution

TASK-088 is authorized and DOING with sole writer `resdb.coder.deep`.
It measures Provider/bridge route production against concurrent writer dequeue,
transaction/commit, drain and publication milestones using the existing
focused producer closure and fixed four-sample ABBA. The task adds bounded
Harness-only overlap/blocking evidence and no production optimization or
semantic change. One initial plus one eligible corrective chain are allowed,
600 seconds each and cumulative 1200 seconds; stable Coder PASS admits the
read-only deep Verifier. Producer batching remains `DO NOT ADOPT`; no Unity,
real resources, Full Rebuild, Runtime activation or Git publication is part of
this task.

## 2026-10-12 TASK-088 attribution disposition

TASK-088 is DONE; initial-only closure passed in 129217 ms, behavior 7/7,
adjacent 11/11, ABBA 4/4 and primary 8/8. Durable attribution artifact is
complete (22372 bytes, SHA-256
`83088bfa8e7938c9ade89da8635076648009258ddbad17fc9fea8611c5d9882f`).
Independent read-only Verifier returned PASS with no finding. Broader candidate
wall time and the narrower Aggregator-start/completion envelope are distinct;
route overlap and publication boundaries are observed, while writer/transaction/
commit/drain absolute boundaries remain explicitly unavailable. Queue wait
13/404548 us in the second grouped sample is retained without causal inference.

Overall candidate time regressed 2.9601% (one pair improved 5.2157%, the other
regressed 11.5309%). Together with TASK-086/087 this does not establish stable
benefit. Producer batching remains DO NOT ADOPT. Further writer-boundary
instrumentation requires a separate scope decision; no production change,
Unity/real Full Rebuild, Runtime operation, commit or push occurred here.

## 2026-10-12 TASK-087 execution authorization

User authorized TASK-087. State DOING, sole writer resdb.coder.deep. One initial
and at most one eligible reporting/compile/wiring/fixture corrective chain,
600 seconds each and cumulative 1200 seconds. Existing behavior 7 -> adjacent
11 -> original ABBA 4 ordering and production semantics remain frozen. Stable
complete Coder PASS with durable evidence and released writer admits the
independent read-only deep Verifier; parent waits through the serial chain.
No production optimization/default activation, real-project, Unity, Runtime,
Full Rebuild or Git publication is included.

## 2026-10-12 TASK-089 YAML resource cost plan

User aligned two first-version changes: central Worker resource sampling and
conditional reusable locked-text completion buffers. TASK-089-yaml-resource-cost
is TODO, writer none, execution pending. Existing production/fixture sampling
intervals (250/100 ms) are retained, with explicit sampled detection latency;
content/hash/identity/fingerprint/path correctness remains unchanged. One coherent
task covers implementation, focused Reader/resource checks, Candidate Cost adjacent
11 and original/optimized ABBA on fixed generated input with producer batching
disabled. Candidate time, allocations and GC are reported with equal observation
settings and attributable baseline builds. Proposed two-chain allowance is
600 seconds each, cumulative 1200 seconds. No real-project, Unity, Runtime,
Full Rebuild, Git publication or producer-batching activation starts with planning.

## 2026-10-12 TASK-089 execution authorization

User authorized TASK-089 implementation and bounded generated validation.
State DOING, sole writer resdb.coder.deep. The single coherent task covers
Worker-owned periodic resource sampling, Reader hot-path probe removal,
conditional reusable completion buffers, direct correctness checks and same-input
original/optimized ABBA with producer batching disabled. One initial plus at
most one eligible compile/wiring/fixture corrective chain, 600 seconds each and
cumulative 1200 seconds. Stable complete Coder PASS with released writer admits
the independent read-only deep Verifier; parent waits through terminal completion.
No Unity, real resources, Runtime, real Full Rebuild or Git publication included.

## 2026-10-12 TASK-089 final-snapshot recheck authorization

Initial/corrective receipts remain immutable. A final seal-revalidation
observation correction postdated the successful corrective receipt, so a single
validation-only frozen chain was authorized and completed as `PASS` with
`COMPLETE` evidence. Independent read-only deep Verifier review found no
findings. The generated result does not authorize Runtime, Unity, real-project,
Full Rebuild, deployment, release, or producer-batching adoption.

## 2026-10-12 TASK-090 ZT Full Rebuild acceptance plan

TASK-090 is created as `TODO` for one coherent operational closure in
`F:\work\ZT\Client`: local Package/Runtime release and installation, one real
Full Rebuild over `Assets` with any-depth `AIWork` exclusion, deferred large
YAML, producer batching disabled, and complete timing/publication/cleanup
evidence. The target is `<=600s`; `750s` is the single-run stop boundary.
Generated TASK-089 evidence does not substitute for this real-project gate.
The new default route is subagent Coder -> read-only Verifier using the current
GPT-6.1 profiles; cross-session routing requires an explicit User request.
Creation does not authorize release, installation, Unity operations or the run.

## 2026-10-12 TASK-090 terminal analysis disposition

The subsequently User-authorized local release/install and single ZT run are
recorded in TASK-090. The run automatically stopped at its finite budget:
Job 749.8215793 s, Worker candidate 698.8617934 s incomplete, Manifest
50.2315583 s completed, no validation/publication. Processed 47996/133634
records (35.916%), versus prior 11018; Job-wall throughput 64.009894 versus
14.683736 records/s. Sampled Worker peak 492.72 MiB stayed close to prior
493.38 MiB. Different prefixes prevent causal or full-completion forecasts.
Provider/writer/commit/queue inclusive totals remain nested/concurrent.
Independent read-only terminal review passed with limits; functional acceptance
remains INCOMPLETE/CANCELLED and performance NOT MET. Attempt closed, no retry;
TASK-090 remains DOING for a User/Planner cost/design decision. No new repair,
run, deployment or Git publication is authorized by analysis closure.

## 2026-10-13 Full Rebuild candidate/publication boundary alignment

User accepted disposable unpublished Full Rebuild candidates with no promise
of partial recovery, per-batch durable progress or checkpoint resume. Transaction
atomicity, file isolation and canonical/coverage checks remain mandatory; final
generation materialization and durability precede active-pointer publication.
Published-but-unclosed work preserves the index and uses command recovery.
The design is recorded in Full Rebuild v2 section 5.1 and Production Runtime
section 4; implementation and verification remain pending. Durable callback
queues, incremental acknowledgement and lifecycle evidence retain their policy.

Existing source order already closes the candidate writer, durably copies the
database and manifest, validates generation content, and replaces the active
pointer. This is static source evidence only. The next coherent slice aligns
writer-owned SQL command/parameter reuse and candidate/publication durability
with that existing publisher. SQLite journal/synchronous settings remain
undecided. Two parsers, bounded queue, single writer and disabled producer
batching remain the initial baseline; no deployment, second ZT run, tests,
source modification or Git publication occurred in this contract alignment.

## 2026-10-13 TASK-091 candidate write cost plan

User accepted the concrete policy: explicitly owned fresh Full Rebuild candidates
use DELETE/OFF with effective-setting verification, retaining rollback and all
correctness checks; writer-owned provisional Fact commands/parameters are reused.
Other database defaults, incremental/queue/lifecycle durability, two parsers,
bounded queue, single writer and disabled producer batching remain unchanged.
Existing writer close, durable final copy/manifest verification and active-pointer
switch provide the publication boundary; generated verification is still required.

TASK-091-candidate-write-cost is TODO, writer none, execution pending. One
coherent task covers implementation, storage/SQL/publication checks, Candidate
Cost adjacent 11 and fixed-input comparison of storage-only, SQL-only and
combined changes against the original baseline. Declared ABBA/ACCA/ADDA samples
preserve attributable builds and canonical equality; no real performance promise
is inferred. Proposed allowance is two chains maximum, 600 seconds each,
cumulative 1200 seconds. TASK-090's prior attempt remains immutable and its
real-project acceptance is still incomplete. No subagent, code change, build,
test, Runtime deployment, second ZT run or Git publication ran in this planning.

## 2026-10-13 TASK-091 execution authorization

User authorized the frozen candidate-write implementation and generated checks.
TASK-091 is DOING, sole writer resdb.coder.deep, subagent GPT-6.1-sol/high.
One initial and at most one eligible compile/wiring/fixture corrective chain,
600 seconds each and cumulative 1200 seconds, preserve immutable receipts.
Stable complete Coder evidence and writer release admit the independent
read-only deep Verifier automatically; parent waits through terminal completion.
No Runtime release/install, Unity, ZT Full Rebuild, or Git publication included.

## 2026-10-13 TASK-091 Coder terminal, allowance exhausted

TASK-091 implementation is stable; writer released; status BLOCKED,
Functional verdict BLOCKED / Evidence PARTIAL. Initial chain stopped on selector
CS0136 compilation names. Authorized corrective chain built locked Harness and
Production Release with 0 warnings/errors, passed storage-default/readback and
A/B/C/D nullable/canonical tests, then stopped on the isolation fixture's invalid
duplicate source_guid/provider attempt (existing SQLite UNIQUE constraint).
Two chains consumed (19.825s +37.112s); no automatic further fix/run.
Primary2/8 PASS; Candidate Cost11 and all12 ABBA/ACCA/ADDA performance samples
NOT RUN. Failed receipts and stable source binding retained; both owned roots
removed and persistent environment unchanged. Complete Verifier admission is
not satisfied. Next actor User/Planner: decide a new bounded fixture-correction
grant. No generated speedup, production adoption, Runtime/Unity/ZT acceptance
or Git publication is claimed; TASK-090 remains incomplete.

## 2026-10-13 TASK-091 fixture-repair authorization

User authorized one additional 600-second chain solely to separate source
identities inside the invalid isolation fixture. Production UNIQUE constraints,
all assertions, storage policy and the declared eight/11/12-case focused chain
remain frozen. Earlier two Results remain immutable; no automatic retry or
broader repair is allowed. Stable complete Coder evidence admits the declared
read-only Verifier. No Runtime, Unity, ZT or Git publication scope is added.

## 2026-10-13 TASK-091 fixture-repair terminal and attribution

The single additional fixture chain stopped after36.371 seconds. Harness and
Production builds passed; primary4/8 passed, including isolation and failed
rollback invalidation. Fifth publication case was rejected during fixture
construction; adjacent11 and comparison12 remain NOT RUN. Writer released,
cleanup removed, persistent environment unchanged; Verifier not admitted.
Read-only attribution found both new v2 Publication/Cancellation fixtures omit
deferLargeYaml:true and therefore contradict the active v2 admission inputs.
Production validation and contract remain correct. A two-call fixture-only
repair plus one600-second full focused chain is proposed, not authorized.
No performance/adoption conclusion or further Runtime/Unity/ZT/Git action.

## 2026-10-13 TASK-091 v2 fixture authorization

User authorized the two new fixture calls to explicitly defer large YAML,
matching the active v2 contract, plus exactly one full focused chain capped
at600 seconds. No production/constraint/assertion change or retry is admitted.
Stable complete evidence and released writer automatically admit the declared
read-only Verifier; earlier Results remain immutable. Runtime, Unity, ZT and
repository publication remain excluded.

## 2026-10-13 TASK-090 Attempt2 terminal review

Independent read-only Verifier returned `TERMINAL_EVIDENCE_REVIEW_PASS_WITH_LIMITS`.
Evidence binding and cleanup are consistent, but the real run failed in
candidate construction at705.652s with44377/133634 processed (33.208% exact
rounded), no validation/publication and no active-generation change. The
<=600s target and complete-index acceptance remain unmet; no BLOCKER or repair
finding was raised. The card's33.212% display is a non-blocking precision
FOLLOW-UP. No retry, second run, Runtime/Unity operation or Git publication
followed.

## 2026-10-13 TASK-091 v2 fixture terminal and evidence boundary

The authorized chain completed primary8/8, adjacent11/11 and samples12/12;
Harness/Production builds had0 warnings/errors, child0. Final artifact write
failed with validation_workspace_evidence_too_large, wrapper1,64.288 seconds.
Functional generated PASS; evidence PARTIAL; complete performance/build JSON
removed by owned cleanup, so benefit INCONCLUSIVE and complete Verifier not
admitted. Prior Results remain immutable; writer released/environment unchanged.
Read-only attribution: artifact read cap262144 versus omitted final-write cap
default32768. An artifact-local explicit262144 write cap plus one fresh bounded
chain is proposed, NOT AUTHORIZED; shared defaults and product behavior unchanged.
No Runtime/Unity/ZT or Git publication action follows.

## 2026-10-13 TASK-091 evidence-repair authorization

User authorized only the candidate-write artifact's explicit262144-byte final
write cap and one600-second full focused chain. Shared evidence defaults,
production code, all fixtures and sample design remain frozen. Prior Results
stay immutable. Complete durable evidence and writer release automatically
admit the read-only deep Verifier; no Runtime/Unity/ZT/Git action is included.

## 2026-10-13 TASK-091 frozen review completion

Independent read-only `resdb.verifier.deep` returned PASS with no findings.
Primary8/8, Candidate Cost adjacent11/11 and comparison12/12 are bound to the
complete artifact/receipt and stable source/build identities. DELETE/OFF reduced
the generated candidate mean by23.679%, combined storage+reuse by32.053%; SQL
reuse alone was0.602% and inconsistent. This is generated evidence only; real
ZT/Unity/Runtime and <=600s acceptance remain separate. TASK-091 is DONE; no
commit, push, Runtime deployment or second ZT run occurred.

## 2026-10-13 TASK-090 next attempt alignment

TASK-091 generated acceptance is complete. Real-project closure stays in
TASK-090 as proposed immutable Attempt2: one workspace-local release of the
accepted source, matching ZT install after User closure, User reopen/compile,
read-only identity/scope admission, one User-started Full Rebuild, terminal
analysis and independent read-only Verifier. Assets/any-depth AIWork exclusion,
v2 large-YAML deferral and disabled producer batching remain; <=600 seconds is
the goal and750 seconds the stop budget. Generated gains are not a forecast.
This is planning only, awaiting explicit operational authorization; no release,
install, Unity action, real source read, run or repository publication performed.

## 2026-10-13 TASK-090 Attempt2 execution authorization

User confirmed ZT closed and authorized the aligned coherent Attempt2 chain.
Sole writer resdb.coder.deep, GPT-6.1-sol/high subagent. Publish accepted TASK-091
source once in workspace dist, verify/install the matching production release,
then await User reopen/compile/Start and observe exactly one ZT Full Rebuild
with600-second target and750-second automatic stop. Stable terminal evidence
admits independent read-only Verifier under this grant. Preserve Attempt1 and
prior Runtime/index/project data. No retries, code repair, Unity launch, full
regression, persistent environment/PATH changes, external process kills or
Git publication included.

## 2026-10-13 TASK-092 failure attribution execution

TASK-090 Attempt2 failed during candidate construction with only the generic
`fast_full_rebuild_failure`; no validation/publication occurred. Terminal
evidence review passed with limits, while complete-index and <=600s acceptance
remain incomplete. Writer/commit/queue reductions are descriptive local gains,
not proof of real-project completion or a controlled throughput improvement.

TASK-092 is DOING under the user's continuation instruction: one deep Coder
subagent, one bounded failure-classification/context/result-consumer chain,
then stable-snapshot read-only deep Verifier. Preserve initiating reason and
separate cleanup/diagnostic errors; unknown root causes stay unknown. No parser,
route, writer-policy, concurrency or publication-semantic change; no ZT retry,
Runtime publication/install, Unity action or Git publication. Editor status-read
competition is separate. Existing attempts and unrelated dirty state remain.

Workflow clarification agreed after TASK-092 Attempt2: routine compiler,
local-wiring and fixture-construction errors inside an already authorized,
coherent development slice may be corrected by Coder within the cumulative
budget, preserving immutable failure receipts. They do not create a new manual
approval gate. The named frozen acceptance chain remains strict: once source is
stable, its first-failure/one-run boundary is not bypassed. Semantic or scope
conflicts, correctness failures, protected-state impact or budget exhaustion
still return to User/Planner.

## 2026-10-13 TASK-092 initial Coder terminal

TASK-092 implementation is stable and writer released. Functional FAIL / evidence
PARTIAL: one 600-second wrapper chain exited 1 after 43,780 ms. Independent
Harness and Production locked restore/build each passed once, with no observed
warnings/errors. Primary attribution fixtures passed 9/10 executed (15 planned);
first failure is `diagnostic_failure_preserves_initiating_reason`. Remaining five
primary fixtures and the one adjacent run-control suite (10 planned) were NOT RUN.

The failed boundary is known: secondary diagnostic retention tries to write the
create-new immutable Fast terminal a second time after its first publication;
the second write is refused and the initiating result survives without secondary
evidence. Repair must close diagnostic collection before first immutable terminal
publication, preserving result/outcome/publication semantics. No repair or retry
was performed under the exhausted one-shot grant. Task status is BLOCKED awaiting
User/Planner; Verifier is not admitted.

Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task092-initial-20261013/result.json`
and `.codex-artifacts/task092/initial-20261013/coder-result.json`. Source snapshot
`6da0319d26360e70559ba41deb3d3fb90209749a5c9060d557e0f2917fec8faf`
remained stable after validation. Owned run cleanup is removed; persistent
environment unchanged. Historical attempts/protected dirty state were preserved;
Unity/MCP, Runtime activation/deploy/install, ZT rerun, performance and Git
publication remain NOT RUN / NOT AUTHORIZED.

## 2026-10-13 TASK-092 Attempt 2 Coder terminal

User authorized only collecting secondary diagnostic state before the first
immutable Fast result write and one new bounded chain. The source delta is
limited to `FastFullRebuildProduction.cs`: canonical result hashing and in-memory
diagnostic collection before the single create-new terminal write. This delta
has not passed compilation or behavior acceptance; earlier Attempts remain intact.

Attempt 2 exited 1 after 18,171 ms. Harness locked restore passed; the first
Harness Release build failed at `FastFullRebuildProduction.cs(634,18)` with
`CS0103: 当前上下文中不存在名称“success”`. The local was renamed to
`diagnosticsPublished` but `if (!success)` remained. Production restore/build,
the 15 focused fixtures and 10 adjacent run-control fixtures were NOT RUN.
There was no automatic compile repair or retry. TASK-092 stays BLOCKED,
functional FAIL / evidence PARTIAL; writer released and Verifier not admitted.

Receipt: `.codex-artifacts/unityresdb-validation/evidence/project-service/task092-attempt2-20261013/result.json`.
Coder evidence: `.codex-artifacts/task092/attempt2-20261013/coder-result.json`
and the appended task-card Result. Receipt source snapshot is
`52ec966678cc328822b5c48c3fbb967fe176daa14399bd9190e3e79ea9c73e0e`;
changed source SHA256 is
`637c329c4baeda1545da8dff223693f3d5575fce5264ca7f96cb29d57a6083ff`.
Owned cleanup is removed / error none; persistent environment unchanged.
The exact CS0103 is recorded from the attempt output and source check; the
receipt retains only the generic dotnet exit error. Next actor is User/Planner:
the narrow compile fix and a new one-shot validation require new explicit
authorization. Unity/MCP, Runtime/ZT, private resources and Git publication
remain NOT RUN / NOT AUTHORIZED.

## 2026-10-13 TASK-092 Attempt 3 frozen Coder acceptance

The updated authorized coherent-development rule permits routine compile/wiring/
fixture repair without per-error approval while retaining immutable failure
receipts. The continuation changed only the stale `success` reference to
`diagnosticsPublished` in `FastFullRebuildProduction.cs`. Development self-check
budget was 600s cumulative child wall, used 0ms; the subsequent unique frozen
wrapper budget was 600s, used 39,089ms. No extra self-check or second frozen run.

Actual frozen RunId is `task092-continuation-acceptance-20261013`; the requested
`task092-attempt3-frozen-20261013` name arrived after this chain completed. The
actual immutable identity is retained without renaming, copying or rerunning.
Wrapper exit 0; independent Harness/Production locked restore and Release builds
PASS, 0 warnings/errors, five output checks per graph PASS. Focused attribution
15/15 and sole adjacent run-control suite 10/10 PASS, including the original
secondary diagnostic persistence finding. Coder verdict PASS / COMPLETE for
the frozen source/generated scope; source is stable and writer released.

Receipt: `.codex-artifacts/unityresdb-validation/evidence/project-service/task092-continuation-acceptance-20261013/result.json`.
Coder Result: `.codex-artifacts/task092/attempt3-20261013/coder-result.json`.
Tested and recomputed source snapshot:
`01d12ac7450e0409f73103c2f4cc944d4b292aaaa15582827b255417de682cb7`.
Owned cleanup removed / error none; persistent environment unchanged. Earlier
Attempts and protected dirty state remain. Parent Planner may now admit the
independent read-only Verifier; no repeated build/selector, Unity/MCP, Runtime/ZT,
private resource read, real performance acceptance or Git publication follows.

## 2026-10-13 TASK-092 independent review closure

Independent read-only deep Verifier returned PASS / COMPLETE for frozen source
and generated fixtures, with no actionable finding. The secondary diagnostic
loss is closed: collect diagnostics before the single immutable Fast result
write, retain initiating reason and independent secondary failures, keep actual
canonical result hash reconciliation and Service/ack binding. Snapshot/receipt
match; focused15/15 and adjacent10/10 evidence reviewed without rerun.

TASK-092 is DONE; writer/reviewer released. Workflow now distinguishes bounded
routine development correction from strict frozen acceptance. Historical
Attempts remain immutable. TASK-090 complete-index/<=600s acceptance remains
open; this does not recover its lost exception or prove real ZT performance.
Next align local publication/install and a separately authorized real-project
run. No Unity, Runtime deployment, ZT retry, commit or push was performed.

## 2026-10-13 TASK-090 Attempt3 operational proposal

Proposed one coherent workspace-local release, ZT installation, human reopen/
Start, one bounded Full Rebuild and read-only Verifier using independently
accepted TASK-092 snapshot `01d12ac7450e0409f73103c2f4cc944d4b292aaaa15582827b255417de682cb7`.
Keep TASK-091 optimization, Assets/any-depth AIWork policy, deferred large YAML,
two parsers and disabled producer batching. Target600s/stop750s unchanged.
Purpose is complete-index acceptance or attributable new failure evidence,
not a diagnostic-only speedup claim. Attempt1/2 remain immutable. Planning only:
no release/install/run is authorized or executed.

## 2026-10-13 TASK-090 Attempt3 execution authorization

User authorized the whole proposed sequence and confirmed ZT closed. Default
deep Coder subagent publishes and installs the accepted TASK-092 snapshot once,
verifies identity, then waits for User reopen/compile/Start. One real run retains
600s target/750s cooperative stop, accepted scope and immutable prior evidence.
Stable terminal evidence admits independent read-only deep Verifier automatically.
No source repair, retries, Unity launch, protected cleanup, persistent environment
write, process termination or Git publication is included.

## 2026-10-13 TASK-090 Attempt3 terminal Coder Result

The one accepted TASK-092-source release/install and human First Full Index run
are closed, with immutable prior evidence preserved. Publication/install identity
passed (Package/Runtime141/244; `task090-attempt3-20261013`). The authoritative
claim/handoff bound750000ms to command `4799a5d8-fff0-4d25-bf97-9a6678a4e2c9`,
job `job-4799a5d8fff04d25bf979a6678a4e2c9`, one Worker launch
`73b7ca10-0211-4a7e-a1c8-13ca1d8406e5`. Claim09:49:14Z, terminal10:01:44Z.
Functional verdict FAIL/incomplete; <=600s NOT MET. Terminal reason is explicit
`stop_budget_expired`, classification `timeout`, stage `parsing_provider`,
exception absent, route/path null, no secondary errors. No specific YAML cause
is inferred. Processed50743/133634 (37.972%), Facts581360, no active generation.
Manifest78.4398237s completed; candidate671.0837236s incomplete;
validation/publication not entered. Job750.2254098s, Worker749.6141454s and
result749.583s retain distinct clocks. Sampled Worker peak478.39453125MiB.
Terminal cleanup converged Service idle/completed/not_published with requests/
claims absent and staging empty. Receipt/analysis binds source snapshot, matching
release/install and15 copied metadata files;16 binding checks passed. Immutable
evidence: `.codex-artifacts/task090/attempt3-20261013/terminal-evidence/snapshot.json`
SHA256 `771ce36f26953c9f0f40cf6643dbc4961d26c58b5478d7c33e38391aaa7bb332`;
analysis SHA256 `067cbad963d1016613a0c32479aa4622dd3cd95f06046adb192211ae253299a3`.
Writer released; next actor independent read-only deep Verifier for terminal
evidence/result review. No retry, source repair, Unity/MCP click/launch, kill,
private resource reads, persistent environment change or Git mutation followed.

## 2026-10-13 TASK-090 Attempt3 independent terminal review

Verifier returned TERMINAL_EVIDENCE_REVIEW_PASS_WITH_LIMITS: evidence integrity
PASS,complete index FAIL/INCOMPLETE,<=600s NOT MET;no new actionable finding.
Accepted source/release/install,15 copies and16 binding checks match. One750s
run processed50743/13363437.972%,then stop_budget_expired/timeout;candidate
671.084s incomplete,no validation/publication,active unchanged empty. Service/
command/owned staging cleanup converged;this is not normal-success cleanup.

Attempt3 grant closed;writer/reviewer released. TASK-090 remains DOING for
User/Planner design/performance alignment,no automatic repair or new run.
Descriptive throughput67.637 records/s and sampled478.395MiB cannot prove
controlled speedup or predict complete coverage. Historical evidence preserved;
no commit/push or further Runtime/Unity operation performed.

## 2026-10-14 TASK-093 Manifest projection reuse source closure

TASK-093 is DONE for source/generated acceptance. Manifest forms a bounded
meta projection once for production route reuse; exact policy-exclusion
membership remains on disk, with bounded count/sample/truncation diagnostics.
Unknown extensions remain opaque and missing meta remains silently excluded.
Independent Attempt 5 finding-only review returned PASS/WARNING, closing the
Dependencies intermediate-coverage and query-summary propagation findings plus
the stale contract wording. Frozen source
`e2c41ffd0aa50767c45b9e2cd685e81eac93ce48b1348153dd83b6255cdc2400`
binds primary 10/10 and named Worker Gate adjacent 9/9, 55.405 seconds, successful
receipts and removed owned run roots. Complete build transcripts were not
retained; Editor review was static and missing-node reason attribution remains
conservative. No new review or test rerun followed finding closure.

TASK-090 real complete-index and <=600s acceptance remain open. No Editor
execution, Unity/MCP, Runtime release/install, real/private resource read,
Dataset, Full Rebuild, performance, full regression, commit or push is claimed
or automatically authorized by this source closure. Next align the operational
release/install/run gate with User/Planner.

## 2026-10-14 TASK-090 Attempt4 operational proposal

Proposed one coherent release/install/real-run/terminal-review chain using the
accepted TASK-093 Attempt5 source. Keep Assets/any-depth AIWork exclusions,
deferred large YAML, two parsers and disabled producer batching, <=600s target
and existing750s stop budget. Compare phase costs and bounded coverage/memory
evidence with immutable Attempt3 without predicting real speedup from generated
tests. Package/Runtime identity and target closure precede installation; User
reopen/compile/Start remain handoffs within a single operational grant. Proposal
only: explicit execution authorization and ZT closure confirmation are pending;
no new release, install, Unity action, run or repository publication occurred.

## 2026-10-14 TASK-090 Attempt4 execution authorization

User authorized the complete proposed chain and confirmed ZT closed. Dispatch
one deep Coder subagent to publish/install the accepted TASK-093 snapshot, then
await human reopen/compile/Start and observe one bounded real Full Rebuild.
Stable terminal evidence admits the independent deep read-only Verifier without
another approval. Keep600s goal/750s stop and existing scope; no source repairs,
operational retries, process termination, persistent environment changes,
protected cleanup or Git publication. Historical Attempts remain immutable.

## 2026-10-14 TASK-090 Attempt4 terminal review and closure

One accepted TASK-093-source release/install and human-started ZT run ended
failed at resource_available_memory, not750s stop. Independent terminal evidence
review PASS WITH LIMITS; complete index FAIL/INCOMPLETE and <=600s NOT MET.
Job353.2861361s, Manifest56.143217s complete, candidate296.4021359s incomplete;
3247/133989 processed, no validation/publication, active remains empty. Sampled
Worker peak505.51171875MiB; the512MiB system available-physical-memory reserve
is a separate guard and exact trigger sample/external attribution is unavailable.
Exception-local resource path is context, not a proven cause. meta_read0 supports
projection reuse only for the reached prefix; no overall speedup is inferred.

Fourteen originals and seventeen bindings agree, failure cleanup converged,
writer/reviewer released and Attempt4 grant closed. Readiness derived-field
corrections are disclosed with originals preserved. TASK-090 stays DOING for
memory-failure attribution/design discussion; no automatic repair, new run,
release/install, source changes or repository publication follows this review.

## 2026-10-14 TASK-094 Worker memory policy alignment

User aligned the initial adaptive policy; TASK-094 is TODO for one coherent
source/generated implementation and independent review. Service observes launch
available memory once and pins a whole-Worker budget of25%, capped at2GiB;
budget stays fixed. System memory below512MiB warns once; below256MiB for3000ms
monotonically stops, recovery resets the interval. One <=4096-byte numeric
summary retains launch/budget/trigger values without sample history or external
process attribution. A new immutable profile revision preserves old tuples;
no existing real-project profile is activated by this alignment.

TASK-090 Attempt4 remains closed and failed; its exact trigger sample cannot
be reconstructed. Implementation dispatch is pending. No source edits, builds,
tests, Runtime release/install, real profile activation, Unity/Full Rebuild,
performance or Git publication occurred while creating this card. Parameters
are first calibration candidates, not a proven hardware or <=600s guarantee.

## 2026-10-14 TASK-094 source execution authorization

User authorized the coherent source/generated Coder -> independent Verifier
chain. TASK-094 is DOING: one deep Coder, cumulative600-second development
self-check allowance followed by one600-second frozen chain, primary memory
policy fixtures plus named failure-attribution adjacent coverage. Stable PASS
automatically admits read-only deep Verifier; parent waits through completion.
No real profile activation, Runtime release/install, ZT retry or Git publication
is included. Frozen first failure or semantic conflict returns to User/Planner.

## 2026-10-14 TASK-094 Attempt1 frozen review disposition

Coder froze primary18/18 and original adjacent15/15, serial two-graph builds
with0 warnings/errors;45.353s, owned cleanup removed. Independent source/log/
lock/evidence binding agrees, but scoped Verifier returned FAIL/PARTIAL: two
P2 ordinary Worker consumers retain the old lifecycle schema and omit numeric
memory-summary failure projection. Fast guard/session/Service chain is covered;
ordinary normal completion/recovery is not closed. No BLOCKER or extra audit.

TASK-094 is BLOCKED for User/Planner finding disposition; writer/reviewer stopped.
Existing immutable Results and failed self-checks remain preserved. No automatic
Attempt2, real profile activation, Runtime release/install, ZT rebuild or Git
publication is authorized. A repair recheck would cover these two findings and
their immediate regression only.

## 2026-10-14 TASK-094 Attempt2 repair authorization

User authorized repair of the two ordinary Worker consumer P2 findings in one
coherent attempt: actual result schema in completion/recovery lifecycle/timing,
and bounded memory summary in normal/recovered failure Service/UI projection.
TASK-094 returns to DOING. Existing primary and named adjacent assertions remain;
one600-second development allowance precedes one600-second frozen chain. Stable
PASS admits original-finding-only deep read-only recheck automatically. Prior
Results remain immutable; no real activation, deployment, ZT run or Git write.

## 2026-10-14 TASK-094 source/generated closure

TASK-094 is DONE. Attempt2 finding-only independent review PASS/COMPLETE closes
ordinary Worker actual-schema lifecycle/timing binding and bounded failure
memory-summary Service/UI projection. Frozen primary22/22 and original
adjacent15/15, two actual build graphs0 warnings/errors,46.969s; independently
recomputed322-input source
`0536d7a171dccbeca5868008a8e4e5c333156d249009e4918cb6d7afac1c1314`,
six evidence hashes, ten locks and direct Editor/contracts identities agree.
Historical attempts/self-check failures retained; owned run removed, writer
and reviewer released. Recovery coverage uses an admitted timing session,
not a whole-host restart.

Adaptive budget and sustained pressure are source/generated accepted, not
hardware calibrated or active in ZT. TASK-090 complete index/<=600s remains open.
Next align separately authorized release/install/profile activation and one
real run; no automatic deployment, retry or Git publication follows closure.

## 2026-10-14 TASK-090 Attempt5 profile-calibration proposal

Proposed one accepted TASK-094-source publish/install, human reopen/compile and
visible development_validation/v2 activation, one human-started ZT Full Rebuild
and independent terminal evidence review. Explicit profile differences include
128GiB input/8GiB candidate database and30min/2h profile target/elapsed values;
single-source4GiB and parser/queue remain unchanged. Real operational goal600s
and mandatory750000ms run stop remain distinct and unchanged. New launch-adaptive
budget and sustained pressure evidence require the exact registered v2 tuple.
This is a development calibration, not a memory-only causal comparison.

Proposal is NOT AUTHORIZED. No release/install/real activation/Unity action/run
or Git publication performed. One grant may cover the entire coherent chain;
installation still requires confirmed target closure and profile activation is
owned by the existing visible Unity Window/Service channel.

## 2026-10-14 TASK-090 Attempt5 execution authorization

User authorized the complete proposal including development_validation/v2
capacity changes and confirmed ZT closed. Deep Coder subagent publishes/installs
accepted TASK-094 source once, then human reopen/compile/visible activation/Start
handoffs continue the same chain. Keep600s operational target/750s actual stop;
stable terminal evidence admits independent deep read-only Verifier automatically.
No retries, source repairs, direct profile-binding edits, agent Unity actions,
process termination, persistent environment mutation or Git publication.

## 2026-10-14 TASK-090 Attempt5 terminal review and closure

Attempt5 grant consumed and closed; writer/reviewer released. Independent deep
read-only terminal evidence review PASS WITH LIMITS, product FAIL/INCOMPLETE,
complete-index <=600s NOT MET. Run ended cancelled during candidate construction
before validation/publication; prior no-index state preserved, Worker exited,
claim retired and owned staging empty. No retry or source repair performed.

User-reported memory exhaustion and Unity crash are retained as an operational
incident. Captured low-physical-memory interval recovered before sustained-stop
threshold; no memory-stop or explicit OOM text was recorded. This does not prove
Unity/system safety. Actual cancellation source and crash/memory causal order
remain F-01 FOLLOW-UP, without a new evidence-integrity BLOCKER. Detailed frozen
records and clocks are in the task and ignored owned evidence.

TASK-090 remains DOING for User/Planner evidence/design alignment. TASK-094
source/generated closure remains distinct from real-project safety acceptance.
No automatic investigation expansion, Unity restart, release/install, profile
change, rebuild, cleanup, environment registration or Git publication follows.

## 2026-10-14 TASK-095 bounded memory incident evidence

User approved the next source/generated slice after Attempt5 incident analysis.
TASK-095 is DOING: one deep Coder -> independent read-only Verifier chain adds
job-bound Unity/Service/Worker Working Set/private-memory and system physical/
commit evidence plus first-observed cancellation source. Diagnostics are2s-rate
limited, fixed32-sample recent history plus numeric summaries, <=32768 canonical
UTF-8 bytes, terminal output only. Missing probes and diagnostics errors remain
explicit evidence limitations and cannot alter build outcome or initiating reason.

Existing TASK-094 memory policy/limits/profile hashes remain unchanged. No broad
process inventory, automatic memory manipulation, UI expansion, publication,
installation, real resources, Unity action or operational rebuild is authorized.
Source/generated PASS will not establish crash prevention or explain historical
incident causality. TASK-090 complete-index/performance acceptance remains open.

TASK-095 source attempt stopped at its first frozen fixture failure. Production
and Harness locked restore/build passed with 0 warnings, but the required runner
reported `11/12` primary fixtures before
`actual_control_editor_close_first` failed with `NullReferenceException`; its
wrapper then exited nonzero while handling bounded stderr. The adjacent memory
policy suite did not run, so no Verifier was admitted. Three earlier direct
`dotnet` development builds (two failed, one passed) were outside the safe
runner and are disclosed as an execution deviation; their existing G-drive
FixtureProject output was preserved and no persistent-environment claim is made.

TASK-095 remains PARTIAL/INCONCLUSIVE for User/Planner decision. The bounded
collector implementation and actual Service/Worker paths are present in the
working tree, but the editor-close cancellation fixture needs a separately
authorized narrow repair/recheck. No Unity, operational rebuild, cleanup,
release/install, environment mutation or Git publication follows automatically.

TASK-095 Attempt2 consumed the narrow editor-close repair authorization and is
also closed at first subsequent failure. The fixture and production wiring now
pass: primary focused coverage reached `12/13`. The next fixture,
`actual_worker_budget_source_cleanup`, failed because an immutable control file
already existed; the runner's bounded stderr wrapper then exited nonzero. No
adjacent suite or Verifier ran. Attempt1 and Attempt2 remain immutable; the
editor-close fix changed only its direct fixture and `ExternalControlAdapter`
wiring. A separate authorization is required for the budget-fixture failure;
there is no automatic Attempt3, cleanup, Unity action, operational rebuild or
repository publication.

TASK-095 Attempt3 independent deep review completed with evidence self-consistent
and implementation paths covered, but verdict is INCONCLUSIVE / WARNING pending
one P1 contract gap. Primary 13/13 and adjacent memory-policy 22/22 plus the
existing failure-attribution 15/15 passed under the same snapshot, with both
locked graphs at zero warnings/errors, unchanged persistent environment and
owned cleanup removed. Verifier confirmed real Service/Worker collector, commit
counter, exact PID/start, cancellation and terminal consumers; 32-ring/2s/
bounded evidence remained explicit about unavailable roles.

F-01: TASK-095 requires a versioned governing production-execution-profile
addendum for `resdb-memory-incident-evidence-v1`, system physical/commit units,
bounded sample meaning, exact role identity and first-cancellation source/clock
semantics. No such contract addendum is present; task card/roadmap intent is not
a governing contract. Real Unity/crash causality and performance remain warning/
not run. A separate authorization is required for the contract-only repair and
finding-only recheck; no source change, operational rebuild or automatic retry
follows.

TASK-095 Attempt4 finding-only review is complete: F-01 is **PASS/COMPLETE**.
The governing addendum in `production-execution-profile-v1.md:278-329` fixes the
diagnostic schema, terminal boundary, 2s/32-ring/32KiB limits, exact process
identity, Windows physical/commit units, separate clocks and first-cancellation
semantics. The 20,078-byte contract hash matches the frozen Coder Result; no
source or tests were rerun. TASK-095 is DONE for source/generated acceptance.
Real Unity process completeness, historical crash/OOM causality, release/install
and performance remain WARNING/NOT RUN and require a separate operational
decision.

## 2026-10-14 TASK-096 ZT memory diagnostic preparation

TASK-096 is created as TODO for a separate operational gate after TASK-095
source/generated closure. The target consumer is `F:\work\ZT\Client`, currently
confirmed closed. The proposed chain is one workspace-local Package/Runtime
publish, exact local install/activation preserving old state, human reopen and
compile/readiness confirmation, then one bounded human-started diagnostic run
with the existing600s target and750s finite stop, followed by a read-only
Verifier review.

Task creation authorizes no publish, install, Unity action or Full Rebuild. The
historical Unity crash/OOM causal question, complete index, performance and
query acceptance remain separate. User/Planner must authorize the complete
operational chain before Coder acts.

## 2026-10-15 TASK-097 candidate phase attribution closure

TASK-097 is DONE for source/generated scope after Attempt 3 and independent
deep read-only review: PASS / COMPLETE, six primary and eleven adjacent
candidate-cost fixtures passed, both dependency graphs built with zero
warnings/errors, owned run removed and persistent environment unchanged.
Attempts 1/2 remain immutable PARTIAL records. Candidate-cost diagnostics v2
adds fixed provider-core, bridge-publication, bridge-synchronous-wait and
identity/meta-finalization measurements while retaining existing operations.
Nested timing and queue-wait distinctions are explicit; execution policies
are unchanged. No real-project overhead or throughput improvement is claimed.
A new workspace-local release/install and bounded ZT observation need a
separate operational scope and authorization; no automatic rebuild follows.

## 2026-10-15 development UI cleanup alignment

The [Development UI Cleanup v1 contract](contracts/development-ui-cleanup-v1.md)
is accepted design for a basic Project Control cleanup before the next planned
deployment. Implementation and Unity acceptance are pending. A shared summary
separates Service readiness, index availability and operation outcome; Index
becomes the main testing page with explicit admission reasons, existing progress,
finite stop budget and cancellation. Published-but-unclosed work is shown as
index effective / recovery pending. Existing control and safety semantics remain
owned by their contracts; performance targets do not become stop deadlines.

The contract also records an unchecked formal release UI TODO for later visual,
layout, accessibility and user-journey work. It is deferred and does not block
this development cleanup. This documentation update does not implement UI,
authorize deployment, or start a real-project Full Rebuild.

## 2026-10-15 TASK-098 development UI source snapshot

TASK-098 Coder implemented the shared Project / Service / Index / Operation
summary, folded Setup technical settings, made Index the operation/progress/
configured-budget/cancellation page, and retained the existing five tabs and
control entry points. Unknown admitted job origin/deadline stays unavailable;
Service uptime is never substituted. Prior generation, cancellation submission,
terminal outcome and publication/convergence remain separate.

Bounded self-check Attempt 2 compiled all 61 current Editor sources with real
Unity 2022.3.47f1 API references and 14 focused presentation fixtures with zero
warnings/errors. Attempt 1's temporary duplicate-UnityEditor reference failure
is retained. Fixture execution in Attempt 2 is INCONCLUSIVE: the installed Unity
NUnit requires the unavailable .NET Remoting CallContext under the offline net10
runner; all 14 fail before their first assertion, so no fixture PASS is claimed.
The two-run allowance is exhausted. Coder released the stable writer for the
declared read-only review and User/Planner handling of this validation boundary.
No Unity launch/MCP, live UI, TASK-097 rerun, release, install or real-project
operation occurred. Combined TASK-098 UI + TASK-097 operational acceptance remains
separately pending.

## 2026-10-15 TASK-098 authorized repair and focused closure

The accepted observation-error FOLLOW-UP is repaired: published/completed status
cannot imply terminal convergence when the request/claim observations failed.
The helper keeps the index effective and marks terminal convergence unconfirmed;
the adjacent fixture also checks independent generation availability and restored
completion wording after observations succeed.

Attempt 4 compiled all 61 current Editor sources and 15 fixture methods with real
Unity 2022.3.47f1 API references, zero warnings/errors, and executed 15/15 with real
official NUnit 3.14 netstandard2.0 assertions. Attempt 3's task-local reference
resolution failure remains preserved with logs and artifacts; Attempts 1/2 were
not changed. The repaired snapshot is released for the narrow independent recheck.
User authorized one combined TASK-098/TASK-097 local release and ZT installation
after that recheck; no release/install, Unity launch or real operation occurred
in this source stage. Human Unity compilation/readiness and interaction/diagnostic
acceptance remain separate subsequent gates.

## 2026-10-15 TASK-098 independent source review

Independent read-only review is complete: no BLOCKER, one FOLLOW-UP concerning
completion wording when request/claim reads fail. The error remains visible and
command authority is unchanged. User disposition is pending; this is not an
automatic repair or deferral. Overall TASK-098 remains INCONCLUSIVE / PARTIAL
because focused assertions could not run under the offline NUnit runtime.
Real-API Editor compilation is confirmed evidence, not live Unity acceptance.
The next consumer release/acceptance must combine TASK-098 UI and TASK-097
diagnostics in the same Package/Runtime snapshot, with UI behavior and diagnostic
results reported separately. No deployment or real-project run has started.

## 2026-10-15 TASK-098 combined local deployment

Independent narrow source repair review confirmed PASS / COMPLETE and CLOSED the
observation-error FOLLOW-UP. The already authorized single publisher chain then
produced `0.3.0-preview.1-task098-ui097-20261015a`, combining the reviewed UI with
accepted TASK-097 Runtime. Existing distribution verification passed; the same
release's packaged installer installed/activated it into `F:\work\ZT\Client`.
Only the two matching ResDB manifest/lock references were switched, preserving
all other bytes. Complete 143-file Package and 244-file Runtime inventories,
release/pointer/launcher binding and launcher `-ValidateOnly` passed.

Fresh closed-project admission passed without process termination. Protected
administrative hashes, metadata for 7785 old generated files, all 14 prior release
manifests and persistent environment were unchanged; exact package/pointer/launcher
backups and immutable stage receipts are retained. Coder released the stable
deployment for independent read-only review. TASK-098 remains DOING: User reopen,
consumer compilation/readiness, UI interaction and joint diagnostic acceptance
remain pending. No Unity/Service/index start, new Full Rebuild, source/test rerun,
remote publication or Git commit/push occurred in this deployment.

Independent deployment review subsequently confirmed PASS / COMPLETE for the
local release/install stage, matching release identity, exact package-reference
deltas and existing preservation evidence. No further runs or source edits were
performed. The next actor is User: reopen ZT, confirm compilation/readiness and
inspect Project Control before any index/control action. Live UI and TASK-097
diagnostics remain DEFERRED; this is not full operational acceptance.

## 2026-10-15 TASK-098 joint bounded live observation

User confirmed clean ZT compilation, new UI and explicit Service Retry/readiness,
then authorized and started one joint TASK-098/TASK-097 First Full Index. The
750s command budget ended in CANCELLED / stop_budget_expired / NOT PUBLISHED,
58115/133989 records. No baseline was published; 600s target was missed. Worker
exit, claim retirement, acknowledgement/lifecycle and empty staging are bound
by the captured evidence. No second run, retry or control automation occurred.

Independent terminal evidence consistency review PASS / WARNING: all four
TASK-097 production phases measured with nested semantics retained; memory
evidence PARTIAL due to two unavailable observations. This is diagnostic evidence,
not complete-index or performance acceptance. TASK-098 remains DOING pending
human terminal Index-page feedback and UI disposition. The next step is read-only
cost analysis, not another automatic Full Rebuild or implementation change.

Human terminal Index screenshot subsequently confirms cancelled/no-baseline,
retained 58115/133989 phase records and disabled Cancel with its reason, matching
the reviewed JSON evidence. A nonblocking stale bottom `request queued` message
is recorded for UI disposition; no repair or new run was started. The observed
basic UI path is documented; complete-index/performance goals remain unmet.

## 2026-10-15 frozen UI simplification and performance investigation route

User accepted the dated noise-reduction revision in
[Development UI Cleanup v1](contracts/development-ui-cleanup-v1.md). Keep compact
normal-state information, show errors/recovery only when applicable and move
technical/history/unavailable fields into details. Hide/fold non-current actions,
retain adjacent reasons for a blocked main action, and replace stale queued
acknowledgements with matching observed state. This is not yet implemented or
validated; formal release UI remains deferred.

The next performance step is bounded read-only attribution of actual Manifest
preparation, sequential resource routes and Aggregator/single-writer flow using
existing evidence. Evaluate finite resource concurrency only after those
boundaries are clear; do not infer execution concurrency from profile values or
sum nested measurements. No new instrumentation, scheduling change, source
dispatch, release or real-project run is authorized by this design freeze.

## 2026-10-15 Manifest preparation boundary alignment

User accepted retaining the current Full Rebuild preparation sequence: frozen
scope/callback fence, one zero-content Inventory, Manifest classification and
single meta parse with reusable projection, global sorting/identity constraints,
and persisted Manifest validation before resource processing. Existing workflow
already requires development preparation before dispatch.

The next proposed performance scope separates Manifest collection/parsing,
sorting/persistence and readback validation. Repeated record traversals are
confirmed in source, but exact subphase costs and safe consolidation remain
unproven. Preserve reopening/recovery validation; assess same-process reuse from
evidence. Resource concurrency remains a later candidate because both the
production loop and content-stream capacity currently serialize ordinary work.
See [TASK-098 preparation alignment](tasks/TASK-098-development-ui-cleanup.md).
This is design alignment; implementation scope/acceptance is the next decision.

## 2026-10-15 TASK-099 Manifest preparation attribution prepared

[TASK-099](tasks/TASK-099-manifest-prep-cost.md) is TODO with an executable
source/generated scope for preparation total, lazy collection/meta parsing,
sorting/persistence and readback validation. It explicitly handles collection
nested within the sort call, interrupted/disabled observation and bounded
terminal evidence. Existing preparation order, checks, resource scheduling and
memory/queue limits remain the basis. Coder/Verifier dispatch awaits the task
grant; optimization and representative deployment/runs are later decisions.

## 2026-10-15 TASK-099 source/generated closure

TASK-099 is DONE: Coder and independent read-only Verifier both PASS within the
frozen source/generated scope. The single frozen owned chain `task099-frozen01`
completed in 47.855s, primary 9/9 and adjacent 11/11; production and Harness
graphs built with zero warnings/errors. Source identity independently matches
`1d2b9639ef2970edfeda7a65ed629cb32fce8bf6eee5bf7c593e2675d6f0b0f4`.
Cleanup is removed and persistent environment unchanged; development failures
remain preserved. No findings require repair.

Candidate-cost v3 now exposes fixed preparation total, collection,
sorting/persistence and readback spans while retaining prior timing meanings and
execution/check order. Evidence WARNING remains for generated overhead and absent
representative measurements: this is not a speedup or complete-index acceptance.
No local release, consumer installation, Unity operation or real Full Rebuild ran.
Next is User/Planner alignment of a separately scoped representative measurement;
TASK-098 UI simplification remains independently pending.

## 2026-10-15 TASK-100 ZT preparation measurement planned

[TASK-100](tasks/TASK-100-zt-manifest-cost.md) is TODO. User authorized writing
the agreed plan: one workspace-local TASK-099 Package/Runtime release, installation
into closed `F:\work\ZT\Client`, human reopen/compile and one human-started
Full Rebuild with explicit 750s stop budget. The 600s performance target remains
separate. Observe Manifest total/collection/sorting-persistence/readback plus
existing throughput/memory and terminal state, then obtain independent read-only
evidence review. Partial/cancelled diagnostic validity does not imply index or
performance acceptance. Current UI remains; simplification and optimization are
outside this task. Execution grant and current consumer closure are pending;
task creation has not started publication, installation or a real run.

## 2026-10-15 TASK-100 diagnostic closure

TASK-100 is DONE after its authorized local release/install, human readiness/
Start and one observed 750s run; independent review PASS / WARNING, no findings.
Release `0.3.0-preview.1-task100-manifest099-20261015a` contains accepted TASK-099
source; 143 Package/244 Runtime entries and consumer bindings match. Historical
state/releases are retained. Final 66-item evidence inventory verifies under
`.codex-artifacts/task100-20261015a/`.

Completed Manifest preparation is `217.775135s`: collection/classification/meta
`209.900563s` (96.384081%), sorting/persistence `6.883020s`, readback validation
`0.991551s`. The latter is not this run's dominant preparation cost. These spans
partition preparation ticks and remain nested in candidate build.

Full Rebuild remains INCOMPLETE: `cancelled / stop_budget_expired`,
63501/133989 processed, no publication/active generation. Worker exited, claim
retired, acknowledgement/command completed and staging empty without manual
Cancel. No complete-index or <=600s performance acceptance is claimed.
Memory is PARTIAL with two unavailable observations; process-lifetime and sampled
peaks remain distinct. Raw observer elapsed display had a disclosed timezone
conversion defect; verified derived elapsed uses original UTC/numeric deadline.
Next is evidence-based attribution of the dominant collection component, not
an automatic rerun, concurrency change, removed check or UI implementation.

## 2026-10-15 development snapshot before Manifest optimization

User requested a repository commit before further design/implementation. The
checkpoint groups accumulated Package source, build/release scripts, tests,
contracts, workflow and TASK-065 through TASK-100 records. It is a development
snapshot, not a declaration that every historical task or Full Rebuild acceptance
is complete. TASK-099 source/generated and TASK-100 diagnostic review passed;
representative full-index completion and <=600s performance remain unmet.

Machine-local Codex/FixtureProject configuration and its installed-release
references are preserved outside the checkpoint. Workspace and historical
tool-local generated validation artifacts and `dist/` stay local/ignored; no
evidence or release was deleted. Subsequent work remains read-only analysis of
the 209.900563s collection/classification/meta component until a new scope is
agreed. No optimization, operational rerun or remote push is implied.

## 2026-10-15 TASK-101 resource observation consolidation prepared

[TASK-101](tasks/TASK-101-manifest-observation-reuse.md) is TODO after User
accepted the design direction. Full Rebuild v2 section 5.3 assigns per-resource
path resolution and coordinated reads/checks to one observation owner. Frozen
path data and bounded meta projections may be reused; required later identity/
stability observations cannot be replaced by earlier values. Existing exclusions,
root/reparse checks, validation, scheduling and resource limits remain in force.

One coherent source/generated task covers implementation and focused regression,
then independent read-only review. No production change or dispatch has started.
TASK-100's 209.900563s grouped collection cost motivates the work but does not
prove the contribution of any individual check. Real-project deployment/run,
speedup and complete-index acceptance remain separately pending; current timing
spans suffice for a later comparison without new per-resource instrumentation.

## 2026-10-15 TASK-101 source/generated review

TASK-101 implementation produced `ResourceObservation`, which owns deterministic per-resource path
resolution and reuses it for direct consumers while retaining independent
temporal Inventory identity, reparse, source/meta stability and fail-closed
checks. Production/Harness Release builds are warning/error free; the focused
selector is 12/12 with TASK-099 preparation adjacent 9/9. The independent
Verifier later recorded one P2: mutable presence/reparse state from the pre-
Inventory check is reused at the read boundary instead of being reacquired.
This violates the v2 temporal-boundary rule, so the final frozen verdict is
FAIL pending User/Planner disposition. The source/generated evidence remains
complete and attributable, but it is not an acceptance. No representative ZT
release/install, Unity operation, real Full Rebuild, speedup or <=600s result is
claimed; no Git publication was performed. The prior provisional PASS wording is
retained in the task card as history and superseded by the Verifier addendum.

User authorized TASK-101 Repair Attempt 1 on 2026-10-15. The repair is limited
to reacquiring presence/reparse state at the actual source/meta read boundary;
deterministic path reuse and all temporal identity/stability and fail-closed
guarantees remain required. No operational ZT measurement starts until this
finding is resolved or explicitly accepted. The repair Coder/Verifier chain is
complete: the original P2 is closed with primary 12/12, adjacent 9/9 and
zero-warning/error builds. TASK-101 source/generated work is now closed, while
representative ZT measurement, real Full Rebuild and <=600s acceptance remain
separate and unrun.

## 2026-10-15 TASK-102 representative measurement started

[TASK-102](tasks/TASK-102-zt-observation-reuse-measurement.md) covers one local
release/install and one human-started ZT Full Rebuild using the TASK-101 repair
snapshot. It measures the existing preparation/candidate/memory evidence and
reports diagnostic validity separately from complete atomic publication and the
`<=600s` target. Historical releases, consumer data and prior evidence remain
preserved; no source optimization or automatic rerun is part of this task.

TASK-102 readiness recovery passed and bound the installed release, but the
armed observer saw no command/claim during its full ten-minute admission window.
It therefore stopped as `BLOCKED / PARTIAL` without a Full Index run, samples,
Worker, deadline or publication evidence. The user-reported click cannot be
attributed to this command without a durable claim. Any new observer/Start
attempt requires a separate bounded authorization.

TASK-102 is now closed as a diagnostic measurement: release/install and one
human-authorized run were independently reviewed PASS/WARNING. The run stopped
at its 750s budget with `65981/133989`, no publication and no active generation;
Full Rebuild and `<=600s` acceptance remain incomplete. Preparation measured
`173.878288s` total and `163.225597s` collection/classification/meta, but the
late command admission had no periodic observer samples, so no speedup claim is
made against TASK-100. Any complete-index run is a new bounded decision.

## 2026-10-16 TASK-103 source/generated closure

[TASK-103](tasks/TASK-103-yaml-fact-lifecycle.md) is DONE after User accepted
the independent Functional PASS / Evidence PARTIAL review. Ordinary YAML now
reuses bounded parse-owned buffers, omits disabled diagnostic summary work and
reuses exact canonical-byte evidence for immutable Provider/Aggregator batches.
Independent-input validation and Writer attempt/binding/accounting checks remain.

Original primary tests passed 16/16; that chain remains historically PARTIAL
because V4 required a document count removed with the optional summary. The
minimal explicit V4 opt-in repair passed three targeted cases and independent
review. Both graph builds passed; the final source identity is
`7baf61f4051531c5cf2bd3fd2a6efb690c4d9ca19e9c8e0fc86a528a2595ff6c`.
No final 16-case rerun or independent lifecycle summary artifact is claimed;
generated reduction counts are supported by passing assertions. V4's added
per-document summary retention remains a non-blocking deferred FOLLOW-UP.

Next is a separately authorized workspace-local release/install and bounded ZT
measurement of the accepted source, using existing timing/memory evidence.
No actual deployment, Unity operation, real rebuild, representative speedup,
complete-index acceptance, commit or push is implied by source-stage closure.

## 2026-10-16 TASK-104 representative diagnostic closure

[TASK-104](tasks/TASK-104-yaml-lifecycle-measurement.md) is DONE with independent
diagnostic PASS / WARNING. Accepted TASK-103 source was published/installed into
ZT, then one human-started750s run was observed from admission through automatic
budget cancellation and safe cleanup. Progress65699/133989; no publication or
active generation. Full Rebuild and <=600s acceptance remain incomplete.

Preparation187.020691s, Provider core438.530812s and Writer119.399063s do not
prove speedup: ordinary route processed6352574055 bytes versus TASK-102's
6512340118, and throughput12.793948 versus12.806103MiB/s is similar. Retained
26-sample observation,15 terminal checks, release identity and cleanup passed
review. Original observer elapsed timezone offset is explicitly normalized;
one missing Service sample and partial memory evidence remain warnings.
Next is discussion/attribution from existing data, not an automatic rerun,
additional source repair, deployment or Git publication.

## 2026-10-16 TASK-105 event/path source gate closed

[TASK-105](tasks/TASK-105-yaml-event-paths.md) is DONE for its source/generated
gate, with independent Functional PASS / Evidence COMPLETE and no findings.
Lightweight events and deferred field paths retain the shared parser validation,
exact output and V4-required counts/coordinates. Frozen run
`20261016T044546565Z` passed both zero-warning/error builds, primary9/9 and
ordinary/V4 adjacent9/9; source SHA-256
`174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
Generated diagnostic objects4882→0 and full-path constructions1282 (prior
algorithm-derived)→1 (measured) demonstrate removed work, not real-project
speedup. Environment unchanged and owned cleanup removed. Representative
throughput, complete real-project publication and <=600s remain deferred;
deployment, operational execution and Git publication are not authorized by
this source task. Next is alignment of separate operational acceptance.

## 2026-10-16 TASK-098 UI follow-up deferred and task closed

User accepted the remaining nonblocking stale generic action-message noise as a
future UI follow-up. TASK-098 is closed; no repair or rerun will be added to
that task. The implemented development UI and its TASK-097 combined diagnostic
evidence remain historical and accepted within their declared boundaries.
Formal release UI remains a separate future task. The next route is a new,
separately authorized representative Full Rebuild acceptance using the TASK-105
source snapshot; this UI disposition does not authorize deployment or a real
project run.

## 2026-10-16 TASK-106 representative Full Rebuild acceptance prepared

[TASK-106](tasks/TASK-106-representative-full-rebuild.md) is TODO. It is the
single coherent operational follow-up to TASK-105: publish/install that exact
source locally, perform one human-started ZT Full Rebuild and independently
review release identity, progress, phase costs, memory, terminal state,
atomic publication and cleanup. The existing 750-second stop budget is the
observation boundary; the `<=600s` product target remains a separate result.
Large YAML, source changes, new instrumentation, UI work and concurrency or
memory-policy changes are excluded. ZT being closed satisfies only the install
prerequisite; no publish, install or Unity operation is authorized yet.

## 2026-10-16 TASK-106 preparation stopped, independently reviewed

After User execution authorization, Coder published/installed
`task106-zt-20261016a` but continued after the first offline-publish failure,
violating the frozen first-failure rule. Incorrect launcher-path calls and
missing guarded preparation/protection evidence are disclosed in the immutable
Result. Independent review is BLOCKED / PARTIAL: current source, selected
release/consumer hashes and entry point match accepted TASK-105, but current
identity cannot retrospectively prove missing historical safeguards. No actual
damage or product implementation defect was established. Unity, observer and
TASK106 Full Rebuild were NOT RUN; performance and publication are NOT EVALUATED.
The task is BLOCKED pending User disposition of the current installation and
a new bounded continuation grant. No automatic retry, rollback or run follows.

TASK-106 Attempt 2 then ran one fresh guarded admission invocation and stopped
at its first failure: PowerShell line 109 evaluated `.Count` on an unwrapped
empty release-inventory result. Independent read-only review confirmed this is
an evidence-wrapper defect, not a product/release defect; baseline source,
release and consumer identity remain consistent. Consumer protection/ownership
checks, Unity readiness, Observer, Full Rebuild and all operational metrics are
NOT RUN. Attempt 2 is BLOCKED / PARTIAL and immutable; a wrapper repair and
new admission require a separate User/Planner authorization.

TASK-106 Attempt 3 was separately authorized to repair only that wrapper, but
its single admission invocation stopped at the same PowerShell empty-pipeline
`.Count` boundary. Independent review confirmed the attempt-local script and
receipt, source/release identity and equal persistent-environment snapshots;
no later consumer, Unity, observer or Full Rebuild checks ran. Attempts 1–3
remain immutable. This repeated failure now requires a bounded design review of
the evidence-wrapper implementation before another repair authorization; no
automatic retry or real-project operation follows.

TASK-106 Attempt 4 corrected only the three inventory call boundaries. The
single admission passed Package143/143, release Runtime244/244 and installed
Runtime244/244, then stopped at the cleanup predicate. Independent review
closed the Count finding and identified an adjacent wrapper mismatch: it
rejects normal persistent Worker staging roots by presence. Bounded current
inspection found both standard roots empty; receipt-time contents were not
retained, so this is not a retrospective admission PASS. Attempt 4 remains
BLOCKED / PARTIAL, with no established product cleanup defect, no deletion and
no Unity/observer/Full Rebuild. A cleanup-predicate correction and fresh
admission require User disposition; original Attempts 1–4 remain immutable.

TASK-106 Attempt 5 corrected only the cleanup predicate and path attribution.
Single admission exited zero; independent original-finding review PASS /
COMPLETE closes the cleanup finding, with no actionable adjacent finding.
Both exact standard Worker roots are EMPTY, inventories143/244/244 and
installed launcher ValidateOnly pass; environment unchanged and no mutation.
Only empty-root success was dynamically exercised; rejection branches were
reviewed statically. Prior failed attempts/historical evidence gaps remain
unchanged. Next is human ZT reopen/clean compile/readiness; observer, command,
Full Rebuild, publication and representative performance remain NOT RUN.
TASK-106 stays DOING for that operational acceptance, not DONE for the admission.

## 2026-10-16 TASK-106 single-run diagnostic independently reviewed

User reopened ZT, confirmed clean compilation/Retry readiness, and started
one750s Full Rebuild after observer arm. Command
`54d73b39-7dad-49e7-9367-fb577079b8b9` reached cancelled/stop_budget_expired at
08:50:53Z, progress64389/133989, no publication or active generation. Both
Service/Worker first-cancellation records identify budget expiry; evidence
does not exclude a later redundant human click. Independent review verified
48 evidence files and15 terminal bindings; bounded readiness/control/ack/exit/
empty-staging gate PASS with no repair finding. Complete-index functional
verdict INCONCLUSIVE, evidence PARTIAL (cancelled run and unavailable memory
observations), <=600s not met. Preparation187.876636s, Provider393.708444s,
Writer155.935496s are distinct nested/parallel measurements, not additive.
All26 normalized sample elapsed values are correct; raw inherited timezone
offset remains preserved. TASK-106 remains DOING for User/Planner disposition
of the incomplete acceptance; no active observer/Worker, retry or new run.

## 2026-10-16 TASK-107 preparation and Writer design prepared

[TASK-107](tasks/TASK-107-preparation-writer.md) is TODO after User aligned one
coherent preparation/Writer optimization task. Contract section5.6 assigns
bounded `.meta` content/strong-identity acquisition one owner, avoids ordinary
conflict-check text/line materialization, and selects consumer-side bounded
transaction collection only for fresh Full Rebuild candidates. Retain initial
32-operation/4MiB bounds, flush at explicit completion boundaries and open no
transaction while awaiting more input. Producer batching remains unadopted;
incremental policy, concurrency, memory limits, parser and publication stay intact.

Preparation and Writer metrics remain separately attributable. Existing aggregate
batch statistics are reused; no new per-resource logging or timing framework is
required. One source/generated Coder-to-Verifier chain is prepared but not yet
dispatched. A later combined operational grant evaluates the same release's
preparation, Writer, candidate wall time, memory and complete-index acceptance;
fewer commits are not performance proof. TASK-106 remains DOING/incomplete and
its immutable cancelled-run evidence is not rewritten. No deployment, Unity
operation, real rebuild or Git publication follows from task creation.

## 2026-10-16 TASK-107 Coder terminal — partial source/generated closure

TASK-107's authorized Coder slice completed S1 preparation ownership, S2 fresh
Full Rebuild consumer collection and S3 bounded metric retention. The final
Harness/Production graphs and frozen chain passed with 0 warnings/errors,
Manifest observation 12/12 and ordinary/V4 adjacent 9/9. The source snapshot
is recorded in the immutable Coder Result as
`b07240ac73a912cc720d10500f6b42a650912ece61a8a32d7b4e18bae3dca2ee`.

The task-specific Writer operation/byte/barrier/empty-queue/cancellation/
rollback matrix was not independently executed. TASK-107 therefore remains
`INCONCLUSIVE / PARTIAL`; Verifier admission is NO and no Verifier was
dispatched. Existing producer-batching non-adoption and TASK-106 incomplete
operational evidence remain unchanged. Next action is User/Planner disposition
of one narrow Writer-matrix continuation or deferral; no release, Unity run or
Git publication follows automatically.

## 2026-10-16 TASK-107 source execution authorization

User authorized TASK-107's serial subagent Coder-to-Verifier chain ("ok 派发任务").
The task is DOING: one Coder implements preparation ownership, fresh-candidate
consumer transaction collection and bounded existing-metric retention together.
After stable passing source/generated admission, independent Verifier reviews
read-only under the same grant. Parent waits for both terminal handoffs without
reviewing changing sources. No deployment, Unity, representative run or Git
publication is authorized by this source execution grant.

## 2026-10-16 TASK-107 Writer matrix Attempt 3 stopped

The explicitly authorized nonzero fixture GUID correction was followed by one
guarded frozen Writer matrix chain. Both build graphs passed with zero warnings/
errors. The operation-bound case passed; the byte-bound case failed, leaving
eight expected cases NOT RUN. Owned cleanup succeeded and persistent environment
was unchanged. Source attribution points to an invalid fixture transaction-byte
policy versus its configured legal message bounds; the caught case exception
was not retained. This is not proof of a production Writer defect.

TASK-107 remains INCONCLUSIVE/PARTIAL and Verifier admission NO. Coder stopped;
no rerun or operational action followed. Before another implementation attempt,
User/Planner should consolidate legal fixture setup, retained failure details
and the original required Writer coverage rather than authorize repeated
single-case patches. Prior results remain immutable; no production limits,
incremental semantics or publication guarantees are relaxed.

## 2026-10-16 TASK-107 coherent fixture/evidence continuation authorized

User accepted the read-only diagnosis and authorized a consolidated Attempt 4:
legal fixtures, deterministic start/collection/failure sequencing, safe test
cleanup, retained failure details and missing original S1/S2/S3 assertions.
Development checks precede one complete frozen source/generated chain; no
further isolated-case patch loop is planned. Production strategy/limits and
incremental/publication semantics remain frozen. Stable complete evidence
automatically admits independent read-only Verifier. Attempts 1–3 remain
immutable; no Unity, deployment, representative run or Git publication follows.

## 2026-10-16 TASK-107 source/generated closure

[TASK-107](tasks/TASK-107-preparation-writer.md) is DONE for its original
preparation/Writer source/generated scope. Attempt 4's single frozen run
`20261016T135205799Z` passed primary 22/22 (12 Manifest and 10 Writer) and
original ordinary/V4 adjacent 9/9. Both dependency graphs have zero warnings/
errors; environment is unchanged and owned cleanup succeeded. Source snapshot:
`53275e2b334395e93b5b80d60844540451b4663f37de4f709300ce872441503c`.
Independent read-only Verifier returned functional PASS / evidence COMPLETE
with no actionable findings. Attempts 1–3 remain immutable PARTIAL history.

Preparation ownership, fresh-candidate consumer collection and bounded metric
retention are accepted together; producer batching remains unadopted and
incremental/publication semantics remain intact. TASK-106 remains DOING with
incomplete operational acceptance. Actual preparation/Writer performance,
memory, complete-index publication and the <=600s target remain pending a
separately authorized operational gate. No deployment, Unity operation, real
Full Rebuild, commit or push follows from this closure.

## 2026-10-16 TASK-108 combined operational acceptance authorized

[TASK-108](tasks/TASK-108-preparation-writer-run.md) carries the accepted
TASK-107 preparation/Writer source together through one workspace-local
release, closed-ZT install, human reopen/readiness and one human-started
750-second Full Rebuild. User agreed to this coherent serial subagent
Coder-to-Verifier task. Installation waits for current closed-project
confirmation; Observer readiness precedes the human Start handoff.

Compare preparation and Writer separately with TASK-106, retaining workload,
bytes, batch/operation/commit distinctions, memory and terminal/cleanup evidence.
<=600s remains the product target, not a prerequisite that must be proven
before running. A cancelled partial run is diagnostic only. No new optimization,
UI, policy tuning, second real run, process termination or Git publication is
included. TASK-106's incomplete result and TASK-107's accepted source/generated
scope remain unchanged.

## 2026-10-16 TASK-108 Coder terminal — bounded diagnostic run

[TASK-108](tasks/TASK-108-preparation-writer-run.md) delivered one matching
TASK-107 local Package/Runtime and observed one human-started750s command.
Source338-file digest was stable; inventories143/244/244 and consumer binding
passed. Automatic `stop_budget_expired` cancellation closed with ack, retired
claim, Worker exit and empty owned staging roots. No index was published;
70427/133989 records were processed and `<=600s` was not met.

Preparation157.058752s versus TASK-106187.876636s; Writer inclusive87.367493s
versus155.935496s, with changed partial bytes/operations and increased queue/
Bridge waiting. These diagnostics do not establish an overall speedup. Coder
functional PASS covers bounded installation/lifecycle/cleanup only; evidence
WARNING and complete-index PARTIAL remain separate. Stable Coder Result is ready
for the declared independent read-only Verifier; no rerun, tuning or new
optimization is authorized.

## 2026-10-16 TASK-108 independent diagnostic review complete

Independent Verifier returned PASS / WARNING for local delivery and the one
diagnostic cancellation/ack/Worker-exit/cleanup chain, with no actionable
findings. All70 frozen evidence files/two documents,338 source inputs,
release143/244 inventories and15 terminal assertions were independently checked.
Complete-index acceptance remains PARTIAL / INCOMPLETE: budget cancellation,
70427/133989 processed, no published generation and <=600s NOT MET.

Preparation decreased30.817884 observed seconds and Writer inclusive work and
commits declined, but queue/Bridge waits increased and the partial source bytes
differ. No overall speedup is accepted. TASK-108 remains DOING for User/Planner
disposition, with both agents stopped and no active operation; TASK-106 and
TASK-107 historical acceptance boundaries stand. Subsequent scope is a user
decision, not an automatic retry/repair; no Git publication was performed.

## 2026-10-16 TASK-109 parse and preparation scope aligned

[TASK-109](tasks/TASK-109-parse-preparation-cost.md) is TODO / execution
NOT AUTHORIZED after User agreed one coherent attribution, evidence-selected
optimization and same-input verification task. Retain fixed generated inputs
and a pre-optimization source/build-bound baseline; distinguish reader/envelope,
syntax events, reference/Fact construction and preparation observation/meta/
classification costs. Preserve semantic/stability guarantees and current Writer
configuration. Generated evidence and independent read-only review cannot close
representative performance, full-index publication or the <=600s target.

No Coder/Verifier was dispatched and no build/test or operational action follows
from this scope agreement. TASK-107 stays closed for source/generated acceptance;
TASK-106/108 incomplete operational history and frozen evidence are unchanged.

## 2026-10-16 TASK-109 source execution authorized

User explicitly authorized "开始执行" for TASK-109's serial subagent
Coder -> independent read-only Verifier chain. The agreed source/generated
scope, fixed-input baseline protocol, bounded development allowance and single
frozen acceptance chain apply. Parent waits for stable Coder completion before
review admission; no deployment, real rebuild or Git publication is authorized.

## 2026-10-17 TASK-109 source/generated closure

[TASK-109](tasks/TASK-109-parse-preparation-cost.md) is DONE for its frozen
attribution/optimization/source-generated scope. Coder and independent read-only
Verifier returned PASS / COMPLETE with no findings; both stopped. Fixed generated
inputs bind a retained pre-optimization baseline and one final frozen chain,
13/13 primary groups,108 samples,9/9 adjacent and zero-warning/error Production
and Harness builds.

The sole production change copies ordinary envelope-reader text in spans while
retaining header/line/ownership behavior. Evidence demonstrates removed scalar
copy work and lower long-scalar envelope-layer timings, with mixed/overlapping
other distributions explicitly retained. No whole-Provider/project speedup,
allocation saving or preparation improvement is inferred. Required meta
structural validation/file observations and Writer configuration remain unchanged.

No deployment, Unity or real-project operation occurred. Representative
performance, complete-index publication and <=600s remain separately authorized
gates; TASK-106/108 incomplete history and TASK-107 source closure are unchanged.

## 2026-10-17 TASK-110 delivery and single-run scope authorized

[TASK-110](tasks/TASK-110-reader-runtime-run.md) follows accepted TASK-109 through
one local publish/install, one human-started750s Full Rebuild and independent
read-only frozen-evidence review, comparing against TASK-108. User confirmed the
consumer closed and approved the proposed operational task. Registered models
remain unchanged; each role inherits main-session reasoning at dispatch without
a separate override. Preserve current Writer/coverage/memory policies, old data
and release history. Human owns reopen, compilation confirmation and Start/Cancel.
Complete-index publication, command closure and <=600s are separate outcomes;
no source repair, duplicate run or Git publication is authorized.


### TASK-110 first admission stopped — 2026-10-17

TASK-110 is BLOCKED / PARTIAL: baseline admission found target ZT Unity PID44740 still active despite the current human closed confirmation. No publish/install/Observer/run occurred. Accepted362-input source and protected digests remain unchanged. Stable evidence: .codex-artifacts/task110-zt-20261017a/; read-only review is admitted for the stopped operational attempt only. User/Planner owns actual-close resolution and any new admission grant; no automatic retry.

Independent limited stopping/preservation review completed PASS, no findings:
13/13 frozen evidence files and362 source inputs matched. Task remains
BLOCKED / PARTIAL, delivery/full-index/performance NOT RUN. Both roles stopped;
fresh actual-close confirmation and next-attempt authorization remain with User.

## 2026-10-17 TASK-110 Attempt 2 authorized

User supplied fresh `已关闭，继续` confirmation, authorizing one new admission
and the unchanged local delivery / human-started750s run / read-only review chain.
Use new attempt/evidence identities, retain Attempt 1's stopped record, and apply
the same first-failure/ownership/protected-state boundaries without source repair.

## 2026-10-17 TASK-110 Attempt 2 blocked at status predicate

Attempt 2 confirmed zero target processes/claims/requests, stopped owner lease
and completed command, but rejected the historical idle status under the copied
wrapper's mandatory stopped predicate. No delivery/run occurred. Independent
limited stopping/preservation review PASS, no handling findings; task remains
BLOCKED / PARTIAL. Direct-source attribution distinguishes lease release from
final status publication; old idle alone neither proves a running service nor
establishes a product shutdown defect.

Planner recorded a concrete NOT AUTHORIZED correction in TASK-110: accept idle
only with completed command after all independent ownership guards, retaining
all later staging/identity/protection gates, without changing product or status.
A new attempt/correction decision returns to User; no automatic retry or repeated
unsupported request to close Unity. Frozen Attempts 1/2 remain immutable.

## 2026-10-17 TASK-110 bounded correction and Attempt 3 authorized

User explicitly agreed to the recorded task-local predicate correction and one
new Attempt 3. Only a fresh administrative script may accept completed idle
after all independent ownership guards; every later staging/protection gate stays.
Retain current human close confirmation, immutable prior attempts and accepted
source. Continue one local delivery / human750s run / read-only review chain,
with no automatic second correction, Attempt 4 or product source change.


### TASK-110 Attempt2 admission stopped — 2026-10-17

Attempt2 BLOCKED / PARTIAL: fresh target close is confirmed by zero target processes, claims/requests0 and stopped owner lease; unchanged admission predicate rejects old service_state=idle despite command_completion=completed. Original error and frozen362 source are retained under .codex-artifacts/task110-zt-20261017b/. No publish/install/run or policy repair occurred. User/Planner owns any admission-semantics/new-attempt decision. Stable read-only review admitted for stopping/preservation only.


### TASK-110 Attempt3 delivery passed; run deferred after prestart evidence failure — 2026-10-17

One online publish/install and installed ValidateOnly passed with source362 f0c11fe...; human reopen/clean compile and readiness passed. Supplemental Observer CIM regex uniqueness evidence failed before Start request; no product run occurred. Single Observer naturally exhausted its original no-claim bound, no rearm/termination. Stable BLOCKED/PARTIAL Result and terminal bindings frozen under .codex-artifacts/task110-zt-20261017c/. Independent read-only review admitted; any follow-on Observer/run requires User/Planner decision.

Independent Attempt 3 review passed delivery/stop bindings:35/35 evidence,
362 source inputs, Package143/Runtime244/installed244 matched. No product or
delivery repair finding. The additional CIM regex gate was not required;
existing owned launch/armed/live-session evidence was sufficient at that time.
Observer has since naturally ended, so runtime remains NOT RUN. Planner recorded
a NOT AUTHORIZED one-Observer/human750s continuation reusing installed release c,
with no republish/reinstall or extra identity gate; User decides that bounded
exception to the original no-rearm boundary.

## 2026-10-17 TASK-110 one-Observer/run continuation authorized

User agreed to Attempt 4's exact bounded continuation: reuse accepted installed
release c, one current readiness check, one original Observer with owned launch/
armed/same-live-session evidence and one human-started750s run. No republish,
reinstall or extra identity gate. Keep all prior frozen attempts and first-failure
stop conditions; independent read-only review follows stable terminal handoff.


### TASK-110 Attempt4 bounded diagnostic completed — 2026-10-17

Reuse release c; one current readiness/Observer and human750s command completed automatic stop_budget_expired with ack/closure, Worker exit and empty staging. Functional diagnostic PASS / evidence WARNING; full index INCOMPLETE/NOT PUBLISHED and <=600s NOT MET. Processed74253/133989 versus TASK10870427; different partial bytes/workload prohibit exact speedup claims. Source362 unchanged. Frozen Attempt4 evidence .codex-artifacts/task110-zt-20261017d/; sole Coder stopped, independent read-only review admitted. No automatic rerun or optimization.

Independent Attempt4 review confirms diagnostic lifecycle PASS, incomplete index
and <=600s NOT MET, but evidence PARTIAL for one P2 archive collision: later
administrative terminal-handoff report overwrote the captured raw product handoff.
The59-file freeze is intact as frozen but cannot by itself re-prove the original
handoff-byte binding. Sampled data and all other terminal bindings support the
run. Planner located the exact5179-byte original at its recorded administrative
path, matching the expected SHA-256. A byte-preserving separate supplement and
finding-only recheck are proposed for User decision; no freeze rewrite or product
rerun. Coder/Verifier stopped; no automatic repair or new operational work.

## 2026-10-17 TASK-110 original-byte supplement authorized

User agreed to a separate raw handoff supplement and original-finding-only
independent recheck. Preserve all59 frozen Attempt4 files and the prior PARTIAL
review; copy only the existing expected-hash original to a separate root with
provenance/inventory. No product/test/SDK/delivery/run action or expanded audit.
Diagnostic PASS and incomplete index / <=600s NOT MET remain separate outcomes.

## 2026-10-17 TASK-110 diagnostic review and supplement closed

Authorized raw-original supplement completed; independent finding-only recheck
PASS, original P2 CLOSED. Four supplementary files and original59-file freeze
match their independent inventories. Original handoff byte/hash linkage is restored
without rewriting the freeze or historical PARTIAL review. Combined diagnostic
evidence WARNING retains existing memory sampling limitations; no repair/review
item remains and both roles stopped.

Delivery and one750s diagnostic lifecycle PASS; full index CANCELLED / NOT
PUBLISHED / INCOMPLETE, <=600s NOT MET. TASK-110 remains DOING for User/Planner
product/performance disposition only. Comparison is workload-limited: processed
74253 versus70427, preparation158.429976 versus157.058752s, Provider467.035357
versus455.431846s and Writer79.721855 versus87.367493s. No precise total speedup
or linear completion estimate; no automatic rerun, extension or optimization.

## 2026-10-17 TASK-111 preparation attribution proposal prepared

[TASK-111](tasks/TASK-111-preparation-attribution.md) is TODO, pending execution
authorization. It proposes generated attribution through the real
`EnumerateFromInventory` and persisted Manifest/readback chain, separately
accounting for initial Inventory capture. TASK-109's `ObservePath` experiment
retains its original narrower scope and accepted Result.

Meta-specific decoder buffering is the only conditional production optimization;
required temporal observations, shared reader buffers, Provider and Writer remain
outside the change boundary. A complete evidence-supported decision to reject
the optimization can close this attribution task. No source implementation,
SDK/tests, agent starts, delivery or real-project operation is authorized by this
planning receipt. Roles inherit main-session reasoning when later dispatched.
TASK-110's incomplete full-index/performance disposition remains separate.

## 2026-10-17 TASK-111 source/generated execution authorized

User explicitly granted "同意授权" for TASK-111's serial Coder, bounded
development/self-checks and subsequent stable-result read-only Verifier chain.
Roles inherit main-session reasoning at dispatch. The task is DOING; source
attribution and conditional meta buffering remain within the frozen card's
scope. No delivery, Unity or real-project run is included.

## 2026-10-17 TASK-111 frozen source/generated review completed

TASK-111's actual Inventory-to-persisted-Manifest attribution and independent
read-only review completed. Both build graphs have zero warnings/errors;
primary 18/18 with all100 samples, existing observation cases12/12 and adjacent
9/9 passed. Independent review confirmed363 current source inputs and retained
baseline/final bindings; no actionable finding or BLOCKER. Both roles stopped.

Meta-specific4KiB decoding removes184320 cumulative allocated bytes per simple/
external parse. Elapsed non-degradation remains INCONCLUSIVE: unknown-meta
production median30.550 to40.229ms, with unchanged explicit64KiB control also
moving31.072 to38.496ms. All samples remain; no frozen retry or total-speedup
claim. Task remains DOING / INCONCLUSIVE / PARTIAL for User/Planner disposition;
the4KiB candidate remains in source without performance acceptance. No automatic
repair/recheck, rollback, delivery or real-project operation follows this review.

## 2026-10-17 TASK-111 limited source/generated result accepted

User agreed ("嗯 同意") to retain the meta-specific4KiB implementation for its
verified allocation reduction and functional correctness, accepting the disclosed
elapsed uncertainty. TASK-111 is DONE for limited source/generated scope.
Original INCONCLUSIVE / PARTIAL reports and all samples remain immutable; elapsed
non-degradation and real-project performance are unproven/deferred, not upgraded
to PASS. No further microbenchmark is required solely to improve the verdict.
No delivery or new implementation starts from this disposition. Next discussion
examines remaining design/algorithm bottlenecks read-only.

## 2026-10-17 TASK-112 bounded ordinary routes authorized

User agreed to the structural direction and requested an independent static code
review after implementation. [TASK-112](tasks/TASK-112-ordinary-route-concurrency.md)
freezes one/two bounded ordinary v2 routes, coordinated Governor capacity,
single-owner result aggregation and joined failure/cancellation. Retain complete
Manifest, non-ordinary route barriers, single Writer and final publication checks.
One sole-writer Coder performs bounded source/generated work; a separate read-only
Verifier reviews the stable result and evidence. Both inherit main reasoning.
No deployment, real-project rebuild, Unity, private-resource read or performance
acceptance is included. TASK-110's incomplete index/<=600s status remains unchanged.

## 2026-10-17 TASK-112 stable source/generated chain completed

Sole Coder stopped after the frozen primary 34/34 and adjacent lifecycle16/16
plus ordinary single-stream9/9 passed; both real Harness/Production graph builds
reported zero warnings/errors. Both final wrappers bind365 source inputs to
`e5cfb81504e0754119ccff0080ae8ff20e793f7525aec130b14547b4d9822cda`.
Generated actual v2 overlap reaches two Parsers/content-stream reservations and
four YAML/meta Attempts, preserving canonical output and joined failure/cancel
behavior. Development consumed205.365s of600s, with original dev1/dev2 failures
retained. Coordinator Governor-creation plumbing was included as a directly
necessary same-policy integration clarification, without other Coordinator scope.
The independent read-only static review is admitted and pending; no performance,
real-project, delivery or release PASS follows from these generated observations.

## 2026-10-17 TASK-112 independent static review returned

Independent review confirms365 source/graph bindings and executed primary34/34
and adjacent16+9 successes. Core bounded scheduling, Attempt FIFO bound, joined
failure/cancellation and prior-generation behavior are supported. Two P2 FOLLOW-UP
findings remain: F1 prediction/execution mismatch lets non-default deferred routes
bypass the frozen non-ordinary drain boundary; F2 the existing single-route timer
loses concurrent tails and marks an interrupted interval incomplete.

Functional FAIL is limited to F1's frozen boundary; Evidence WARNING and no
BLOCKER. TASK-112 awaits User repair/deferral/risk disposition; both roles stopped,
no automatic repair or rerun. Recommended narrow repair covers only F1/F2 and
immediate regression, preserving original Coder PASS evidence and this report.
Representative performance, complete index, <=600s and delivery remain unproven.

## 2026-10-17 TASK-112 F1/F2 narrow repair authorized

User explicitly instructed repair. Reuse TASK-112 with an appended authorization
and new immutable repair evidence: unify deferred eligibility for execution and
scheduling, and fix concurrent route timing interval semantics. Preserve original
reports and policy; no concurrency/Writer/Reader tuning or release operation.
One Coder and subsequent stable-result read-only finding-only Verifier inherit
main reasoning. Recheck stops at F1/F2 and direct regression, not a full re-audit.

## 2026-10-17 TASK-112 narrow repair stable, finding-only recheck admitted

Coder stopped after one frozen `task112-repair-final` chain: primary18 +
Governor12 + meta3 + ordinary9 =42 PASS, both real build graphs zero warnings/errors.
Repair source365 digest is
`5c822e469c18c272f1b3d9bfea057b3deb7d86b28ed9641daad435ab58c361da`.
F1 uses shared prediction/execution deferred policy; F2 preserves per-path timing
intervals with existing union semantics. Added pure policy matrix/drain and
deterministic clock observations; no physical large resources or performance run.
Original review and development failures remain immutable. Original Verifier is
admitted only for F1/F2, immediate regression and new source/evidence binding;
no SDK/test rerun, full re-audit, delivery or real-project operation.

## 2026-10-17 TASK-112 F1/F2 closed; source/generated task complete

Original independent Verifier's finding-only recheck closes F1 and F2 with
Functional PASS / Evidence COMPLETE for source/generated/static scope. Current365
input digest and new graph/artifact bindings independently match;42/42 results
and original evidence hashes remain intact. Shared deferred policy covers1080
logical combinations plus4 drain scenarios;6 deterministic timing cases preserve
union tails/completion truthfulness. No scheduling width, Governor, Writer,
Attempt or Reader behavior changed in the repair. Both roles stopped.
TASK-112 is DONE; no remaining original finding or automatic re-audit/repair.
Representative speedup, complete-index tail, <=600s, Unity/Runtime and delivery
remain unproven/deferred and require a separate stage decision.

## 2026-10-17 TASK-113 representative runtime proposal prepared

[TASK-113](tasks/TASK-113-bounded-route-runtime.md) proposes delivery of the accepted
365-input TASK-112 repair snapshot, exact closed ZT consumer installation, one
human-started750s run and stable-result independent review. It evaluates the
combined TASK-111/TASK-112 snapshot against frozen TASK-110, with workload and
parallel accumulated-time caveats. Existing telemetry only, no tuning/new source
or mandatory generated rerun. Raw product and administrative handoffs have separate
immutable names. Task is TODO pending explicit operational grant/current target
close; no publish/install/Observer/run or agent start has occurred.

## 2026-10-17 TASK-113 delivery and one diagnostic run authorized

User confirmed current ZT closure and explicitly authorized publish, installation,
one run and review. TASK-113 is DOING with one sole Coder, human-owned Unity
reopen/compile/Start/Cancel and a stable-result independent read-only Verifier.
Both roles inherit main reasoning. Keep one750s command, frozen source365 binding,
first-failure stop rules and protected state; no extra operation or test rerun.

## 2026-10-17 TASK-113 one750s diagnostic terminal, review admitted

Sole Coder stopped after one publish/verify/install/installed ValidateOnly and
one human-started750s command with the original live Observer. Release
`task113-zt-20261017a`, source365 unchanged at
`5c822e469c18c272f1b3d9bfea057b3deb7d86b28ed9641daad435ab58c361da`.
Budget cancellation closed safely:70572/133989, no publication, <=600s NOT MET;
ack/claim retirement, Worker exit and empty staging confirmed in declared evidence.
Frozen93-file evidence is under `.codex-artifacts/task113-zt-20261017a/` with
separate raw-product/admin handoffs. Sample16 retains a transient status gap;
actual Parser/Governor peak is unavailable. Coder reports diagnostic Functional
PASS / Evidence WARNING, pending independent read-only review now admitted.
CPU use increased but no overall speedup demonstrated; non-equivalent partial
work and overlapping cumulative timers prevent causal/linear extrapolation.
No further operation, tuning, SDK/test rerun or source repair is authorized.

## 2026-10-17 TASK-113 diagnostic review completed

Independent read-only review PASS for delivery binding and safely closed one-run
diagnostic; Evidence WARNING, no actionable finding/BLOCKER. All93 frozen files,
365 source inputs, release/installed inventories and terminal identity chain
independently match. Transient status sample gap, partial memory samples and
unavailable actual Parser/Governor peaks remain disclosed. Both roles stopped.
TASK-113 is DONE for its authorized delivery/diagnostic/review scope.
Full index remains INCOMPLETE/NOT PUBLISHED, <=600s NOT MET. Current70572 records
versus TASK11074253 show no established benefit; Worker cores1.039 ->1.852 support
overlap without proving speedup. Non-equivalent partial workloads and overlapping
cumulative timers prohibit exact regression/isolated causal or linear forecasts.
Next discuss increased CPU without throughput benefit; no automatic tuning/rerun.

## 2026-10-17 TASK-114 Provider scaling diagnostic prepared

[TASK-114](tasks/TASK-114-provider-scaling-diagnostic.md) records the agreed
two-by-two attribution design: isolated production Provider versus full generated
v2 pipeline, each at width1/2 on one frozen corpus/build. It proposes bounded
process CPU/allocation/GC and overlap observations, semantic equality, fixed
rounds and an honest INCONCLUSIVE stop. Existing small concurrency fixtures are
reusable infrastructure, not representative performance evidence. Task is TODO;
the discussion excluded code changes/runs, so this preparation starts no agent,
SDK, experiment, target operation or production optimization. Execution scope is
ready for User/Planner review; ZT/private-input and release gates remain separate.

## 2026-10-17 TASK-114 generated diagnostic execution authorized

User said "继续" after the prepared TASK-114 handoff. One sole Coder is admitted
for the frozen implementation/generated-input matrix and bounded checks, followed
by a stable-result independent read-only Verifier. Main model/reasoning inheritance
has no separate override. Preserve fixed corpus/order, equal-work semantics,
timing/metric limits and honest INCONCLUSIVE stops. No real input, ZT, Unity,
release/install or production optimization is authorized.

## 2026-10-17 TASK-114 stable generated diagnostic, review admitted

Coder stopped with source366 binding
`b0e3e6215d6770d544fd4c2a0adb992154a481ff66e8315a4135dc1777cc0a32`,
135-file raw evidence inventory and one final12-observation/24-pass matrix.
Coder reports Functional PASS / Evidence WARNING / attribution INCONCLUSIVE:
YAML semantics match across32 pairs/73760 Facts, F adds32 meta Facts and64
completed Attempts, actual width1/2 and joined cleanup agree; adjacent42/42 and
both build graphs pass. Combined development/final checks387.309s stayed below
600s. Fixed P timings are under1s and P/F paired directions disagree; no accepted
speedup or Provider/Writer causal attribution. Independent read-only review is
admitted on the stable card/build/evidence; no further matrix, tuning or operation.

## 2026-10-17 TASK-114 independent review completed

Independent read-only review confirms Functional PASS / Evidence WARNING /
performance attribution INCONCLUSIVE, no actionable finding or BLOCKER. Source366,
135 raw file bindings, fixed workload/semantic equality, actual width1/2, child
ownership/joining, Harness isolation and declared42/42 adjacent evidence match.
Both roles stopped; TASK-114 is DONE for its generated-diagnostic scope.
P medians0.618925s/0.575211s and F7.536290s/7.515060s do not pass fixed
duration/direction/noise rules. Generated workload, receiver cost and F completion
tail limit TASK-113 attribution; neither Provider scaling nor Writer masking/GC
cause is proved. Built output/databases were cleaned; review relies on archived
build/observation evidence. Keep existing bounded parallel capability and stop this
matrix. Next User/Planner discusses the evidence gap; no automatic larger corpus,
representative access, optimization, real run or release follows.

## 2026-10-18 TASK-115 Provider cost attribution authorized

[TASK-115](tasks/TASK-115-provider-cost-attribution.md) records User's approved
next diagnostic: the unchanged TASK-114 generated corpus,16 measured traversals
per child, six untraced width1/2 observations and two separate managed-stack/GC
allocation traces. Official EventPipe/dotnet-trace screening permits an isolated
pinned task-local capability check; no global tool install, WPR or production
dependency. Managed thread samples are not exact CPU samples. Sampling windows,
receiver costs, semantic equality, owned-process cleanup and600s cumulative
SDK/check budget are frozen. One sole Coder then a stable-result read-only
Verifier inherit main model/reasoning with no override. Tool capability failure,
short/noisy data or missing attribution may stop honestly; no replacement final
matrix, production optimization, private input, Unity or operational run follows.

## 2026-10-18 TASK-115 capability stop and limited review

TASK-115 remains BLOCKED/PARTIAL before its frozen6+2 observations. Isolated
collector installation succeeded after preserving an initial source-mapping
wiring error. One owned allocation/hash capability target produced a retained
1,980,814-byte trace. A narrow writer-lifetime repair decoded that same input,
then failed useful coverage: recognized managed samples0, allocation ticks15164
with stacks, whole-trace EventsLost699. Cumulative command time21.6236343s.
Independent limited read-only review confirms368 source/182 evidence bindings,
protected-state/ownership boundaries and the correct stop, but finds F1/P1:
reader matches `ThreadSample` while bound TraceEvent metadata names the event
`Thread/Sample` (SampleProfiler event0). Zero recognized samples therefore does
not prove missing raw samples or unsupported tools. One task-local finding,
no release BLOCKER. Both roles stopped. User decides the narrow filter repair
and same-trace fresh-output reanalysis; no recollection, full matrix, production
optimization or representative acceptance has occurred.

## 2026-10-18 TASK-115 F1 repair and conditional continuation authorized

After alignment, User approved correcting the SampleProfiler event filter and
one fresh-output analysis of the same retained trace. No capability recollection
or budget reset:21.6236343s already used of600s. Upon useful marker-bound stack/
allocation coverage, the original fixed six untraced/two traced diagnostic may
continue. F1 recheck stays narrow; new Harness work retains the original review
criteria. Event loss and managed-sampling limits remain explicit, with no
production optimization, private input or operational acceptance implied.

## 2026-10-18 TASK-115 frozen diagnostic partial result reviewed

F1 repaired; same capability trace now recognizes545/545 stack samples. One
frozen6baseline+2traced target sequence completed4352 resource results on the
unchanged generated corpus; Harness/Production graphs0warnings/errors. Final
stopped on width2 trace-window marker validation, no retry/redecode, adjacent
NOT_RUN. Shared command time176.8424318s. Retained six baseline windows show
9.6116293/8.3035005s medians (13.6099% descriptive wall reduction), higher CPU/GC
pause and essentially unchanged allocated bytes. Observer copy I/O, generated
workload, incomplete width2 profile/loss/unresolved frames limit attribution;
no representative speedup or causal bottleneck is accepted.

Independent read-only review verifies369 source/333 evidence bindings and F1
closure, supports BLOCKED/PARTIAL, and returns one F2/P1 safety BLOCKER before
further execution: rejected PID/start-time identity can still reach target
termination in cleanup. No actual external-process termination is evidenced.
Both roles stopped. User decides narrow ownership-transfer repair and branch
checks; no performance rerun is needed for F2 repair, and current raw evidence
remains preserved. Width2 evidence recovery is a separate scope decision.

## 2026-10-18 TASK-115 narrow F2 repair authorized

User approved fixing rejected-target handle ownership and focused identity/
cleanup branch checks only. Same sole Coder then original Verifier rechecks F2
and direct regressions without broad audit. Original600s allowance continues
from176.8424318s; no performance matrix, trace processing/recollection or old
failed-result relabeling. Width2 marker gap and original adjacent NOT_RUN remain
separate, preserved evidence limitations.

## 2026-10-18 TASK-115 F2 closed; diagnostic remains partial

User-approved ownership repair now validates PID/start identity before assigning
cleanup authority. Rejected/unreadable candidates are disposed without wait/kill
authority. Focused safe fake-handle checks pass9/9; Harness/Production graphs build
with0warnings/errors. Original independent Verifier closes F2 and immediate
cleanup regression with PASS/COMPLETE and no new finding; both roles stopped.
The370-source/222-evidence repair snapshot and wrapper bindings match. Wrapper
succeeded, workspace removed, persistent environment unchanged. Cumulative command
allowance consumed219.3396261s of600s; no further execution follows from the balance.

Original diagnostic remains BLOCKED/PARTIAL, width2 trace-window gap unresolved,
original42-case adjacent NOT_RUN and performance attribution INCONCLUSIVE.
No performance matrix or trace processing was repeated. User/Planner next discusses
the preserved evidence and strategic direction; any evidence recovery is separate.

## 2026-10-18 TASK-115 retained ETLX marker inspection authorized

User approved supplemental width2 marker-only inspection after source/log review
could not distinguish count/order/start-Stopwatch-tick assertion branches. Read
the existing ETLX directly using retained dependencies, preserve all original
inputs and predicates, and report bounded marker facts to a new ignored root.
No raw-trace conversion, collection, performance matrix or profile-cost analysis.
Same sole Coder then original stable-result read-only Verifier inherit main
model/reasoning. Original600s allowance continues from219.3396261s without reset;
old ledgers/receipts remain unchanged. Missing markers or inspection failure stop
this scope honestly; original diagnostic BLOCKED/PARTIAL remains historical.

## 2026-10-18 TASK-115 marker failure located; supplemental review complete

One direct retained width2 ETLX inspection found Start=1, End=0. The sole provider
event survives original PID filtering and matches nonce/PID/start Stopwatch ticks;
the exact failed predicate is `ends.Count != 1`. No End means order/end ticks
cannot be checked. Cause and raw-nettrace marker presence remain unknown; no
loss/conversion/concurrency cause or accepted width2 profile is inferred.

Original independent Verifier accepts this supplemental diagnosis PASS/COMPLETE,
no new finding. Input/protected/inventory hashes match; old evidence/ledger and
historical card prefix preserved. One PowerShell scan, zero SDK/build/conversion
or collection;3.4020611s command, cumulative222.7416872/600s. Both roles stopped.
Original matrix BLOCKED/PARTIAL,42-case NOT_RUN and attribution INCONCLUSIVE stay
unchanged. Return to strategic assessment; no automatic further marker recovery,
performance run or production optimization.

## 2026-10-18 TASK-116 bounded Provider sizing evaluation

[TASK-116](tasks/TASK-116-provider-fact-sizing.md) freezes the next agreed tactical
evaluation serving lower per-resource allocation before wider concurrency.
Compare current Provider Fact byte-array length against the same codec writing
to a Builder-local reusable counting receiver. Keep production integration
conditional on exact semantics, material allocation saving and adequate elapsed
evidence; rejection/INCONCLUSIVE is a valid stopped evaluation. Preserve distinct
Provider/Aggregator formats, immutable byte proofs and historical evidence.
One sole Coder then stable-result read-only Verifier inherit main settings; new
bounded task ledger, no TASK-115 reset, representative run, trace recovery or
delivery. No extension to parsing algorithms, Bridge/Writer or concurrency.

## 2026-10-18 TASK-116 evaluation complete; production sizing unchanged

Same-codec counting receiver candidate passes exactness/recovery/isolation and
10 direct lifecycle/BridgeWriter cases; both graphs build0warnings/errors.
One frozen18-cell comparison shows net sizing allocation reductions61.0% ordinary,
64.6% escaped and96.5% long. Every cell is shorter than0.25s and noise exceeds the
frozen limit; elapsed/retention is INCONCLUSIVE, retain=false. Escaped median is
descriptively20.5% slower, without adequate regression/non-regression evidence.

Original independent Verifier returns no finding and confirms372-source/30-evidence
bindings and unchanged old TASK-115 records. Correctness PASS / Evidence WARNING;
bounded evaluation DONE, candidate Harness-only, no Accept or production change.
New-task commands42.1225015s include original setup failure, environment preserved.
Both roles stopped; local allocation savings do not establish Provider/FullRebuild
CPU/GC/wall benefit. User/Planner reassesses priority; no automatic rerun,
Aggregator extension or delivery follows.

## 2026-10-18 Provider temporary-object design sequence aligned

User aligned two complementary routes: first reduce independent temporary
representations, then reuse remaining container work state within each parse
session on top of that representation. Route1 considers ScalarCapture,
StructuredReferenceOccurrence and ReferenceNormalizationResult while preserving
their responsibilities and exact outputs. Route2 follows only after Route1's
layout/ownership/lifetimes are stable; account for reset, reference clearing and
retained capacity. Do not introduce a shared cross-resource pool at this stage.

Begin Route1 design alignment only. Current authorization covers this brief
documentation update and read-only discussion, not source implementation,
measurements or agent dispatch. Check copying and Frame growth alongside removed
allocations; preserve syntax validation, coordinates, diagnostics and immutable
Fact/batch ownership. Distinguish local allocation evidence from end-to-end gains.

### Route1 design and verification alignment

- Replace per-member ScalarCapture wrappers with three raw text slots and one
  selected coordinate pair in MappingFrame. GUID value coordinates take priority
  over fileID value coordinates regardless of field order or normalized GUID
  validity; type does not select coordinates. Preserve Mapping-start fallback.
  ReferenceKeys marks keys before values arrive and cannot stand in for captured
  value presence. Preserve scalar retention counters and mapping-close callback,
  pop and path-restoration order, including failure behavior.
- Keep the named consumer/normalizer boundary. Consider a readonly value
  StructuredReferenceOccurrence passed by readonly reference through normalization
  and diagnostics, and a small readonly value ReferenceNormalizationResult.
  Explicitly handle default-value validity and retain empty-result rejection;
  preserve fileID/type/GUID validation order and independent immutable outputs.
- Existing YamlEventPathsContractTests Dense covers all six member orders with
  exact GUID coordinates; Diagnostics covers raw payloads and zero/null/local
  positions; Coordinates covers multi-document transforms. Existing failure and
  ordinary single-stream cases cover provisional cleanup and adjacent behavior.
  Reuse these semantic cases; add only uncovered default-state, coordinate or
  retained-output cases. This inventory is static coverage evidence, not a test
  execution or authority to rerun an existing timing/reduction suite wholesale.
- Evaluate net allocation against an unchanged equal-work baseline: additional
  MappingFrame storage affects ordinary mappings too, whereas eliminated scalar
  wrappers benefit captured members and occurrence/result wrappers benefit
  recognized references. Include ordinary/sparse/dense shapes, allocation and
  output equivalence; define the actual input/count/run/stop budget in the
  development task before measurement. A smaller wrapper count alone is not
  acceptance, and no CPU/GC/wall improvement is established by this design.
- Route2 container reuse remains subsequent work. This note completes design
  alignment only; production changes, SDK checks, measurement and agent dispatch
  have not started under it.

### TASK-117 prepared — Provider temporary state

`docs/tasks/TASK-117-provider-temporary-state.md` freezes the Route1 source slice,
ten focused semantic groups, one nine-case adjacent suite and one eighteen-cell
ordinary/sparse/dense allocation comparison against captured task-start production
sources. Account for all MappingFrame growth and preserve exact output ownership.
No elapsed performance acceptance is inferred. Allocation tradeoffs return to
User/Planner; no automatic retuning, Route2 or delivery. Card TODO; execution and
serial inherited-reasoning Coder/Verifier dispatch await User authorization.

### 2026-10-19 TASK-117 stopped; stable evidence reviewed

User authorized the serial chain. Both graphs build0warnings/errors and ten
primary groups pass; all18 allocation cells are retained. Original Accept stops
at `temporary_state_environment_mismatch:runtime_options`: frozen Harness compares
indented versus compact JSON raw text. Nine adjacent cases remain NOT_RUN.
Independent read-only review confirms one P2 Harness evidence defect (F1), no new
production correctness finding/BLOCKER, exact two-file production delta and
matching source/build/raw/environment/preservation receipts. Functional
INCONCLUSIVE / Evidence PARTIAL; original attempt is not retroactively accepted.

Descriptive allocation medians: ordinary+2064B/parse(+0.3272%), sparse+80(+0.0124%),
dense-61424(-5.3065%). Mapping growth trades against removed wrappers; retention
needs User/Planner decision. Commands102.8556118/600seconds, roles stopped; no
automatic use of remaining budget, repair, rerun, Route2, release or installation.
Next proposed action is a separately authorized narrow F1 structural-comparison
repair and new frozen attempt, preserving all original failed evidence.

### 2026-10-19 TASK-117 Attempt2 complete; F1 closed, retention pending

Authorized F1-only repair uses structural JSON comparison with all identity gates
retained. Twelve direct checks, ten primary groups, nine adjacent cases and18
comparable allocation cells PASS; both real graphs zero warnings/errors. Independent
repair review closes F1 with no new finding and stops. Functional PASS / Evidence
COMPLETE with allocation WARNING. Original failed attempt and1207 files preserved;
production/corpus unchanged during repair. One pre-sampling staging-license build
failure was retained and corrected within original wiring allowance. Total task
commands233.770637/600seconds; environment unchanged/restored.

Formal medians reproduce ordinary+2064B/parse(+0.3272%), sparse+80(+0.0124%),
dense-61424(-5.3065%). User/Planner retention decision remains pending; functional
completion is not acceptance of the tradeoff or overall CPU/GC/wall improvement.
Both roles stopped; no automatic Route2, rerun, release or installation.

### 2026-10-19 Route2 Consumer lifecycle design aligned

User agrees to Consumer-owned, type-specific Mapping/Sequence reuse within one
Provider execution, including its successive documents. Keep the existing active
stack; obtain an idle frame or create when none is available. No cross-resource
pool, syntax-parser state reuse or immutable output pooling in this slice.

Normal Mapping exit preserves analyze/output -> scalar accounting -> active pop
-> parent-path restoration, then clears references and returns the frame. Clear
raw scalar text, pending key and relation-field references; reset flags, scalar
count and sequence index. Initialize new parent path, root status and coordinates
on acquisition. Consumer cumulative counters/peaks retain their existing meaning.
Sequence return likewise follows its existing pop/path-restoration work. No work
state escapes through immutable Facts/Evidence/Diagnostics/batches.

Failure/cancellation retains existing propagation and ends that execution's
Consumer lifetime. Do not force active-frame return in finally, mask initiating
errors or resume a failed parse. Reuse storage grows on demand and lasts only for
the execution; include free-collection overhead and deepest-input retention in
the cost assessment, rather than claiming fixed memory or zero allocations.

Future bounded verification should cover repeated siblings, alternating container
types, nesting, cross-document reset, stable emitted outputs and original failure/
callback/cancellation behavior. Include tiny-input overhead and net ordinary/
sparse/dense allocation costs. Use the current Route1 candidate as the incremental
baseline; keep historical TASK-117 evidence and its retention-pending status.
Combined Route1/Route2 acceptance requires its own evidence and explicit decision;
this design agreement does not accept Route1's allocation tradeoff or authorize
implementation, SDK checks, measurements, agent dispatch or delivery.

### TASK-118 prepared — Consumer container reuse

`docs/tasks/TASK-118-provider-container-reuse.md` freezes the Consumer-only Route2
slice, twelve lifecycle/semantic groups, repaired metadata comparator checks and
one nine-case adjacent suite. One fixed24-cell tiny/ordinary/sparse/dense comparison
uses current Route1 as baseline and includes per-execution free-storage overhead.
600second command budget; no representative speedup or automatic combined-route
retention. Card TODO; serial inherited-reasoning Coder/Verifier execution awaits
User authorization. TASK-117 historical evidence and retention status stay intact.

### 2026-10-19 TASK-118 stopped; coverage and runner findings

Independent stopped-snapshot review confirms Functional BLOCKED / Evidence PARTIAL.
F1:P2 five new lifecycle groups lack identity/idle-clear/depth/callback assertions;
F2:P2 outer Accept wrapper mistakenly requires12 adjacent cases instead of9.
Baseline12cells/12comparator checks and zero-warning/error builds exist, but no
candidate/Accept/primary/adjacent result or allocation delta. Current Consumer
matches task-start Route1 bytes; prior history and protected state are preserved.

Execution gaps remain explicit: unguarded version probe without before/after
proof, failed-run deletion/transcript overwrite and ancillary freeze archived
only after baseline. Partial remaining receipts cannot repair original missing
evidence. Known commands66.1422344/600seconds. Both roles stopped, no new product
BLOCKER or optimization acceptance. Proposed F1/F2-only Harness/wiring repair,
prospective freeze and new same-scope baseline/candidate chain await User decision;
no automatic retry, budget reset or delivery.

### 2026-10-19 TASK-118 Attempt2 complete; Route2 functional PASS

F1 lifecycle coverage and F2 adjacent-count wiring were corrected under a new
freeze. Consumer-only candidate passed12 primary,12 comparator,9 adjacent and24
paired cells; both graphs zero warnings/errors. Independent review closes both
findings: Functional PASS / Evidence WARNING. Production delta is exactly
Consumer-owned Mapping/Sequence idle storage, complete reset/clear and return
ordering; failure propagation remains unchanged.

Allocation medians versus Route1: tiny+136B/parse(+1.0107%); ordinary, sparse and
dense each−24344B/parse (−3.8465%,−3.7594%,−2.2210%). No CPU/GC/wall or end-to-end
gain claim. Historical first-attempt evidence gaps remain permanent WARNING.
Route2 and combined retention, plus tiny-input cost, require User/Planner decision;
no automatic Route3, delivery, release or installation.

### TASK-119 stopped — combined Provider cost evaluation

`docs/tasks/TASK-119-provider-combined-cost.md` compares pre-Route1 versus current
Route1+Route2 at fixed width1, same Harness and exact two-file production delta.
Six fresh paired children each warm1/measure16 unchanged generated corpus passes;
process allocation/CPU/GC/wall metrics, fixed signal/noise rules and one nine-case
adjacent suite. No trace/width2/full pipeline or representative speedup claim.
User authorized the serial Coder and stable-result independent read-only review.
Execution stopped BLOCKED/PARTIAL before any final observation. Both isolated
Harness builds were reported with0warnings/errors; Production graphs, corpus
freeze/checks, six children and nine adjacent cases are NOT_RUN. No combined
allocation/CPU/GC/wall/retention conclusion is available.
Independent stopped-snapshot review confirms the intended two-file source delta,
matching baseline archives/candidate checkout, and all surviving snapshot hashes.
It returns F1/P1 raw SDK calls bypassing mandatory environment guards (development-
certificate installation notice; exact persistent changes unproven), F2/P1 missing
original execution ledgers/transcripts and unknown cumulative time (known lower
bound127.06seconds of600, no reset), and F3/P2 incomplete formal admission wiring
(Production selector/deadline/full binding). These do not establish production
functional damage. Both roles stopped; findings await User/Planner disposition,
with no automatic repair, SDK continuation, measurement or environment cleanup.
Authority: `.codex-artifacts/task119-development/terminal-stop-20261019/stable-snapshot.json`;
earlier `result.json` zero-time/preservation/final-cause claims are superseded.
TASK-117/118 retention and historical warnings remain separate.

TASK-119 bounded source/log analysis now proposes one task-specific entry reusing
existing guards/graph/ownership helpers: mandatory guarded SDK path, durable
pre-spawn command records and pre-cleanup evidence retention, one shared budget,
and complete dual-variant Harness/Production admission before fixed observations.
Source-only repair/static acceptance and any new operational attempt/budget are
separate proposed gates. No repair, SDK call, measurement, certificate operation
or automatic new allowance was executed by this analysis; User/Planner decides
the focused F1/F2/F3 repair scope recorded in the task card.

User then accepted the source-only repair. Parent implemented the dedicated entry,
guarded command receipts, retained task-owned trees, shared budget and full
dual-variant admission, with task-specific Harness readiness/ownership receipts.
PowerShell syntax/static checks and56 non-editable file hashes pass; Consumer/
Normalizer remain unchanged. Snapshot: .codex-artifacts/task119-source-repair-20261019a/.
Status IMPLEMENTED/STATIC_ONLY: no SDK/C# compilation/build/runtime/measurement,
environment/certificate probe or independent repair review. Original BLOCKED/
PARTIAL and historical evidence gaps remain; no new command budget is granted.

The existing TASK-119 Verifier subsequently completed the original-F1/F2/F3-only
source repair re-review: SOURCE_REPAIR_REVIEW_PASS, actionable findings0.
Guarded execution, retained command evidence/shared budget and full dual-variant
admission are statically addressed. Historical F1/F2 warnings and original
BLOCKED/PARTIAL remain; all executable build/check/measurement evidence is NOT_RUN.
Review: `.codex-artifacts/task119-source-repair-review-20261019a/review.md`.
The repair snapshot/archives remain immutable; this is a post-review status update.
Proposed next gate is a fresh `task119-attempt2-20261019a` with a separately
authorized600second total budget, first-failure stop and no retry/reset. It has
not been executed or granted by the source repair/review authorization.

User explicitly authorized the separate TASK-119 Attempt2 operational gate.
Parent ran `task119-attempt2-20261019a` once,347.460/600seconds, exit0, no retry.
Functional PASS / Evidence WARNING: four graphs zero warnings/errors, comparator12
and ownership9 checks, six fresh equal-work observations (7080960 measured Facts)
and candidate adjacent9/9 pass. Exact two-file delta preserved. Parent post-run
checks match171 raw,734 build and760 source records per variant,22 command pairs
and30 protected before/after records. Environment restored/unchanged as recorded;
certificate store NOT_INSPECTED. No independent operational review is claimed.
Allocation medians7755557240→7298073240bytes/16 traversals (-5.8988%), three paired
reductions consistent. CPU median+4.6914% and wall+1.3296% are both INCONCLUSIVE
under frozen sign/noise rules; no speedup/regression or causal GC claim.
Evidence: `.codex-artifacts/task119-attempts/task119-attempt2-20261019a/evidence/`;
analysis: `.codex-artifacts/task119-attempt2-20261019a-summary/`.
Historical warnings remain; candidate retention awaits User/Planner decision.
No rerun, expanded optimization, publication, installation or real-project index.


### TASK-126 diagnostic implementation — functional pass, review pending

`docs/tasks/TASK-126-inspection-cost-attribution.md`: one authorized 600-second
attempt completed in 60.690 seconds, no retry. Harness/Production graphs each
0 warnings/errors; fixed 64/4096 evidence rows × 16/256 ASCII FieldPath cases4/4,
focused8/8 and ordinary adjacent9/9 pass. S1/S2/S3 nested timing preserves
existing checks; evidence materialization + canonical evidence hash query and
TargetResolution commit are material generated costs. Evidence WARNING only:
generated workload, instrumentation/cold effects, no speedup or real-project claim.
Stable Coder result awaits independent read-only review; no optimization, Unity,
real-project run, release or installation.

### TASK-128 compact degradation projection — reviewed functional pass

`docs/tasks/TASK-128-summary-degradation-projection.md`: immutable owned compact
asset/attempt policy input now separates Worker degradation admission from detailed
snapshot consumption; fresh projection validates completeness without proof reuse.
Detailed materialization/hash and publisher trust boundaries remain unchanged.
One 600-second bounded attempt completed in 54.995 seconds: Harness/Production
0 warnings/errors, focused11/11 and named ordinary adjacent9/9 PASS. Functional
PASS / Evidence WARNING; generated correctness evidence only, no allocation or
speedup claim. Independent read-only review completed with zero findings; frozen
source/evidence identities, policy equivalence and build isolation confirmed.
Full detailed construction still precedes the projection; the next construction
slice requires a separate task. Unity, real project, delivery/installation and
release gates remain unrun.


### TASK-129 — Direct candidate summary (2026-10-19)

Implementation completed; one 600-second-budget attempt stopped after 45.201 s
at its first test failure. Harness/Production builds: 0 warnings/errors. New
primary: 7 PASS, 1 FAIL, 4 NOT_RUN; retained TASK-128 eleven primary and ordinary
nine adjacent NOT_RUN. The corrupted-v7 coverage fixture expected the wrong
exception type from the existing metadata precheck. No fix/retry was performed.
Functional FAIL / Evidence PARTIAL; User/Planner decides narrow fixture repair
and a fresh attempt. See [TASK-129](tasks/TASK-129-direct-candidate-summary.md).


TASK-129 attempt 2 (2026-10-19): authorized three-line coverage-negative-control
expectation repair only; production unchanged. Independent 600-second attempt
stopped after 46.802 s: both graph builds 0 warnings/errors, new 11/12 primary PASS,
TASK-128 11/11 primary PASS, ordinary 9/9 adjacent PASS. Final new primary failed
because its parent AsyncLocal observer cannot observe Workers launched in child
processes (`ordinary_summary_observations=0`). Functional FAIL / Evidence PARTIAL;
both failed attempts remain immutable. Next: User/Planner decides a Harness-only
cross-process branch-evidence repair and fresh attempt; no automatic retry.


TASK-129 attempt 3 (2026-10-19): Harness-only cross-process evidence repair passed
its complete bounded attempt in 48.705 s. Harness/Production builds 0 warnings or
errors; new primary 12/12, TASK-128 primary 11/11, ordinary adjacent 9/9. The
actual child Worker terminal result proved summary mode, absent detailed Inspect,
summary stage, no detailed materialization, and canonical hash execution.
Functional PASS / Evidence WARNING; stable snapshot admits the independent
read-only Verifier. Attempts 1/2 remain immutable FAIL history.

### TASK-130 — Summary critical-path reassessment (functional pass, evidence warning)

The authorized 600-second diagnostic attempt completed in 43.805 seconds with
Harness/Production builds at 0 warnings and 0 errors. Two fixed generated SQLite
cases (64 and 4096 evidence rows) preserved Summary/Detailed scalar,
degradation and canonical-hash equivalence, and confirmed that Summary omits
detailed collection materialization while Publisher fresh Inspect boundaries
remain. At 4096 rows, detailed collection materialization was 19,358
microseconds versus 84 microseconds for compact projection, while canonical hash
was 38,738 versus 41,532 microseconds; timings are inclusive nested intervals
and are not added into a wall-time claim. The evidence supports moving strategic
attention toward canonical hash and remaining validation/Publisher work, but is
generated and non-representative: no end-to-end speedup, allocation reduction,
Unity/ZT, real Full Rebuild, device or release conclusion is admitted. See
[TASK-130](tasks/TASK-130-summary-critical-path-reassessment.md).

TASK-130 attempt2 (2026-10-19) repaired the same-file evidence boundary under a
separate 600-second authorization without changing production code. Each of the
64-row and 4096-row cases now generates one SQLite path, and file size/SHA-256
match before and after Detailed/Summary reads. Attempt2 completed in 39.445
seconds, with both graphs at 0 warnings/errors and all 7 checks passing. At
4096 rows, Detailed materialization was 25,647 microseconds versus 97 for
Summary projection; canonical hash was 51,249 versus 35,088 microseconds.
These remain generated inclusive timings and do not establish representative
speedup or allocation reduction. Attempt1 evidence remains immutable.

### TASK-131 — Hash, validation and Publisher attribution (functional pass, evidence warning)

The first bounded attempt stopped on a Harness stage-name assertion after clean
Harness/Production builds; its failure evidence remains immutable. A separately
authorized narrow Harness repair and attempt2 completed in 39.458 seconds with
both graphs at 0 warnings/errors and 5/5 attribution checks passing across the
same fixed generated SQLite cases (64 and 4096 evidence rows). Validation,
canonical-hash query/stage timings and Publisher fresh Inspect boundaries for
candidate, copy, staging, final and old-active were observed, along with separate
query-entry scalar validation, while
Detailed/Summary logical-hash equivalence remained intact. At 4096 rows,
validation Inspect was 57,103 microseconds, Detailed hash 46,615 and Summary
hash 43,010; query-entry total in the replacement observation was 4,275
microseconds, with database validation 1,536 microseconds. These are inclusive
nested generated-fixture timings and support
strategic attribution only; they are not speedup, allocation, representative
SQL CPU, Unity/ZT, Full Rebuild, device or release evidence. Independent read-only
review completed on 2026-10-20 with no BLOCKER/P1/P2. Reference-evidence traversal
accounts for approximately 99% of the 4096-row hash intervals, supporting a next
responsibility analysis of execution/sort/read/conversion/append. Publisher
observations cover only the 64-row candidate. Missing independent stable manifest
and removed build binaries remain provenance warnings; source/build/log identities
were verified without rerunning. No production optimization is authorized. See
[TASK-131](tasks/TASK-131-hash-validation-publisher-attribution.md).

### TASK-132 — Full Rebuild tail observation (failed provider parse)

One authorized release/install/readiness chain and one 1800-second human-started
Full Rebuild completed its lifecycle safely. Delivery/installation used the same
143-file Package and 244-file Runtime; source and protected state remained bound,
and the Observer/command/Worker closed without retry or external termination.
The Worker stopped after 1,705.654 seconds at 130,400/133,989 records with
`unity_yaml_duplicate_key` in `parsing_provider` for
`Assets/Samples/Cinemachine/2.10.4/Cinemachine Example Scenes/Shared/Materials/Trigger.mat`.
No candidate was published and the prior active generation was preserved. Full
Rebuild completion and the historical <=600-second goal remain unmet; this is a
real-project failure attribution, not a performance or speedup result. See
[TASK-132](tasks/TASK-132-full-rebuild-tail-observation.md).

### TASK-146 — Bounded Manifest preparation concurrency (source/generated complete)

After TASK-145 measured approximately299s before first route dispatch, this slice
keeps the complete Inventory/validated Manifest barrier and overlaps at most two
resource preparations, with low-limit serial fallback and ordered, bounded result
acceptance. Identity observations, policy exclusions, a single Writer and final
publication gates remain. Diagnostics distinguish worker cumulative work from
wall time and sorter overlap.

The original attempt stopped after missing pre-edit evidence and an unisolated
build; it remains invalid as acceptance evidence. Separately authorized Attempt2
restored the exact accepted scanner, saved a genuine baseline and completed guarded
isolated generated validation. Independent read-only review on2026-10-22 returned
Functional PASS / Evidence WARNING,0 new findings and0 BLOCKER: primary18/18,
adjacent16/16 plus9/9, Harness/Production graphs zero warnings/errors,393 source
inputs and484 evidence files bound,638 prior generated files unchanged. Historical
failures remain preserved. No ZT installation, Unity or real Full Rebuild was run;
representative benefit, full publication and <=600s remain unverified. See
[TASK-146](tasks/TASK-146-manifest-prepare-concurrency.md).

### TASK-148 — Unity YAML Parser responsibility separation (source/generated complete)

[TASK-148](tasks/TASK-148-yaml-parser-separation.md) separates Unity validation,
contextual semantic policy, reference projection and diagnostic output, with
explicit invocation purpose and subtree ValidateOnly policy. Ordinary/V4 share
one core; current duplicate-key semantics, Meta, Reader, scheduling and publication
rules remain. One frozen91118ms acceptance passed8/8 +14/14 +9/9; four
Harness/Production builds have zero warnings/errors. Independent read-only review
returned Functional PASS / Evidence WARNING,0 findings,0 BLOCKER. Source digest
662be51bf449e8fff68785af8673f2d7df5bd71f9a3ef14055cd14f4b4543c12.
Generated133 validation events with24 reference handoffs and109 suppressed events
demonstrate removed work, not representative speedup/allocation reduction. No
Unity, delivery/install or real Full Rebuild; complete <=600s remains unverified.

### TASK-149 — Parser runtime observation (budget-cancelled; partial evidence reviewed)

[TASK-149](tasks/TASK-149-parser-runtime-observation.md) packages the reviewed
TASK-148 source and adapts the final TASK-147 Attempt2 operational chain. One
workspace Publish passed in97.303/600s; one frozen generated control chain passed
10/10 in29.735/300s, with no retry. Independent read-only review returned preparation
Functional PASS / Evidence WARNING,0 findings,0 BLOCKER. Accepted396-input source,
143 Package/244 Runtime files, main DLL,46 scripts and471 evidence entries match.
The separately authorized single installation chain stopped in baseline after
4.509s, before installer/ValidateOnly: current staging baseline initialization was
missing. Independent local review matched485 failure entries and471 preparation
entries, returned one P1 BLOCKER F1 and corrected the earlier admission conclusion.
The authorized Attempt2 repair statically completes initialization/receipt wiring,
but its only frozen control stopped at3.461s in the first fixture. Independent
local review confirms a39-byte CRLF marker against the unchanged38-byte gate and
lost inner exception; remaining controls NOT RUN, F1 still OPEN. Both failed
attempts remain frozen. Authorized Attempt3 fixes both fixture issues but stops
after3.734s at immediate metadata comparison. Original error is now durable;
second comparison metadata/actual JSON are absent, so actual drift versus
representation remains inconclusive. Independent local review keeps F1 OPEN;
Authorized single-complete comparison diagnostic ran4.347s and did not reproduce:
all captured JSON equal, no field/order differences. Independent review confirms
this narrow result but wrapper removal/pre-created fixture/observation I/O prevent
old-failure attribution. Authorized original-wrapper/runtime single-complete
diagnostic then reproduced rejection in4.856s. Independent review confirms exactly
two directory last_write_utc changes (candidate/manifest), all other values equal
and no order difference. Direct cause established for this run; filesystem
mechanism and historical missing input remain unknown. Authorized Attempt4
fixes/checks generated directory timestamps after all fixture writes. One15.199s
/300s chain passes8/8+4/4+16/16 including explicit timestamp-drift refusal; real
gate unchanged. Independent F1-only review closes F1 for preparation: Functional
PASS generated-only, no remaining finding/blocker. Original failures stay frozen.
Freshly authorized Attempt4 installation then passes7/7 in17.625s/600s with one
installed ValidateOnly exit0,244 Runtime entries and old inventory mismatch0.
Independent installation review PASS, no remaining scoped finding; F1 actual
installation path closes. Actual new baseline/environment/protection/caller
closure verified; old evidence retained, release reused without republish.
Authorized diagnostic launch, human compile-clean/Service-ready, one Readiness
and one human-started600s Rebuild completed. Worker599.290s/Service600.134s,
cancelled/stop_budget_expired, unpublished,61831/133989 records(46.15%),1184994facts.
Worker/observer exited; human normally closed Unity and launcher naturally closed.
Terminal capture passed but Integrity stopped on known pre-run ROADMAP baseline
administrative difference; raw PARTIAL preserved, Final-State NOT RUN, no rerun.
Independent review: bounded cancellation/output closure Functional PASS only,
Evidence WARNING, Performance NOT MET, no new scoped blocker.404-item failure
manifest frozen; outer capture stdout remains tool transcript only. Next read-only
partial-data analysis; no causal speedup or complete publication acceptance.

### TASK-151 — Unity YAML resource profiles (source/generated contract)

TASK-151 records the resource-family boundary needed before a low-reference-
density parser optimization. It classifies documents by reviewed extension plus
class/root into Default, MaterialHybrid, ValueDenseCandidate and GraphReference;
AnimationClip/class 74 is the first candidate. Six family fixtures plus selector
and failure controls passed 8/8, with independent Default/profile Facts,
coordinates, diagnostics, fingerprints and terminal semantics. Harness and
Production graphs built without warnings or errors. This is generated semantic
equivalence and plumbing evidence only: no automatic production activation,
real-resource timing, speedup or new Full Rebuild is claimed.
Formal guarded runs passed resource profiles 8/8 in 73.612s and adjacent parser
modes 8/8 in 54.213s; both bind the same 400-input source digest. Source/generated
self-check is complete; independent review is pending approval. Stable source,
documentation and evidence are retained under
`.codex-artifacts/task151-yaml-resource-profiles/stable-snapshot/` with the
separate `stable-result.json`. This is a post-edit review snapshot; no pre-edit
baseline or TASK-151-only Git diff is claimed.


### TASK-152 opt-in AnimationClip keyframe subtree policy — 2026-10-23

- Source/generated scope implements field-level ValidateOnly on four reviewed
  AnimationClip numeric keyframe families, with exact container/class/root
  guards and candidate-shape fail-closed rejection.
- Validator processing metadata is shared with the reference consumer; one
  traversal retains complete YAML validation and accepted-input diagnostics.
  Parent descriptors, PPtr curves, event parameters and other documents retain
  references. Default production callers and Material semantics remain unchanged.
- Primary `task152-animation-01`: 8/8, 76.231s; equal-input 2845 parser events
  and 2059 Scalars retained, normalization/consumer deliveries 2845 -> 29,
  candidate descendant deliveries 2560 -> 0. These are generated work counts,
  not representative performance or end-to-end speedup evidence.
- Adjacent `task152-parser-modes-01`: 8/8, 157.338s. Both runs used the same
  source digest; four isolated builds had zero warnings/errors. Stable result
  is recorded in `.codex-artifacts/task152-animation-subtree-policy/`; independent read-only
  Verifier follows the stable Coder result. No Unity, installation, real resource
  scan, Full Rebuild or automatic profile activation is authorized by this card.

### TASK-153 — 2026-10-23

Generated real-sample diagnostic controls 6/6 PASS; one bounded three-file
AnimationClip comparison completed 18 Provider calls with matching conformance.
Reference projection work fell sharply but measured timings are mixed; no
representative or Full Rebuild speedup is established. Strict first-metadata
deadline accounting Evidence WARNING and adjacent executed after real attempt are recorded in
TASK-153 stable report. Independent review pending; production stays inactive.

### Current route baseline and architecture research — 2026-10-24

The user froze the current optimization route and conclusions as a comparison
baseline before reopening foundational design. This dated disposition records
current direction without rewriting the historical task results above.

- [Baseline](analysis/full-rebuild-baseline-20261024.md) retains YamlDotNet,
  Material context semantics and the opt-in-only Animation policy. G0 research
  remains paused; no accepted G0 performance result exists.
- TASK-154/155 identify retained scanner/token/event allocation contexts but do
  not establish independent phase CPU costs or representative speedup. Later
  generated removed-work checks likewise do not establish Full Rebuild speedup.
- Complete representative publication within <=600s remains unaccepted. The
  discussed TASK-150 receipt is partial/budget-cancelled and unpublished.
- [Architecture directions](analysis/full-rebuild-architecture-directions-20261024.md)
  are discussion-only: responsibility/stage restructuring, verified artifact
  reuse, extraction contracts, scheduling and alternative data sources.
- [Checkpoint and board mapping](analysis/development-checkpoint-20261024.md)
  distinguishes current task-card identities from obsolete board placeholders.
  Next activity is read-only comparable-project research, not implementation,
  automatic continuation of micro-optimizations or another real run.


