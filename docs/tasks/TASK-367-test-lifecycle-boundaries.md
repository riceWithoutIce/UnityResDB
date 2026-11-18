# TASK-367：测试生命周期边界筛选

日期：2026-11-17。Parent: TASK-360 / TASK-366。
状态：`SOURCE_SCREENING_COMPLETE / NO_READY_SOURCE_SELECTED / ROUTE_DECISION_PENDING`。

## 目标、授权与执行

用户在 TASK-366 收口后要求“继续”。本轮继续离线核查精确 UTF 1.1.33 中是否存在可读取的、
由框架拥有的初始及完整完成边界；不把 TASK-366 的两个失败候选泛化为所有内部机制都不可行。
仅生成本卡、静态源码证据及计划更新。未修改产品、UTF 安装包、目标工程、配置或旧证据；
未运行 UTF/Unity、MCP、真实 Service、Full/Recovery、新 POC 或桌面操作。

Execution mode: subagent。根 Planner 汇总并写文档；支持 agent 仅只读研究，无实现 Coder，
无开发 Verifier。支持研究使用主会话原生继承，实际 backend/model/reasoning 元数据不可得；
不把 profile 名或期望模型冒充实际 dispatch 证明。当前及可达 Git 历史未发现 TASK-367 占用。
沿用 technology-selection 技能进行来源筛选，本轮不采用新依赖或启动新路线实现。

## 来源与基线

仅使用 TASK-366 保存的 Unity 官方 UTF 1.1.33 tarball，重新核验 SHA256：
`037d9797581d8db3935177c2605de1cc45acca95b69d3e26af84e268656468cb`。
包内 package.json 版本确为 1.1.33。静态复制 23 项源码/元数据/许可证字节到新的 evidence root，
不安装、不执行制品；每项 archive member、长度、SHA256 见
[source-manifest.json](../../.codex-artifacts/task367-test-lifecycle-boundaries-20261117/source-manifest.json)。
未重新访问远端，结论绑定保存的精确制品，不描述当前远端或 ZT 实际安装状态。

基线：TASK-366 单来源 26/26、联合来源 8/8 的策略控制及独立复核已完成；完整 idle 未建立。
产品 publisher 仍为 testing=unknown/test_provider=unavailable，不授予 READY。

## 三个补充来源及明确缺口

| 候选 | 可补充的活动证据 | 不满足完整 idle 的来源依据 | 决定 |
| --- | --- | --- | --- |
| launcher / 底层 runner 标记 | EditMode、PlayMode、部分恢复活动 | 局部标记清除后仍有通知、解锁或场景恢复；Player job 不等待远程完成 | 不作为完整边界；不追加 bool 组合 POC |
| 公共 callbacks 加末尾 priority | 已注册、未 suppressed 的正常完成及错误通知 | callback 不在外层框架收尾之后；无初态 replay，可整体 suppress | 不作为完整边界 |
| update delegate / 延迟对象快照 | 已挂起的某些 runner 或定时任务 | 官方 DelayedCallback 先清注册/字段，再执行 local 中的回调 | 不把空列表/空字段解释为 idle |

以上均为静态来源判断，本轮没有新增执行反例或通过条数。保留 unknown 是现有后备，
不解决减少人工恢复的目标；没有发现足够证据支持采用上述任一补充来源作为统一边界。
这不是穷尽所有内部机制的不可行性证明。

### 关键路径

所有下列路径均相对于制品内 `UnityEditor.TestRunner/`：

- `TestRun/TestJobRunner.cs:23–30`：EditMode 的 Legacy task 前有保存场景、文件清单、Undo、
  建树、Prebuild；之后仍有 Undo 和 cleanup verification。`:141–163` 错误路径先 StopRun
  清 running/取消注册/移除 job，再进行日志和失败通知；后者对应 TASK-366 已执行反例。
- `TestRunner/EditModeRunner.cs:298–312`：RunFinished 后仍销毁 test object、Dispose 和清 holder；
  `:413–429` 的 RunningTests=false 后仍 UnlockReloadAssemblies。`TestLaunchers/EditModeLauncher.cs:142–145`
  的 false 只是 RunFinished listener，不能作为外层全部收尾完成凭据。
- `TestLaunchers/PlaymodeLauncher.cs:81–89`：setup 失败先取消 update、IsRunning=false，之后恢复
  scene、删除 asset、RunFailed；`:110–121` 在退出 PlayMode 时为 false，进入 EditMode 还恢复
  console、runInBackground 和原场景。
- `TestRun/Tasks/LegacyPlayerRunTask.cs:13–15`：launcher.Run 后 yield 一次即结束，没有等待远程
  RunFinished；`TestLaunchers/PlayerLauncher.cs:94–97` 启动 timeout/launch action 后可返回。
  `TestLaunchers/RemotePlayerTestController.cs:63–69` 清 timeout 后仍接收结果、platform cleanup、
  RunFinishedRemotely；m_RegisteredConnectionCallbacks 是连接注册标记，不能表示远程工作完成。
