# TASK-369：UTF 测试维护互斥补丁离线设计

日期：2026-11-18。Parent: TASK-368 / TASK-366 / TASK-367。
状态：`OFFLINE_DESIGN_COMPLETE / IMPLEMENTATION_NOT_STARTED / UNITY_NOT_QUALIFIED`。

## 目标与授权范围

用户已选择先做锁定版本 UTF 的框架协作补丁离线设计。目标是定义一个能覆盖测试启动、准备、
正常收尾、取消/错误、PlayMode/remote、reload 和重跑排定的框架拥有 fence，再让 ResDB 在
Recovery→Full 期间取得同一 fence。此卡只冻结设计与拒绝条件，不下载、安装、修改或编译 UTF，
不修改 ResDB 产品，不操作 Unity/ZT/MCP/Service，不进行 Recovery/Full 或桌面操作。

继续沿用正式语义：没有可信 fence 时 `testing=unknown`，不能授予 READY；源码替身、静态源码和
离线状态机不能替代 Unity2022.3.47f1 的安装包验收。执行模式为 subagent；根 Planner 写设计，
前置只读研究已提供 TASK-368 的输入/Recovery边界；本设计没有 Coder 或 Verifier 结果。

## 为什么需要框架协作

TASK-368 已确认：Recovery coordinator/journal lock、Service worker/claim locks、source/meta
fingerprint、observation fence、immutable input seal 和 active/receipt/terminal 校验只保护
ResDB 自身状态与部分读时漂移。它们没有 Unity Test Runner owner，也没有阻止测试在检查后启动。

精确 UTF 1.1.33 的关键事实：

- `TestRunnerApi.Execute` → `ScheduleJob` → `TestJobRunner.RunJob` 是程序化入口；GUI 及 rerun
  也走 Execute（TASK-367 保存源码 `Api/TestRunnerApi.cs`、`GUI/Views/*TestListGUI.cs`、
  `TestRunner/Callbacks/RerunCallback.cs`）。
- `CommandLineTest/TestStarter.cs` 先注册 `UpdateWatch`，稍后才写 `RunData.isRunning` 并启动执行；
  所以只读 RunData 不能证明初始化完成。
- `TestJobRunner.StopRun` 先清 running/移除 job，再日志和错误通知；`TestRunner/EditModeRunner`
  在 RunFinished callback 后仍做销毁、Dispose 和 UnlockReloadAssemblies；PlayMode/remote 还可能
  在本地 job 返回后继续场景恢复和远端收尾。
- callback 可被 suppress，RunFinished 可排定 rerun；DelayedCallback 先清注册再执行保存的
  local callback。空列表、false flag 或单一 callback 均不能作为完成 fence。

因此，补丁必须由 UTF 生命周期 owner 产生一次不可分割的 `run_epoch`/phase，而不是给 ResDB
再拼几个 bool。

## 设计 A：框架拥有的生命周期状态机

### 状态和不变量

建议在 UTF 1.1.33 的 Editor Test Runner 层增加一个内部持久 holder（精确字段和存储形式待
实现阶段冻结），由唯一 `TestLifecycleCoordinator` 管理：

`idle → admitting → preparing → running → finishing → closed`

另外有 `failed`、`cancelled`、`reload_pending`、`maintenance_blocked` 终态/中间态。每次 run
拥有新的 `run_epoch` 和 `owner_id`；状态转换单调，未知/重复/旧 epoch 一律拒绝。

完成的必要不变量：

1. `idle` 只在没有 active runner、准备任务、延迟任务、重跑意图、PlayMode/remote controller、
   cleanup、reload/compile transition、callback notification 和 pending launch 时成立。
2. 进入 `maintenance_blocked` 必须原子地阻止所有新的 Execute、command-line start、GUI/rerun
   launch、player launch；已有任何 run 或 transition 时返回 busy/unknown，不取消用户测试。
3. `finishing` 必须覆盖 RunFinished/RunFailed callback 的完整返回、postbuild cleanup、test object
   销毁、runner Dispose、reload unlock、scene/console restoration、remote disconnect/result，
   以及 callback 中排定的新 run 的判定。任何 callback 安排新的 run 都使原 fence 保持 busy。
4. domain reload/restart 不得把 active lease 解释成 idle。重载前持久化 `reload_pending` 和
   epoch；恢复后必须重新观察同一 owner 的终态或 fail closed。无法恢复则发布 unknown，不能
   用新进程的空状态接管旧 run。
5. lease/owner 有单调 deadline。Service 崩溃、Editor 关闭、协议损坏或 deadline 到期会撤销
   maintenance grant 并把此次维护标为 unknown；不会自动重发 Full 或清除测试状态。
   撤销grant不等于原worker已停止，也不自动解除对新测试入口的阻挡。若无法绑定原worker的终态、
   发布/claim/锁结算和未在途执行证据，coordinator必须保持隔离/unknown，等待原owner或明确恢复流程。
   不以PID消失、超时或取消请求已写入替代工作已完成；禁止在旧worker仍可能执行时开放测试或再grant。

### 所有入口接入点

| 入口 | 补丁接缝 | 需要的行为 |
| --- | --- | --- |
| `TestRunnerApi.Execute` / `ScheduleJob` | 最早的 run admission | 分配 epoch；检查 maintenance block；登记 preparing |
| GUI EditMode/PlayMode | 保留 Execute，但禁止绕过 coordinator | 不另建私有 busy flag |
| `RerunCallback` / playMode 状态回调 | rerun intent admission | finishing 未闭合前保持 busy；新 epoch 不能伪装旧 run 完成 |
| `TestStarter.UpdateWatch` / command-line | 写 RunData 前的启动 admission | starting/preparing 先持久化，编译错误/未启动也有终态 |
| `EditModeRunner` | `CompleteTestRun` 外层 finally | 在 cleanup/Dispose/Unlock 后才 closed |
| `PlaymodeLauncher` / `PlayerLauncher` / remote controller | remote result、scene 恢复、disconnect 后 | 本地 `IsRunning=false` 不能提前 closed |
| cancellation/error | 所有异常/取消 finally | 通知、日志、cleanup 和 owner 释放完整后才 terminal |
| reload/quit | before reload/quitting + restore | 保存 pending epoch；恢复失败返回 unknown |

