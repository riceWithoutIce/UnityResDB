# UnityResDB 项目总体进度

> **当前状态与近期验收入口（2026-11-11）：[工程基线计划](ENGINEERING_PLAN.md)。**
> 该页汇总现有模块、版本限定证据、剩余依赖与里程碑；TASK-305 仅本地候选通过，
> 原 TASK-304 D 保持停止。下方原正文是 **2026-11-04 历史记录**，保留其原始结论，
> 不作为今天的当前状态或下一操作指令。

更新日期：2026-11-04。本页统一总体进度入口；阶段原始记录保留各自的源码、版本及
运行边界。总体整理本身不新增验收；后续执行的增量在下方单独记录。

[TASK-187](tasks/TASK-187-base-consumer-entry-20261103.md) 已按有界 Base 消费范围收口：
readiness 标签窄修复、静态编译及本地开发分发/安装完成，用户截图确认 Ready 与注册
有效。独立 stdio 协议客户端和目标工程 AI 注册工具分别完成五项检查，载荷与预期拒绝
均通过；发布库、输入、配置及原进程身份保持。UI 为用户操作报告加单时点截图，
不代表长期稳定性；freshness 维护仍未验收。

[TASK-188](tasks/TASK-188-execution-card-20261103.md) 已按冻结契约完成搜索、公共分页及一跳
出向/入向引用的开发实现与隔离验证。正式入口为 v3 分页协议和三个只读工具；v2
status/get_base 保持原契约，旧图入口继续拒绝。核心控制、transport 控制、MCP SDK/bridge
控制以及 Unity adapter/UI 静态与隔离控制均通过；该开发阶段未访问或修改真实工程。

[本地分发与现场执行卡](tasks/TASK-188-distribution-and-live-acceptance-20261103.md)已按有界范围收口：
package/runtime 内容校验和实际分发的生成 MCP 控制通过；消费者已升级，实际 stdio 协议
12调用及三项用户 Unity UI 检查通过，完整响应逐字段一致，17个保护文件、320个控制
文件和现场进程身份保持。目标工程新五工具真实注册 AI 验收另完成固定12调用，无重试；
前10项完整载荷及后2项精确拒绝通过，前后保护快照与冻结基线一致，保存证据的离线复核
通过。协议、用户 UI 与 AI 阶段各自保留证据，不合并为一次全量运行或性能验收。

[TASK-189 分片提案](tasks/TASK-189-formal-base-refresh-freshness-proposal-20261103.md)已获同意，
[A片](tasks/TASK-189-a-refresh-execution-card-20261103.md)完成10组隔离控制、17次实际普通
worker执行：修改/移动/删除、完整候选替换及空Base正确；失败保持旧代，旧reader与
换代cursor边界通过。使用既有产品能力，新增测试与接线，无产品修复或真实工程操作。
13个成功数据库另经离线开发自检。
[B片](tasks/TASK-189-b-observation-confirmation-contract-20261103.md)已完成观察身份、
发布后确认、崩溃窗口及freshness/v4契约设计；当前为文档收口，无产品修改或运行验收。
[C核心](tasks/TASK-189-c-maintenance-execution-card-20261103.md)已接观察epoch/心跳、
完整刷新fence、发布后应用确认、Service自动合并调度及五操作v4证明。生成控制通过：
18项观察、6项capture回归、5次实际普通worker/3代、25项查询控制；Sidecar五工具14次
生成SDK调用及65份Editor源静态编译另有对应证据。静态coverage保持not_observed，
fresh仅限Unity持久观察回调追平；v2/v3仍拒绝freshness。C核心当时没有启动完整Service
循环或真实Unity；后续普通host生成证据单列如下，仍无实际安装或真实现场维护验收。

