# TASK-365: Test-state source screening

日期：2026-11-17。状态：`SCREENING_CORRECTED / APPROVED_OFFLINE_POC_COMPLETE / IDLE_UNPROVEN`。
Parent: TASK-360 / TASK-364。

## 最新结论与来源更正 — 2026-11-17

用户以“同意”批准本文受限离线 POC，已在 [TASK-366](TASK-366-test-state-adapter-poc.md)
完成：P1 TestRuns 单来源 26/26、P2 RunData + TestRuns 联合来源 8/8，均经独立复现。
通过的是策略控制；两种已测快照仍不能证明完整初态/终态 idle，不接产品、不启用 READY。
下方“未开始/待批准”是筛选阶段历史状态，不覆盖本段收口。

**旧来源存在版本归属错误。** 筛选时保存的 `1.1.33` tag URL 响应中 package.json 实际为
`1.3.4`。因此下方归于精确 1.1.33 的 `m_Runners`、重建和 `Dispose` 窗口描述均撤回其
精确版本归属，不能作为 1.1.33 证据。响应不匹配原因未证明，不推断远端 tag 被修改。
其他版本的历史描述也未在本 POC 中重新验收，不作为当前决策依据。

本次重新以 Unity 官方 registry 的精确 1.1.33 tarball 核验：SHA1
`9935227424b5f785fad83e4d39d7c00f7e633353`，SHA256
`037d9797581d8db3935177c2605de1cc45acca95b69d3e26af84e268656468cb`。
实际 `TestRunnerApi.IsRunActive` 读取 `RunData.instance.isRunning`（约第 150 行）；holder
有序列化 `TestRuns`，没有 `m_Runners`；`StopRun` 没有上述 `Dispose` 窗口。
执行反例改为真实 runner 先移除 job，再进行异常日志/失败通知；通知回入时两来源可同时为 false。
这证明当前联合快照不足，不否定所有内部机制；不能用结构替身推定真实 Editor 初始化完成。

官方制品及 commit-pinned mirror 七文件字节一致性、26/8 控制与独立复核见 TASK-366。
原筛选证据保持不动；本卡更正前快照见
[closeout evidence](../../.codex-artifacts/task366-closeout-20261117/preclose-snapshots.json)。
下一设计需找框架拥有的初始/完成边界，或明确讨论支持条件调整；本轮未自动扩展为产品实现。

以下保留原筛选及提案记录；涉及旧版本归属和当前执行状态时，以本段为准。

## 目标与执行边界

解决 TASK-364 实际 testing=unknown 的能力缺口，先证明来源能覆盖初始状态、reload、
测试准备和收尾，不能只把 public getter 或 RunFinished 当成完整 idle 证明。
用户继续授权覆盖仓库分析与必要本地记录；本轮仅只读源码/官方文档筛选和新增文档证据。
未修改产品源码、依赖、asmdef 或现有协议；未下载/安装测试包、启动 POC 或执行测试。
未访问 ZT、Unity、MCP 或真实 Service，未操作桌面、提交 Recovery/Full、安装或发布。

Execution mode: subagent。根任务负责筛选记录，子 agent 仅并行只读生命周期源码分析。
Requested research profile/model: resdb.coder.deep / gpt-6.1-sol，reasoning inherit；
实际 dispatch metadata 不可得。不设开发 Verifier：本轮没有实现或测试通过声明。
当前及 Git 可达历史未占用 TASK-365 后创建本卡。

## 基线与证据

仓库 FixtureProject manifest 使用 UTF 1.1.33；Unity 官方 2022.3 手册也将其列为发布版本。
这不是对 ZT 当前安装版本的核验；本轮没有读取目标项目。ResDB package dependencies 为空，
Editor asmdef 无 UTF 强引用，不能假定所有消费者存在同样测试包。

