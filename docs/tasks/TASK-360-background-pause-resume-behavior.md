# TASK-360：后台使用时的暂停与恢复行为

日期：2026-11-17。状态：`DESIGN_RECOMMENDATION_READY / NO_PRODUCT_CHANGE_OR_FIELD_RUN`。

后续进展：用户已同意仓库内隔离状态机 POC，[TASK-361](TASK-361-maintenance-state-machine-poc.md)
已完成实现和稳定只读窄复核，28 项测试通过。下面的“尚未批准/不启动 POC”是本设计轮的历史
状态，由上述后续授权和结果更新；正式产品/协议、ZT 与现场仍未改变。POC 使用显式测试参数
和可信注入输入，不冻结生产默认值，不证明真实耐久事务、后台自动恢复或 fresh。活动快照恢复
一律 UNKNOWN，以及同 continuity 后续 gap 的保守停止限制，留作集成前明确解决的边界。

## 目标与本轮决定

ZT 长期留在后台是正常使用方式。用户不应为了保持 ResDB 可用而保持 Unity 前台，
也不应在一次普通暂停结束后反复手动执行 Recovery 和 Full。暂停期间可以明确拒绝
fresh；恢复后必须重新证明追平，不能用“进程还活着”替代证明。

本轮建议 **进入集成设计**：增加用户明确开启、有预算的“恢复后自动建立基线”能力，
复用现有 Recovery、新 epoch、Full 和应用凭据链。由 Service 协调，Editor 参与握手，
不依赖 Project Control 窗口打开。默认关闭；现有单次 Full 授权不等于启用长期维护。
这比 TASK-355 的组合按钮多一层持续有效但有界的维护意图，尚未批准或实现 POC。

该选择解决常见暂停后的人工步骤；不减少 gap 判定频率，也不消除完整重建成本。
如果产品还要求“普通暂停后不用 Full”，那是另一个恢复证明/基线复用协议，必须另立
设计，不能夹带进本次最小改动。两者的成本和承诺不能混为一谈。

本轮只有仓库源码、契约、保存证据与方案核对。未调用 Unity/ResDB、未读取或改变当前
ZT 状态、未 Full/Recovery/Profiler/重启/安装，未修改生产源码、正式契约或配置。

## 现有行为：正确性成立，体验目标未满足

| 事实 | 实现与含义 |
| --- | --- |
| fresh 相对于已持久 Unity 回调追平 | [契约](../contracts/formal-base-observation-and-freshness-v1.md:17)；不等于所有磁盘写入已导入 |
| 心跳来自 Editor update，每秒一次 | [Heartbeat](../../Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationHeartbeat.cs:17)；没有必须聚焦的判断 |
| Editor 超过 5 秒会锁存 gap | [Journal Heartbeat](../../Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationJournal.cs:152)，165–171；恢复 tick 不清除 |
| 迟到的真实回调也不能修复旧连续性 | [Journal Append](../../Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationJournal.cs:202)，220–224 拒绝 stale；只有提前准入的单资源 mutation window 例外 |
| Service 独立锁存，恢复序号仍不够 | [ObservationStore](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FormalBaseObservationStore.cs:315)，317–340、365–377 |
| Recovery 创建新 epoch，仅到 baseline_required | [契约](../contracts/formal-base-observation-and-freshness-v1.md:118)与 [Recovery](../../Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationRecovery.cs:85)；不复制旧 applied |
| 正常维护只处理已有基线的 pending | [Service](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs:882)；不自动恢复 gap 或建立初始基线 |
| 普通 Full 仍能发布 stored 快照 | 同文件906–907仅在 Online 时建立 fence；821–842将发布与观察确认分开；不能用发布成功推导 fresh |
| UI 是两个独立显式动作 | [ProjectWindow](../../Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectWindow.cs:855)，891–905明确 Recovery 不启动 Full |
| 查询逐次核对且不发起维护 | [QueryObservedService](../../Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FormalBaseQueryObservedService.cs:121)与契约111–113、185–202 |

心跳超时证明的是“当前机制无法证明连续性”，不是“已证实丢了一个回调”。不过当前
Append 会在超时后拒绝回调，普通心跳不能把这个区间事后补全；仅改 Service 或 UI 不够。
Capture 的 Failed entry、新 epoch、队列和应用凭据也必须纳入一致的恢复设计。