[C2生成host](tasks/TASK-189-c2-generated-host-lifecycle-20261103.md)另完成单host完整正常
生命周期：1个普通Service、5个普通worker、4代、11次实际v4 pipe；暂停合并、失败旧代
保持/同head抑制与新callback恢复、新epoch显式基线及正常退出通过。生成producer模拟
Unity观察，156个导出文件和4库关联经离线开发自检；475个构建输入及10锁无漂移。
没有产品实现修复、真实Unity、重启/kill crash、安装或现场维护验收。

[D片分发与现场卡](tasks/TASK-189-d-distribution-live-maintenance-20261103.md)已冻结。
本地不可变开发候选的150个package文件/244个runtime清单项校验，以及实际候选14次
生成SDK/8次fake pipe控制通过，730个输入无漂移。D1–D4获授权后已完成22项备份及
真实安装；用户确认编译、Ready、Formal Base和五工具Validate正常。D2首次准入发现
启动producer到首心跳约10.53秒，超过5秒并锁存gap，现场按首异常停止；实际工具调用、
Index及新增worker均为0，探针未创建，17个保护文件/320个历史控制文件保持。只读
观察器另遇文件消失竞态停止，保留原始错误；不宣称持续观察完整或freshness维护通过。

用户同意后，[启动窄修复](tasks/TASK-189-d-startup-observation-repair-20261103.md)已完成：
starting期间保留回调、两个及时心跳后激活，运行期5秒gap拒绝保持。31项观察控制、
6项捕获回归、25项查询、5次普通worker/3代与65份Editor源静态编译通过；观察器9项
离线竞态控制通过。新本地候选内容与14次生成SDK/8次fake pipe控制通过；用户退出后
已完成22项备份及修复版安装，244个runtime清单项和备份独立核对通过，等待Unity重开。
首次现场STOP保留，尚未重新执行维护。退出取证曾达4096文件上限，仅当前快照确认
目标进程已退出；后续容量调整后10项离线控制通过，重试沿用既有D授权和预算。

随后新Unity启动准入通过，观察状态正常激活；协议第一调用因验收驱动向无参数status
误传require_fresh被拒，已停止且原保护文件保持，仍无Full/worker/探针。驱动已离线
修正并通过假stdio完整12调用及负控；[新尝试计划](tasks/TASK-189-d-protocol-plan-correction-20261103.md)
已获用户确认累计13次工具上限。新尝试第一阶段2调用通过后，用户提交的唯一显式Full
已发布新代并生成applied凭据；51项文件绑定检查与封存库原资源逐行对比通过。
两处取证读取异常导致观察中止，协议在后续调用前人为停止，launcher正常退出。
累计3/13调用，显式Full已用1/1；自动Full/UI/探针未用。freshness查询尚未执行，
不能报D2–D4通过。[停止与续跑边界](tasks/TASK-189-d-post-full-evidence-stop-20261103.md)
记录独立证据与仅剩10调用的新连接方案。用户授权后已启动该一次连接，第1次status
完整data匹配，freshness返回unavailable/observation_gap，按首异常停止；launcher正常
退出，累计4/13调用。停止后51项精确封存保持，观察器0采样缺口且正常停止，未新增
worker/UI/探针。源码显示applied确认不会清Service已有gap锁存，现有诊断未保存首次
触发原因；下一片建议先补首因诊断及隔离复现，不能认定freshness或维护验收通过。

随后获同意的[首因诊断片](tasks/TASK-189-d-observation-gap-diagnostics-20261104.md)已完成
Service 首次 gap 的阶段/路径/异常/时刻及已知身份留证；45项诊断检查和31项既有观察
回归通过，原五秒阈值、同epoch锁存与拒绝保持。独占锁、坏producer、缺失与采样延迟
分别复现，真实文件有界并发替换、诊断写失败和首次记录保护通过；五份诊断原文及结果
已按摘要导出。未安装或触碰真实现场，旧gap首因仍不可回溯，不能声明freshness恢复。
下一步先对齐诊断版安装及新的有界现场观察卡；本轮不延续原真实调用。

