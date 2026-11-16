# TASK-189 J：显式恢复观察的方案草案

日期：2026-11-04。原草案状态：`PROPOSAL_ONLY / SOURCE_ANALYSIS_COMPLETE`。

后续用户已同意实施，本地结果为`LOCAL_ISOLATED_PASS / LIVE_NOT_RUN`，见
[J执行卡](TASK-189-j-observation-recovery-execution-card-20261104.md)。下文保留原方案阶段的
决策依据与边界，不把方案中的拟议要求视作现场已通过。

承接[I片现场停止](TASK-189-i-producer-diagnostic-distribution-20261104.md)。本片先对齐
恢复语义，不实施产品修改、不改变现行契约、不安装分发或启动新的现场尝试。原I尝试
已经结束，其未消耗额度不构成继续执行的许可。

## 问题与源码结论

现场producer阶段诊断记录本组件update入口间隔超过现有五秒有效期，而前次/当前
心跳Tick自身耗时很短；Service同期仍及时采样。该证据将一次停顿缩小到update回调
未及时执行，不能确定具体导入、编译、其他主线程工作或调度原因，也不能证明暂停
期间所有资源变化均已录入。后续update恢复不等于旧观察连续性已经恢复。

现行行为符合[观察契约](../contracts/formal-base-observation-and-freshness-v1.md)：

| 当前依据 | 当前结果及限制 |
| --- | --- |
| Editor/Watch/UnityResDBFormalObservationJournal.cs 的 Heartbeat、Append | observing后过期锁存gap；同epoch后续心跳不能恢复，回调录入也不能绕过失效 |
| Editor/Watch/UnityResDBFormalObservationCapture.cs 的 Get、Tick、Suspend | 同配置复用原entry；Suspend移除entry后才会建立新epoch；没有面向用户的专用恢复操作 |
| FormalBaseObservationStore.cs 的 CaptureSnapshotCore | Service自身锁存gap；新producer epoch才重建在线观察，同epoch序号恢复不解除锁存 |
| ProductionProjectService.cs 的正式循环、ConfirmObservation | 显式Full不自动重建capture；无在线观察时可以构建存储Base，但没有当前观察fence/applied就不能恢复freshness |
| 现行契约第3节 | 重载/重开或capture停用启用后建立新epoch，再显式Full建基线；不能把再次Full解释为清gap |

上表Service文件位于Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc，Editor
路径相对Packages/com.rice.unity-resdb。停用/启用是内部机制，不建议手改配置作为日常恢复。

现状有两个层次：五秒后拒绝fresh是保守正确性选择；只能依赖重载/重开恢复的交互成本
较高，是独立的可用性缺口。补恢复入口不等于修复Unity暂停本身。

## 建议的窄方案

保留现有1秒心跳、5秒失效、同epoch锁存、严格发布确认和query只读语义。增加用户显式
操作“重新建立观察”，在同一Unity进程中结束旧观察并建立新producer/queue epoch，
随后通过现有显式Full恢复基线。恢复不修改绑定、scope/profile、源输入或不可变Base。

1. 用户在Unity导入/编译完成后显式请求恢复。UI说明会重建观察基线、旧Base继续可读；
   恢复动作本身不自动提交Full，也不承诺立即fresh。繁忙标志只作准入提示，不能证明连续性。
2. 请求绑定当前项目/实例/config及预期旧epoch；使用现有控制请求/确认机制形成串行化
   的恢复边界。Editor捕获入口与Service调度必须协调，权威确认没有执行中或已认领的
   Index/发布/维护任务后才允许切换；仅看UI空闲或只做一次无锁文件检查不足以准入。
3. 停止旧entry，保留旧队列、gap诊断、fence/prepared/applied及generation；新建epoch，
   状态starting、水位0。不能删除旧证据或把旧applied复制到新epoch。若中途失败，保持
   unavailable并报告该次结果，不回退到旧fresh、不自行重复创建epoch。
4. 新epoch沿用现有双心跳握手；starting期间真实回调仍按原机制持久记录。待Service
   验证新epoch在线后返回baseline_required，即使水位0也不能放行require_fresh。
5. 用户另行执行一次现有Full。只在该epoch在线连续、fence/输入/发布/applied链均通过
   且查询前后稳定时，才返回fresh/caught_up；H后的事件继续pending。
6. 若恢复或构建过程中再次过期、损坏、断链或失配，按现有规则失效并结束本次恢复；
   不自动重开epoch、不自动Full、不无限等待。再次恢复需要新的显式操作。

恢复请求需有明确一次性结果和有限等待预算；具体DTO、版本和文件清单在方案获同意后
形成实施卡。保持五个只读MCP工具不变，不把恢复塞进status/get或其他查询，不另建后端。
UI应显示“服务可用”和“观察可用/需要基线”的区别，避免Ready被理解为freshness通过。

## 最小状态路径

| 阶段 | 观察状态/查询结果 | 允许的后续操作 |
| --- | --- | --- |
| 原epoch已gap | unavailable / observation_gap；普通Base按原读取规则可用 | 显式请求恢复 |
| 恢复已准入并切新epoch | starting / producer_unavailable | 等待握手；没有在线证明 |
| 新epoch在线，尚无基线 | unavailable / baseline_required | 用户显式Full |
| Full发布且同epoch确认到H | 追平则fresh/caught_up，否则pending | 现有自动维护规则 |
| 任一步骤再次失效 | unavailable，保留具体拒绝及证据 | 当前操作停止；不能沿用旧确认 |

“恢复已完成”必须区分观察epoch已建立和Full基线已应用，不能用一个成功提示替代两者。

## 其他方向与选择理由

- 仅延长五秒阈值：暂时减少触发，无法覆盖无上限的编辑器暂停或证明缺口，当前不建议。
- 后台线程持续续期：可表明进程存活，不能替代主线程import callback进度，当前不建议。
- 心跳一恢复就清旧gap/自动换epoch与Full：会掩盖旧基线失效并可能产生反复构建，不采用。
- 继续定位具体编辑器工作：可作为后续定向诊断；尚无证据保证消除所有暂停，不替代恢复路径。

## 后续实施与验证边界

先实施本地控制/Editor入口和必要UI、隔离控制，最后才另行准备候选及现场卡。重点验证：

- 同epoch心跳恢复与单独Full不能绕过旧gap；新epoch未Full仍拒绝fresh。
- 恢复只发生一次，重复/过时请求、身份错误、活动worker或发布竞态均拒绝；失败有界停止。
- 新旧epoch/队列和诊断保留、starting期间回调不丢、0水位不能借用旧applied。
- 同epoch完整Full确认可恢复，H后事件pending、构建期间再次gap不能生成fresh证明。
- 查询始终只读；普通旧Base仍可读；Ready与观察/基线状态提示不混淆。

这些是拟议验收要求，尚未运行或通过。产品实施需用户同意新增恢复语义；真实安装、
重开、控制/Full及MCP次数另按具体候选现场卡授权，不复用I的STOP尝试。