TASK-351/359 已证明已安装 TASK-319 的 Goods stored Full 能成功；TASK-359 的 gap 比
claim 早约 9.916 秒，Editor due-tick 间隔 10229ms、恢复 tick 26ms。没有证据将根因归为
后台、某次点击或 Full 执行，也没有证据证明永久捕获缺失。继续跑同样 Full 不能回答这些问题。
详见 [TASK-359 结果](../../.codex-artifacts/task359-zt-goods-full-20261117-164634/Result.md)。

本轮重比 Heartbeat、Journal、Capture、Recovery、ProjectWindow 五份 Editor 文件：当前
源码与 TASK-319 dist 字节相同。Service 当前源码只用于设计，不冒充已安装二进制源码。
源码 SHA 与证据索引保存在新的本地 [设计证据目录](../../.codex-artifacts/task360-background-resume-design/Result.md)。

## 应呈现给用户的行为

下表是拟议产品行为，不是新增 wire 状态，不能由旧版 status 声称已实现。

| 条件 | 产品动作与显示 | 何时需要用户 |
| --- | --- | --- |
| 单纯失焦/后台，观察健康 | 正常维护；不因焦点变化创建 epoch 或触发 Full | 无 |
| 短暂停顿且连续性仍成立 | 按现有 pending 追平；fresh 查询逐次核对 | 无 |
| 连续性失效、Editor 尚未恢复 | 明确“快照可读，fresh 暂不可证”；合并一个恢复目标，等待响应，不反复弹窗 | 未启用维护时可继续 stored 或主动恢复 |
| 同一绑定恢复响应、维护已开启、可安全执行 | Service 串行执行一次 Recovery → 新 epoch 在线 → 重新准入 → 一次 Full → 应用确认 | 通常无需逐次点击或切前台 |
| 仅有 baseline_required | 在维护授权覆盖且无其他故障时直接一次 Full；不多做 Recovery | 未启用维护时用户决定 Full |
| 重建期间新增正常观察 | 保留 fence 之后事件，继续现有 pending 规则；不把新 head 一并确认 | 无 |
| 快照已发布、应用确认或 fresh 仍失败 | 分别显示“快照已更新”和确切恢复失败；旧/新合法快照按正常 stored 规则可读 | 当前恢复尝试停止，需明确处理 |
| 当前尝试中再次 gap、错误、身份/范围改变、预算耗尽、提交结果未知 | 不再推进、不重发命令；保留完成部分及证据，集中一次提示 | 需要介入或重新授权一个明确尝试 |
| 恢复成功后，后来另一次独立暂停 | 维护意图仍有效且尚有累计额度，才可作为新 episode；同一故障不自增 episode | 超出累计额度需介入 |
| 查询要求 fresh 但恢复未完成 | 返回 freshness_required；查询本身不启动恢复/扫描/Full | 调用方可明确另选 stored，不能静默降级 |

“恢复响应”的心跳只作为调度前提：同 Editor PID/start/session、配置及 Service owner
匹配，收到真实递增 tick，当前编译/导入/重载/播放状态满足受支持的准入。它不能清 gap，
不能沿用旧 applied，也不是 fresh。进入新 epoch 后继续使用现有 starting 握手和 fence。
现有 Recovery 的 EditorStep 仍由 Editor update 驱动；后台可能等待或失败，实施验收不能
承诺后台必然自动完成，必须把等待上限、defer/stop 结果和一次通知纳入维护状态。
没有可靠 getter 的忙闲项必须定义产品侧准入/生命周期证据，不能沿用 TASK-358 的只读
探针伪造 false。安全提交不应依赖 AI 实时在线、MCP 缓存时间戳或人工保持窗口打开。

## 选择与未选方案