[E片诊断版执行卡](tasks/TASK-189-e-diagnostic-distribution-observation-card-20261104.md)的
本地准备已通过：150个package文件/244个runtime清单项和实际候选14次生成SDK/8次
fake-pipe控制通过，731个分发输入及1151个仓库基线文件在验证期间无漂移；诊断源码
与76项隔离控制一致，不访问真实消费者。建议后续现场
只做诊断版安装/新epoch、一次新增显式Full及最多四调用，先定位首次gap；不继续探针
或自动维护。新增Full、安装和重开范围待具体候选校验后确认，旧失败记录保持。

用户随后同意 E1–E3。正常退出核对后诊断版已完成28项备份和安装，17项保护、320项
历史控制及最近封存中216项不可变任务/发布库文件保持；原Base、输入、scope/profile
与注册未变。新观察器已在请求重开前启动，等待用户确认Ready及Validate；新Full和
新增真实工具调用仍为0，尚无E2/E3或freshness通过结论，旧4/13失败调用保持。

E片随后按首异常停止：原观察器在人工等待期间到期，后续观察器又因旧epoch基线
误判closing而STOP，工具修正版5项离线控制通过但未再现场运行。关闭后发现诊断版
已记录本次会话的首个Service心跳间隔超限分支，原文已封存；这与工具错误分别保留。
该证据尚不能区分Unity生产心跳迟到或Service采样迟到。17项保护/320项历史控制保持，
Unity/Service已退出，新增调用/Full仍0；先围绕首因分支分析，不以重启或放宽阈值收口。

随后用当前正式分发DLL隔离复现：生产者持续及时心跳时，Service读取中断也会锁存
同类超限；及时采样及生产者自身过期对照符合预期。现场未持久化producer gap的状态
证据与此机制相容，但缺失实际间隔历史，不能断定停顿来源。现有保守拒绝契约保持，
建议只补前后序号/采样/推进时序诊断，尚未实施；本次目标访问/调用/Full和产品编辑均0。

用户继续后，[F片心跳诊断](tasks/TASK-189-f-heartbeat-capture-diagnostics-20261104.md)已实现：
诊断v2区分两处心跳过期分支，记录前后序号/状态、采样/推进及锁等待耗时和Service
身份，跨epoch及本次未读producer不编造时序。88项诊断检查、31项原观察回归和正式
编译通过，五秒阈值及锁存/拒绝保持。仅隔离验证，未新分发/安装/真实重开或查询；
现场具体停顿来源及freshness仍未验收，旧失败证据不回填。

[G片分发与现场卡](tasks/TASK-189-g-heartbeat-diagnostic-distribution-20261104.md)已完成
新的本地诊断v2候选：首次在线还原因NuGet下载超时在600秒硬预算STOP，原证据保留；
新RunId使用既有42包本地源和原lock完成离线发布。150个package文件、244个runtime
清单项及实际候选14次生成SDK/8次fake-pipe控制通过；731个package输入/1153个仓库
基线在校验时保持。诊断源码绑定F片119项检查，正式Service包含v2 schema；Editor
package与旧诊断版完全相同。新现场提案明确最新关闭epoch、历史诊断保全、人工等待/
启动计时及独立attempt，沿用未消耗四调用/一次Full额度；安装/重开范围待确认。
当前未访问真实工程、安装或新调用；现场停顿来源及freshness仍未通过。

用户同意G卡后，真实安装前静默/保护及31项备份通过。runtime安装后开发wrapper漏算
正式安装器ownership文件而STOP；原失败保持，新只读verifier及六项本地控制确认
244项清单+manifest+ownership共246文件正确。沿用原安装授权以独立记录仅补完package
指针切换，没有重装/回退/删除或现场调用重试。17项保护、320项历史控制、216项不可变
及342项关闭封存按预期保持，原诊断保留，新baseline取最新closing epoch；安装完成。
即将开始新启动观察并由用户重开，仍无新增MCP/Full，freshness及具体停顿来源未通过。