- [Unity 2022.3 测试包版本表](https://docs.unity3d.com/2022.3/Documentation/Manual/com.unity.test-framework.html)：
  1.1.33、1.3、1.4 为 released；2.0 列为 compatible，版本为 exp/pre。
- [1.1 公开 API](https://docs.unity3d.com/Packages/com.unity.test-framework@1.1/api/UnityEditor.TestTools.TestRunner.Api.TestRunnerApi.html)：
  Execute / RegisterCallbacks / RetrieveTestList / UnregisterCallbacks，无全局状态 getter。
- [1.1.33 源码](https://github.com/needle-mirror/com.unity.test-framework/blob/1.1.33/UnityEditor.TestRunner/Api/TestRunnerApi.cs#L204)：
  IsRunActive 是 internal，枚举非序列化 runners 的 isRunning。1.3.9、1.4.5、1.4.6 同样非 public。
- [2.0 公开 API](https://docs.unity3d.com/Packages/com.unity.test-framework@2.0/api/UnityEditor.TestTools.TestRunner.Api.TestRunnerApi.html)：
  有 IsAnyRunActive / IsRunActive(guid)；对应文档版本为 2.0.1-exp.2。
- [1.1.33 holder](https://github.com/needle-mirror/com.unity.test-framework/blob/1.1.33/UnityEditor.TestRunner/TestRun/TestJobDataHolder.cs#L10)：
  TestRuns 序列化，m_Runners 不序列化；ResumeRunningJobs 在 InitializeOnLoadMethod 中重建。
  因此读取空 runners 不能独立证明 reload 初态 idle，消费者初始化顺序没有在此承诺。
- [1.1.33 task list](https://github.com/needle-mirror/com.unity.test-framework/blob/1.1.33/UnityEditor.TestRunner/TestRun/TaskList.cs#L22)：
  RunStarted 前已有准备任务，RunFinished 后仍有 postbuild/context/scene/undo/verification/unlock。
  callback 注册无当前状态 replay，且框架能 suppress callbacks。
- [1.1.33 StopRun](https://github.com/needle-mirror/com.unity.test-framework/blob/1.1.33/UnityEditor.TestRunner/TestRun/TestJobRunner.cs#L263)：
  先标记不运行并 unregister，后 Dispose；getter false 不是所有 reentrant cleanup 完成的证明。
- [2.0.1-exp.2 holder](https://github.com/needle-mirror/com.unity.test-framework/blob/2.0.1-exp.2/UnityEditor.TestRunner/TestRun/TestJobDataHolder.cs#L39)：
  仍有同样重建窗口；其 getter 看 runner stack，stack 清空与 StopRun/Dispose 仍不能等同。

来源 URL、响应内容 SHA256、长度、相关行摘录保存在新证据目录；mirror tag 不是官方签名制品，
没有把 annotated tag object SHA 冒充源码 commit。安装二进制/包身份仍需未来独立核验。

## 候选与决定

| 候选 | 收益与初态能力 | 构建/分发与副作用 | 决定 |
| --- | --- | --- | --- |
| 保持 unknown，不加技术 | 诚实基线，不解决自动准入 | 无依赖或新写入 | 保留后备 |
| 1.x public callbacks | 可知部分正在运行，不能知 late attach 初态或完整准备/收尾 | 若强引用需 UTF 集成；回调有生命周期成本 | 拒绝作为完整 idle 来源 |
| 升级至 2.0 exp/pre public getter | 有公开查询入口，仍有初态/收尾语义问题 | 改变消费者 UTF/NUnit 依赖和测试行为；不是纯 ResDB 局部修复 | 暂缓，不为一个 getter 升级 |
| 严格锁定 1.1.33 内部状态 adapter | 可能合并 serialized TestRuns 与 runners，覆盖已知恢复窗口 | 不升级包，但依赖内部成员/实现；需精确版本/源码身份、缺失即 unknown | **建议受限离线 POC；不批准产品集成** |
| 合作式测试 ownership/人工 idle 声明 | 可证明自有测试，不能证明其他测试 | 无全局来源；会改变产品支持语义 | 不静默替代原目标 |

内部 adapter 的候选语义限于该 UTF 实现管理的 job，不能覆盖任意外部 NUnit、自定义 runner
或其他进程测试。不能把源版本号相同当作内容一致；未知、反射异常、字段漂移、未稳定初始化
均必须返回 unknown。这个路线改变此前只用 public API 的支持方式，需明确接受维护代价。

## 门槛

| 门槛 | 状态与证据 |
| --- | --- |
| Unity2022.3/1.1.33 环境 | pass（源码/官方版本表）；实际安装身份 unknown |
| 官方分发/受支持调用接口 | UTF 分发 pass；内部 adapter 的 public API 支持 fail，不能宣称正式受支持接口 |
| 本地数据与排除边界 | 规划 pass：仅仓库忽略 evidence root；不触目标 Library/Assets/Packages |
| 安装、卸载、回退 | POC 规划 pass：默认不接 publisher、无注册；产品路线 defer |
| 网络/凭据/源隐私 | 本轮仅公开文档 GET，无凭据和目标源码上传 |
| 生命周期可靠性 | unknown：reload/late attach/setup/cleanup/cancel/error 须以 POC 反例验证 |
| 相对基线收益 | 可能解除 unknown；尚无实测，不以 getter 可调用当成功 |

结论：生产集成门槛未通过。technology-selection 筛选在此停止，未开始内部 API 适配实现。

## 可审阅的受限 POC 提案

假设：对**精确匹配**的 UTF 1.1.33，内部 serialized job 状态与 runtime runner 状态合并，
加上明确初始化/活动边界，能覆盖 late attach/reload 假 idle；如果无法证明则返回 unknown。

- 范围：只在仓库隔离 harness 中编译所需最小接口/状态读取策略，并以封存源码对应结构核对。
  不修改 ResDB 实际 publisher，不接 gate/父协调器，不强引用或升级目标测试框架。
- 必要用例：serialized running 但 runners 尚空、late attach、callback suppression、准备/收尾、
  cancellation/error、StopRun 与 Dispose 边界、版本/成员/内容不符、读异常及旧状态重放。
- 成功信号：每个上述 active/unknown 反例都拒绝 idle；有真实初态完整证据才允许候选 idle。
  结构替身的通过仅证明策略，不能证明实际 Unity 中初始化顺序或加载行为。
- 生成内容仅在新的 .codex-artifacts/task365-* 子目录；自有临时进程/目录由 harness 清理，
  原始失败和哈希保留。无后台服务、回调注册、用户/机器配置或测试包安装。
- 拒绝条件：需要伪造初态、只延迟几个 tick 就宣称初始化完成、忽略未知版本、改变测试流程，
  或放宽“没有测试活动”语义才能通过。此时保持 unknown 并报告具体缺口。
- 实际 Unity/目标包验收不包含在这个 POC 中；若需要，将另列具体影响和证据条件。

## Result / Next

筛选完成；没有测试状态修复、测试通过或 READY 声明。建议明确选择是否接受内部版本适配
这一支持路线，再执行上述离线 POC。技术筛选技能的审批条款与本轮支持方式变化已告知用户。

[来源摘录与哈希](../../.codex-artifacts/task365-test-state-screening-20261117/sources.json)。