| 候选 | 能解决什么 | 成本/边界 | 决定 |
| --- | --- | --- | --- |
| A：现有手动 Recovery → Full | 最小现有后备，不新增能力 | 两步人工；每次 gap 仍锁存 | 保留后备，不满足免反复人工目标 |
| B：单次组合按钮 | 减少一次等待/点击 | 同样需要耐久 child ID；下次暂停仍人工 | 可作为维护入口的一次模式，不作为主方案 |
| C：明确启用的有界维护协调器 | 让一次常见暂停后恢复无需逐步点击 | 仍需完整基线；新增授权/预算/耐久状态/兼容协议 | **建议进入集成设计** |
| D：独立范围校验并复用已发布基线 | 可能减少不变输入的重建 | 需完整枚举/source+meta/hash/捕获边界/新 epoch 凭据的独立证明；mtime/head=0 不足 | 后续单列，当前不做 |
| E：普通暂停直接延长 TTL/后台 timer 续 fresh/恢复 tick 清 gap | 表面减少拒绝 | 没有补出丢失区间；修改证明语义且未解决 Append 拒绝 | 不选择作为恢复证明 |
| F：查询触发恢复或无界循环 Recovery/Full | 隐藏人工步骤 | 读操作产生重活/epoch 变化；重复暂停可重建风暴 | 不选择 |

未引入第三方依赖；检索限于真实问题对应的契约、现有捕获/恢复/发布/查询源码及保存现场。
没有外部工具能替本项目生成缺失的捕获/应用证明，因此无需包下载、浏览器或 MCP 注册。

## C 的最小集成边界

1. **维护授权独立。** 默认关闭，用户从产品入口明确启用；绑定 project/instance/config/
   scope/profile、有效 Editor 会话、有限有效期、每次 Full 预算及累计尝试/工作额度。
   不能继承聊天中的旧 Full 授权，不能因 require_fresh 查询而开启；不默认跨 Editor 重启。
2. **Service 是唯一协调 owner。** 独立于窗口和查询。Editor 只处理现有受控恢复握手及
   运行状态报告。不得从 UI、Editor Tick 和 Service 三处各自 enqueue 同一恢复目标。
3. **耐久父操作与子命令。** 父 intent/episode/attempt 绑定旧 epoch、目标与预算；先存
   授权和提交意图，再原子唯一创建对应子 Recovery/Full，持久返回的 child ID。现有
   Capture.RequestRecovery 已返回 ID（135–147），但 UI 丢弃；Full store.Enqueue 已返回
   command（ProjectWindow1662–1668），同样尚无父流程承接。这些是明确的接缝，不是
   “等槽空就再提交”。提交意图与 child request 的跨文件间隙必须能查证原始结果；不明就停。
4. **合并等待，不重复执行。** 同一 gap 和绑定只产生一个待恢复目标。等待 Editor 响应
   时不占 Worker、不频繁创建新 epoch。开始尝试前计入累计额度；预算使用 Service 单调
   时间，不因重启/墙钟回拨重置。等待上限、稳定性窗口、累计额度等数值要在 POC 前明确，
   不能把现有 5 秒当作自动恢复后未来不再暂停的保证。
   “同一 gap”必须绑定 old `producer_epoch`、`queue_epoch`、`editor_session_id`、首个 gap
   diagnostic 的哈希/heartbeat sequence、config/scope/profile；Service 重启或文件重建后
   不能靠空槽推断可合并。维护意图晚于 gap 时，不追溯接管，除非它明确记录了已准入的旧
   epoch 和该首个 gap 证据。
5. **按实际状态分支。** gap 才 Recovery；合法 baseline_required 可直接 Full；fresh
   无需工作。损坏、捕获异常、路径/身份失配、缺失或未知状态均不以 timeout 分支自动清除。
   pending、正在关闭、其他显式任务/变更先按既有互斥规则处理；不抢占用户任务。
6. **一个 attempt 至多一个 Recovery 和一个 Full。** 新 epoch 在线后重新核对全部
   准入、profile/scope/budget，在线 fence 是恢复目标的必要条件；普通 stored Full 不受
   这个新目标的限制。发布、applied 与验证是独立阶段，失败不能撤销或冒充已发布结果。
7. **失败锁定与停止。** 同 attempt 再次 gap/错误/未知提交就结束，无定时重试；只有先前
   episode 已成功完成、后来新的 gap，且维护意图仍有效/有累计额度，才算新 episode。
   用户停止后不得创建新子命令；已有 Worker 按现有明确取消/收尾语义处理，不能凭 UI
   开关推断已取消。停用不删除 epoch、generation、凭据或历史 evidence。