G2随后捕获starting→observing及10秒启动观察通过，之后新v2诊断导致首异常STOP。
分支是心跳35→35未推进5105.9ms；Service距前次capture约239.6ms、当前capture约
1.16ms，因而本次不能套用Service长时间不采样的解释。Unity随后自行锁存gap；用户
不记得当时操作，具体主线程/前置检查/IO停顿位置仍未知。483份原文摘要与17项保护/
320历史/8安装pins/216不可变核对通过，旧诊断和原代保持；新增调用/Full/worker均0，
Unity保持开启，观察器已停止。收尾清单口径遗漏已另保留失败并按最新封存核实，无
真实额外worker；下片先补producer阶段时序诊断及完整启动前worker集合，不重试G2。

[H片producer诊断](tasks/TASK-189-h-producer-heartbeat-diagnostics-20261104.md)已实现并通过
隔离验证：固定阶段及前次/当前Tick上下文区分update/due Tick间隔、配置绑定早退、
Capture同步锁和journal读写，记录entry新建/复用及实际身份；同epoch异常首次落盘，
原五秒/启动/锁存/拒绝保持。95项producer检查、31项观察及88项Service诊断回归、
18项实际Heartbeat配fixture分支控制通过；66源Unity实际引用静态编译和正式配置
构建通过。初轮序列化缺陷及次轮测试假设失败保留，修复后新RunId通过；源码定向
发现已关闭，最终原文摘要和精确源码核对通过。主线程完全停顿仍无法即时留证，
这些隔离证据不证明现场停顿来源或freshness。未新分发/安装/访问消费者/调用或Full，
G的STOP保持，下一步先冻结新候选与有界现场卡。

[TASK-189 I producer诊断候选](tasks/TASK-189-i-producer-diagnostic-distribution-20261104.md)已完成
本地分发与离线工具准备：152个package文件、244个runtime清单项校验，无Harness；734项
包输入、1158项仓库基线无非授权漂移，H精确产品源码与候选一致。14次生成SDK/8次
fake-pipe通过；工具14组观察、9组发布/监督、7组完整worker集合、6组ownership及四调用
driver控制通过。原工具适配失败保留。真实baseline、当前身份pins和安装包装须获准后
静默生成，完整admission DB/进程核对本片未新跑大型fixture；不能视为现场已就绪。本轮
访问/安装/Unity启动/真实调用/Full均0，G的STOP保持，新的外部安装与现场范围待确认。

I片随后获用户授权，完成32项备份、353项保全和精确runtime核对后安装；用户正常重开。
新epoch观察到starting→observing，但10秒启动窗口完成前新Service gap令本次STOP。
Service触发前仍约214ms采样；晚到producer诊断显示本组件update入口相隔超过五秒，
两次心跳Tick自身仅个位至十余毫秒，配置/锁/读写各阶段均完成。停顿已缩小到update
回调未被及时执行，具体编辑器工作或调度原因未定；晚到诊断另封存，不回填连续性。
新增工具调用/Full/worker均0，累计仍四调用/一次显式Full。17保护/320历史/8安装pins/
216不可变及旧诊断、原代保持，完整worker集合无漂移；包解析仅更新本组件lock路径。
自有观察器均退出，Unity保持开启；本次结束，不重试。下一步先对齐update暂停的有效
观察契约；freshness、自动维护及长期稳定性仍未通过。

[J片显式恢复方案](tasks/TASK-189-j-explicit-observation-recovery-proposal-20261104.md)已完成
源码对齐草案：保持五秒失效和同epoch锁存，拟增加用户显式恢复观察，建立新epoch后
再由用户Full建基线，避免恢复必须反复重开Unity。该入口须与Service空闲/发布所有权
协调，不能由查询触发、复制旧applied或自动循环重建；暂停具体来源仍未确定。该阶段仅
方案文档，没有产品或现场操作。