- `Api/CallbacksHolder.cs:20–22` 的 priority 仅排序已注册 callback；`:46–65` 能暂时清空所有
  callback。`Api/CallbacksDelegator.cs:49–52` 调用 RunFinished 后返回外层，未覆盖上述后续工作。
- `TestLaunchers/DelayedCallback.cs:17–32`：先将 callback 存到 local，Clear 取消 update 并清字段，
  然后调用 local。空 delegate 列表与空字段不排除当前回调仍在执行；本轮只做源码核对。
- `CommandLineTest/TestStarter.cs:15–50` 在初始化时可仅注册 UpdateWatch，稍后才设置 RunData 和
  创建运行；`TestRun/TestJobDataHolder.cs:11–26` 的恢复也没有向外提供初始化完成记录。
- `GUI/Views/EditModeTestListGUI.cs` 和 `PlayModeTestListGUI.cs` 的实际 RunTests 入口均调
  TestRunnerApi.Execute；`TestRunner/Callbacks/RerunCallback.cs:13–73` 可在 RunFinished 中再次
  Execute，或等 PlayMode 状态事件后 Execute。单次 RunFinished 不能推导“后续没有排定运行”。

初始化先后、真实 callback/reentrancy 时机、原生序列化与远程目标行为没有在 Unity 中验收。
上述事实只说明具体候选没有所需的完整边界，不能推导实际 ZT 一定会在某个窗口被误准入。

## 后续路线与实际代价

| 路线 | 可保留的目标 | 新增代价 / 待决定 |
| --- | --- | --- |
| 锁定版本的 UTF 框架协作补丁 | 继续研究覆盖框架管理入口、准备、运行、完整收尾的保证 | 改变只读取内部状态的路线；需承担 UTF 补丁分发/升级/回退与全入口覆盖维护，尚无设计或成功证明 |
| 仅合作式测试入口与维护共享仲裁 | 在受控入口内显式互斥与确认生命周期 | 收窄支持范围；未接入的 Test Runner/UI/API 不能自动宣称被覆盖，不能静默替代原保证 |
| 保留现有人工恢复 | 保留已知可用的人工 Recovery/Full 与严格 fresh 语义 | 不完成原自动恢复体验目标 |

建议先决定是否接受第一条的框架维护成本；若不接受，只能明确讨论第二条的支持范围，
不以“看起来没在测试”或多等几个 tick 替代原保证。已向用户提出路线选择，未把沉默当同意。

### 框架协作路线筛选门槛

| 门槛 | 状态 | 依据 / 缺口 |
| --- | --- | --- |
| 精确目标环境 | unknown | 有官方 1.1.33 静态证据，无修改后 Unity2022.3 编译/加载/回归证据 |
| 官方分发 / 构建 | defer | 原 UTF 制品已验证；自行补丁的支持责任、分发方式尚未选定 |
| 数据与 ignore 隔离 | pass（本轮），defer（未来） | 只写已忽略的仓库 evidence；未来不得直接修改 installed PackageCache 或目标 |
| 隐私 / 凭据 / 网络 | pass（本轮） | 无新网络请求、凭据或目标源码上传 |
| 初始化 / 完成所有权 | unknown | 必须覆盖 scheduled startup、正常/错误/取消通知、cleanup、reload、remote Player |
| 重复设置、停止、移除与回退 | defer | 尚无补丁、注册、迁移或成对包版本策略 |
| 集成边界 | defer | UTF 拥有活动生命周期；ResDB 消费证据，不自称初始化完成；协议尚未设计 |
| 相对基线收益 | potential | 可能解除 testing unknown；未证明可实现，不做性能或可用性改善声明 |

当前决定：**暂缓新 POC 和产品集成，等待路线决定；源码筛选本轮完成。**
未给出可执行补丁提案，因此本轮也不请求批准具体实现。选择研究路线后，下一段先形成可审阅的
ingress/completion fence 设计和最小失败验证范围；不能声称仅增加一个 bool 就足够。

## 证据、失败与资源

[Result.md](../../.codex-artifacts/task367-test-lifecycle-boundaries-20261117/Result.md) 记录静态来源与检查。
源码探测时两个猜测路径不存在：`GUI/WindowResultUpdater.cs`、`TestLaunchers/RemoteTestRunController.cs`；
随后按既有 archive inventory 找到真实路径，没有把找不到文件当作产品缺陷。保留在 evidence 记录。
只运行同步的 tar/文本读取及 Python 标准库来源复制；无长驻进程、SDK/build server、Unity 回调或服务。
本 root 的源码副本、manifest 和记录为本任务保留证据，直至用户明确批准证据退役；无临时目标数据。