8. **重载/重启。** 通过父/child/owner 耐久身份观察原结果。Service 重启不重置预算；
   owner 不明则停止。Editor reload/restart 产生新 capture 身份，最小版不自动转移旧维护
   授权，不跨身份重发 Full；现有手动路径可作为后备。

   “可安全执行”还必须有受支持的忙闲闸门：Editor compile/import/domain reload/test/play/
   closing、Service controls/worker、profile/scope/config 和 owner 均已知且匹配；未知就
   defer/stop。维护不应因窗口关闭便趁用户正在工作时启动。须定义后台 CPU/磁盘消耗提示、
   用户一次性通知、暂停/禁用和显式取消语义；禁用中途不能推断 child 已取消，应继续观测或
   走明确取消协议。

9. **持久提交与配额。** 明确 parent intent → child request → claim 的 crash 矩阵；parent
   无 child、child 无 parent、Full 写入结果不明、owner 改变均进入 `UNKNOWN/STOP`，不由
   空槽或缺少回复重新 enqueue。配额须定义单位（每 episode Recovery/Full 墙时、总次数和
   可选字节/磁盘预算）、reserve/commit 时点，并跨 Service 重启和单调时钟回退保持；新的
   episode 必须有新的 continuity_revision/producer epoch 和首个 gap 证据，不能重复计算
   同一个锁存 gap。`baseline_required → Full` 仅在当前绑定 epoch、无既有失败 attempt 时
   允许，不能复用旧 applied。

候选新状态仅放在项目拥有的
`Library/ResDB/control/formal-base-maintenance-v1/`（意图/attempt/result）和对应 Service
owner 边界。路径、schema、锁序、严格字段、留存上限、可恢复提交与停止语义需在集成
契约中冻结；本轮未创建这些目录或记录。不能放进 Assets/Packages 或旧 import-queue-v2。

## 筛选门槛与最小验证计划

| 门槛 | C 的结果 | 证据与待办 |
| --- | --- | --- |
| 目标环境 | pass（设计） | Windows/Unity2022.3.47f1 现有 Editor+Service 机制；新行为尚未运行 |
| 支持的构建/分发 | pass（路线），新制品 defer | 现有 Sidecar、共享 Journal/Recovery 源和 Verify-Distribution；需成对 package/runtime，不能只替 UI |
| 本地数据边界 | pass（规划），实现 unknown | 项目 Library/ResDB 新 versioned root，保留原 generation/epoch；新锁序/schema/留存尚未冻结 |
| ignore/隔离 | unknown（目标） | 仓库 .codex-artifacts 已忽略；未来目标 Library 与工具排除须在部署前验证，不能假设所有消费者都忽略 |
| 安全/网络/凭据 | pass（设计） | 仅本地、无新网络/凭据；真实行为需独立启用维护授权 |
| setup/停止/移除与回退 | unknown | 默认关闭/停用/保留历史已定义方向；重启恢复和取消协议需先落契约 |
| 集成归属 | pass（方向），协议 unknown | Service owner 唯一；耐久父子绑定与原子提交接缝待定义 |
| 相对现有收益 | pass（问题匹配），成本 unknown | 减少人工步骤；整工程 Full 成本/反复暂停频率未知，不能用 Goods4.579s 外推 |

因此此轮不启动 POC。先冻结上述 unknown 的协议/数据边界与有限参数，再由用户批准明确的
仓库内最小实现切片。后续验证集中在：单次暂停→恢复→一个基线；窗口关闭仍可推进；不查询
也能恢复；重复通知合并；再 gap 停止；各持久提交边界 crash/reload 不重发；预算跨重启不
重置；binding/profile/scope 改变终止；stored 可用与 strict fresh 拒绝保持独立。

先用隔离协议/状态机验证这些真实故障边界，不运行 Unity、不启动真实 Service、不安装 ZT。
通过后才准备成对发行、一次集中真实后台流程验收。只测“按钮能启动”不算通过；也不以再次
手动跑 ZT Recovery/Full 作为本轮设计的前置。更便宜的 D 另立假设与验收，不混做重构。

本方案更新 TASK-355 的优先级：保留其证明规则与手动后备，把单次组合按钮降为可选入口，
把维护授权/耐久 owner/有限恢复流程提升为解决本次日常使用目标的主候选。未修改 v1 契约，
也不追认以前停止的现场或将普通 stored Full 升格为恢复成功。