用户同意后，[J执行卡](tasks/TASK-189-j-observation-recovery-execution-card-20261104.md)完成
显式恢复入口、Service串行准入/调度屏障、Editor一次性新epoch及新观察在线确认；
恢复本身仍需后续Full基线，不清旧gap、不自动Full。正常锁竞争与Service重启屏障、
部分写入不重试、历史配置回执展示和保全均纳入控制。119项恢复/31项观察回归通过，
3次生成普通worker验证2次发布和1次预期gap拒绝；新epoch Full后v4 fresh、H后pending
和旧Base可读通过。67源实际Unity引用静态编译及正式Service构建通过。原开发失败保留，
无非授权源码漂移；未安装、未启动Unity或新增真实调用/Full。下一步为新候选分发准备，
现场恢复、freshness、长期运行及规模仍未验收。

[K片恢复候选与现场提案](tasks/TASK-189-k-recovery-distribution-and-live-card-20261104.md)
已完成本地离线分发：154个package文件/244个runtime清单项，无Harness；737项包输入
和1164项仓库基线无非授权漂移。与I的11项输入变化精确绑定J最终快照，5项Editor入包
变化、483项构建输入和67源静态编译对应核对通过；Service恢复协议已进入正式候选。
实际候选14次生成SDK/8次fake-pipe通过。本片未访问或安装消费者，未操作真实Unity、
恢复、MCP或Full；现场提案为一次安装/正常重开、一次显式恢复、一次人工Full和固定
四调用，新增范围待授权。恢复前旧gap只作起点，新epoch一旦gap仍首异常停止；现场
gate/driver适配与当次身份pins必须在外部变更前完成，不声称完整现场链路已经验收。

K现场范围随后获用户授权。正常关闭确认后已完成34项备份及一次候选安装，363项
保全、原代及4份旧诊断保持；未启动Unity或新增查询/恢复/Full。恢复协议19项、观察器
14项、驱动及协调负控、安装包装19项及runtime verifier 6项离线控制通过，工具失败
分别保留。29项实际配置pins及模板/数据库绑定核对后，只读观察器已就绪，等待用户
正常重开；尚未进行新epoch恢复或freshness现场准入。配置fixture与实际pins分开记录，
不将局部工具控制或安装结果当作完整现场链路验收。

## 当前定位与产品目标

项目处于工程底座与首批 Base 真实闭环完成、产品能力继续完善阶段。
尚未完成整个资源索引产品，也没有代表性整工程性能或通用发布验收。

长期目标保持：让 AI 和编辑器按名称、路径、GUID、类别搜索资源，查询直接/递归依赖
及反向引用，并在资源变化后持续维护可信结果。当前按 GUID 读取 Base 是支撑这些
能力的基础交付。后续代码/配置动态引用仍需独立契约。

当前主线为：外部 `.meta` / 支持的 Unity YAML → 资源策略 → 完整 Base → 既有单写入器
与不可变 generation 发布 → 只读消费者。详细语义可以按需增强；基础引用、语法与
支持形状检查必须先完成，不能交给增强兜底。

## 分主线进度