实现阶段必须按入口清单逐项证明没有旁路；只包住 `TestJobRunner.StopRun` 或 RunFinished callback
不满足本设计。

## 设计 B：与 ResDB 的维护 fence 协议

补丁不应让 ResDB 读取 UTF 私有字段。增加一个由 Editor TestLifecycleCoordinator 负责的本地
请求/响应协议（具体路径和 schema 在实现任务冻结），其语义如下：

1. Service 在 Recovery 前写入带 project/instance/config、Service owner、`maintenance_id`、
   deadline 和目标阶段的 fence request。
2. Editor update 在 coordinator 自己的同步上下文中处理 request：只有 `idle` 且没有 queued
   launch/transition 时，原子切换到 `maintenance_blocked`，持久 grant，返回 `run_epoch` 和
   coordinator revision；active/preparing/finishing/reload/unknown 均返回 busy/unknown。
3. grant 一旦成立，所有 UTF 入口必须拒绝新 run，直到 Service 明确 release；Service 在同一
   grant 下串行执行 Observation Recovery、新 epoch 在线、Full input fence、manifest/worker、
   publication、observation confirmation。Recovery 成功不自动跳过 Full。
4. Editor 持续 heartbeat grant；Service 每阶段绑定同一 `maintenance_id`、owner、deadline、
   config/epoch。任何 owner、process、config、epoch、clock 或 heartbeat 不一致，立即 stop，
   保留已发布/未确认的准确状态，不重发。
5. Release 只能由原 owner 完成；Editor 校验没有 active/queued/reload work 后回到 idle，写
   terminal revision。Editor crash/quit/reload、Service crash 或 lease expiry 都是 unknown/stop，
   不是成功释放后继续执行。
   回到idle还必须有原维护child的结算证据：固定child ID/原request/worker launch、终态、publication/
   confirmation结果和锁/claim退役均可绑定。仅仅收到release或lease失效不够；owner崩溃遗留不得自动
   推定无在途任务。确切结算协议在后续M3/M5设计验证，不在本轮静默补成实现。

该 fence 覆盖从 Recovery admission 前到 Full publication 和 observation confirmation；这样才能
阻止测试在 Full 输入检查后再启动。若未来只愿意保证 cooperative entry，则可把“不持有全程 fence”
列为明确弱语义，但不得继续声称任意 UTF 入口已被保护。

## ResDB 侧只需消费的证明

未来集成时，ResDB 只接受严格绑定的 grant/terminal：

- project/instance/config/package、Editor process/session、coordinator revision、run_epoch、
  maintenance_id、Service owner、monotonic deadline 全部匹配；
- grant phase 为 `maintenance_blocked`，terminal phase 明确 `released`；任何缺失/重复/未知字段、
  owner 改变、过期、重载或 unknown 均拒绝；
- Recovery/Full 的现有 claim、fence、input seal、receipt、active、terminal、applied 和 fresh
  校验仍全部保留，UTF grant 不能替代它们；
- release 前发生 heartbeat gap、输入变化、Editor lifecycle transition、worker 错误或发布未确认，
  当前 attempt 停止并保留证据，不自动重试或把 stored generation 说成 fresh。

## 失败矩阵与拒绝条件

| 事件 | 必须结果 |
| --- | --- |
| active/preparing/finishing test at request | deny/defer；不取消测试、不启动 Recovery/Full |
| test starts after grant | coordinator rejects ingress；若旁路或未知则立即 revoke/unknown |
| callback suppress / rerun scheduled | 保持 finishing/busy；不得提前 release |
| source/meta mutation during scan/parser | 现有 worker fail closed；不因 UTF grant 而放宽校验 |
| mutation after final parser before publish | 全程 fence 应阻止；无 fence 时结果只能弱语义或 unknown |
| compile/import/play/domain reload | grant/attempt stop；重建 epoch，不跨身份自动接管 |
| remote Player not yet finished | 保持 busy；本地 job 返回不能 release |
| Service/Editor crash or lease expiry | unknown/stop；保留 receipt/claim/generation，禁止重发 |
| all checks pass | 才能 release fence；之后查询仍按 fresh 合同独立证明 |

## 未来最小验证计划（尚未执行）

离线 POC 必须使用精确官方 1.1.33 来源或等价明确补丁快照，至少验证：所有入口收敛、重复/旧
epoch拒绝、callback重入排定rerun、错误/取消/cleanup顺序、PlayMode远端延迟、reload恢复、lease
到期、Service崩溃和 Full 输入末端竞态。任何用 synthetic `idle=true`、N-tick 等待、只读
RunData/TestRuns 或单一 RunFinished callback 通过的结果都不能进入 product integration。

Unity 2022.3.47f1 实际安装包、Editor reload/PlayMode/remote 行为、Service IPC 与 ZT 现场验收
必须另立后续任务；本设计不宣称支持已实现。

## 决定

**路线已选为“先做离线设计”，设计完成；实现与 POC 尚未批准或开始。** 下一步若继续，应先
审阅本设计的 fence ownership、跨进程 lease 和 crash/reload 语义，再创建独立实现/POC任务。