| 主线 | 已完成或已有证据 | 尚未完成 / 验收限制 |
| --- | --- | --- |
| 工程与运行底座 | 项目/checkout 隔离、配置绑定、runtime 安装、Service/Worker 所有权；正式预算、心跳及退出修复 | 不将局部控制与一次正常退出扩大为全部异常和长期运行验收 |
| 解析与资源策略 | 显式策略注册、身份/版本、BaseResult；Material / Animation 生成控制、封存真实样本对照；Infinity 支持修复 | 不宣称支持所有序列化形状；PPtrCurve external 与非空事件对象参数 external 的真实样本验证按用户决定延期 |
| Base 存储与发布 | 有序 Facts/逐条 Diagnostics/Deferred、实际身份和生命周期关联校验；复用单写入器及原子发布；开发库与正式库隔离 | SQLite 原生版本 5 和正式 Base 自有版本 1 分别解释；无旧库自动迁移承诺 |
| 正式协议与接线 | 有界 DTO/编码、v2 pipe、正式 host/worker/bridge/Unity adapter；旧协议及旧查询明确拒绝；目标 AI 会话两工具五调用通过 | 真实消费验收仅覆盖现有 Material / Animation Base 的状态、读取及两项拒绝，不代表其他产品查询能力 |
| 首批真实工程链路 | 窄范围 Material / Animation 两资源构建、发布、Unity status/get_base、正常退出及收尾保持通过 | 完整性仅属于声明的覆盖范围；范围外目标可以 unresolved；没有全工程覆盖结论 |
| 搜索与图查询 | TASK-188 已交付逻辑路径字面搜索、BINARY 键集分页、一跳出向/入向引用；本地升级、窄范围实际协议12调用、三项用户UI查询及目标AI五工具12调用分别通过，原Fact保真 | 当前真实覆盖仍为原两资源；不含递归图、整工程规模、性能、长期稳定性或 freshness 验收 |
| 自动维护与 freshness | 正式路径已有隔离 published-claim 恢复、取消及身份拒绝控制；TASK-189 A更新/替换、B契约和C核心生成控制完成；C2另完成普通host单次正常生命周期及自动合并/暂停恢复/失败抑制/新epoch基线 | v4按已观察回调返回证明；静态watermark保持not_observed；未做真实捕获/维护、重启/kill crash现场、长期运行或规模验收 |
| 规模、性能与发布 | 保留历史 Full Rebuild、Parser/Provider/Writer 诊断及失败证据 | 历史整工程限时完成目标未通过；新路线无代表性整工程性能、长期运行或发布验收 |
| Enrichment | 职责、身份和安全延期描述已有设计，描述可以存储和查询 | 没有增强执行器/调度交付；当前 BaseOnly 不创建增强任务，不承诺 AllowPending / RequireEnriched 可用 |

任务序号、生成控制数和分批 PASS 不作为整个项目的完成百分比；不同源码快照的
结果也不汇总成一次统一全量 PASS。

## 当前真实里程碑的接受范围

首批正式类型为 Material / Animation。真实有界链路中，Material 返回 2 Facts、
3 条空引用诊断和 2 个延期字段；Animation 返回 0 Facts、4 条空引用诊断、无延期字段，
descriptor 为 null。两份实际 get_base 均与同一已发布 generation 的数据库内容一致。
正常退出后数据、绑定、profile、输入及原有工作区改动保持。

本次无引用 Animation 的 get_base 结果不能验证非空动画引用。此前封存 binding script
外部引用 Animation 的对照证据单独保留，不替代本次现场样本或 PPtrCurve / events 缺口。

watermark=`not_observed`，因此不认定 fresh。界面曾显示
`Readiness not confirmed (Running)`，与成功 wire 查询分开记录；TASK-187 已修复正常
轮询覆盖确认标签的问题，用户新截图显示 Ready，尚无自动多时点或长期 UI 验收。
未直接捕获瞬时 UI request 槽的取证缺口也保留，durable claim 和摘要
一致不能替代缺失的原文副本。

此前构建/Unity 查询里程碑本身不包含真实 MCP consumer；TASK-187 后续另行完成了
目标工程 AI 注册工具验收，三份成功载荷及两次预期拒绝通过。两阶段保持各自证据，
不合并为一次全量运行。全工程扫描、Enrichment、性能、生产规模或正式发布仍未验收。
失败原文、旧 runtime/包和历史结果均保留，没有提交或推送。

## 后续顺序与完成门槛

第一项已按有界范围完成，其余为后续规划。首个正式版本的最终范围应随下一任务明确，不能
直接把 Base 原语等同于全部搜索/依赖产品承诺。

### 1. 首个 Base 消费入口（已按有界范围完成）

- 使用已经发布的有界结果验证 AI 经真实 MCP 的 status/get_base 调用，核对身份、
  generation、覆盖、完整 payload 和错误行为；查询不触发构建/修复。
- 区分服务存活、查询可用、Base 完整和数据新鲜四种状态；readiness 呈现问题已窄修复，
  watermark 未观察，freshness 维护继续保留为后续工作。
- 明确已支持类型、范围外/不支持结果及已退役工具；不制造依赖图或增强成功结果。

该阶段完成只说明首个 Base 消费入口可用，不替代完整资源检索产品。

### 2. 完善资源索引的核心价值

- 根据实际检索任务确定必要资源类型，逐类型扩展新 Base，保留未知结构与失败边界。
- 在新发布/覆盖契约上交付搜索、依赖和反向引用，明确目标解析、覆盖及结果限制；
  复用历史实现须逐项确认，避免维护两套长期查询后端。
- 验证资源修改、移动、删除后的更新和 freshness；覆盖中断恢复及旧 generation
  可读性，不能从“没有收到回调”推导数据新鲜。

该阶段以实际用户任务和结果正确性作为门槛，不以增加接口数量作为完成标准。

### 3. 扩大规模并形成可交付版本

- 逐步扩大代表性范围，验证完整建库、发布、查询共存、预算/取消、内存和恢复。
- 在冻结工作量和计时边界下衡量性能；单文件、生成控制或两资源耗时不外推整工程。
- 完成版本/安装/升级说明和必要运行验收。增强工作由具体消费者需求决定，
  不预先要求实现整套增强系统。

## 证据索引与历史入口

版本化文档只保留通用结论。具体消费者身份、资源路径、运行 ID、摘要和现场数据
继续留在忽略的验收记录中；下列本地证据链接依赖当前工作区，其他 checkout 未必具备。

- [正式写入与发布核心](../.codex-artifacts/task186-p1-execution-20261102/P1-closure.md)：普通构建、生成输入及独立只读核验。
- [完整 DTO 与有界查询](../.codex-artifacts/task186-p2-execution-20261102/attempt-b/P2-closure.md)：对应隔离切片。
- [actual-worker 接线收口](../.codex-artifacts/task186-p3b-execution-20261102/attempt-k/p3b-closure-receipt.json)：生成 fixture，非真实 MCP 消费验收。
- [正式 readiness / published-claim 恢复控制](../.codex-artifacts/task186-p4-readiness-recovery-20261102/attempt-d/closure.md)：隔离 ordinary runtime，含故障状态注入，不冒充真实工程故障验收。
- [首批真实有界链路收口](../.codex-artifacts/task186-p4-scope-a-20261103/closure-c.md)：构建、发布、Unity 查询、独立有界证据复核和主任务退出核对。
- [首个真实 AI Base 消费验收](../.codex-artifacts/task186-base-consumer-20261103/registered-ai-a/conclusion.md)：目标会话两工具五调用及保全检查；独立协议客户端证据另存。
- [搜索与一跳引用真实 AI 验收](../.codex-artifacts/task188-distribution-20261103/registered-ai-a/conclusion.md)：五工具12调用及前后保护；[离线证据复核](../.codex-artifacts/task188-distribution-20261103/registered-ai-evidence-recheck.json)通过，无新增现场调用。
- [资源策略实施演进](analysis/resource-strategy-implementation-sequence-20261027.md)、[Base 接线设计](analysis/task186-base-snapshot-wiring-design-20261029.md)、[正式消费者契约](analysis/task186-minimal-base-consumer-contract-draft-20261030.md)：含历史提案与当时阶段状态，应结合最新收口阅读。
- [路线图](ROADMAP.md)：总体目标、长期边界及保留的历史决策/实验。
