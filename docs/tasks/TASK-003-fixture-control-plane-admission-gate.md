# TASK-003: Fixture Control-Plane Admission Gate

## Status

DONE

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.standard
- Selection reason: read-only control-plane acceptance with a bounded scope

## Objective

确认已打开的 `FixtureProject` 能正确展示 UnityResDB 的项目控制状态、执行 Profile、激活状态和 Snapshot Build 运行门，为后续小规模索引构建建立入口基线。

## Scope

- 绑定人工已经打开且已连接的 `FixtureProject` Unity MCP。
- 只读检查 `Project Control` 窗口。
- 只读检查 `Snapshot Build` 窗口。
- 核对 project identity、active profile、run gate、activation、当前 phase 和 publication 状态。
- 检查 Console 错误数。

## Constraints

- Coder 和 Verifier 不主动启动 Unity、不创建 Unity 工程，也不在后台启动 Unity、BatchMode 或其他 Unity 验证进程。
- 只使用人工已经打开且已可用的项目级 Unity MCP；不可用、断开或无法识别目标工程时，立即通知用户并保持 `BLOCKED`，不自行启动、重连、重新配置或探测其他端点。
- 不点击 `Activate`、`Start`、`Rebuild`、`Pause`、`Resume`、`Checkpoint` 或 `Deactivate`。
- 不修改配置、Package、MCP、ProjectSettings 或源文件。
- 不扫描或清理完整的 `FixtureProject/Library/ResDB`。
- 不执行全量回归、容量测试、性能实验、大型资源读取或外部工程扫描。
- 不提交 Git。

## Non-goals

- 不启动 Snapshot Build 或任何索引构建。
- 不验证 Manifest、Parser/Provider、Aggregator、SQLite staging 或 publication 的运行结果；这些属于后续独立任务。
- 不实现 Relay/Controller 或修改 Profile 映射。

## Acceptance Criteria

- [x] MCP 精确绑定 `FixtureProject`，项目根为当前 checkout 下的工程。
- [x] `Project Control` 窗口可打开并显示可解释的项目 identity、active profile 和 activation 状态。
- [x] `Snapshot Build` 窗口可打开并显示其自身可解释的 legacy run gate、state、phase 和 publication 状态；不要求与 Project Control 的字段相等。
- [x] 两个控制面保持类型、状态源和所有权分离；`Project Control` 不激活 `Snapshot Build` 的 legacy producer。
- [x] Console 中没有 UnityResDB 相关错误。
- [x] 没有源码、配置、Package 或本机保护状态变化。

## Verification

- 精确窗口入口：`Tools > Unity ResDB > Project Control`，只读记录可见状态。
- 精确窗口入口：`Tools > Unity ResDB > Snapshot Build`，只读记录可见状态。
- 通过项目级 MCP 做一次只读 Console Error 查询。
- 做一次简短 Git 状态检查，仅确认本任务没有新增路径。
- 相邻回归：无。
- 预计耗时小于 10 分钟；若预计或实际超过 10 分钟，按 workflow 通知用户且不启动后续检查。

## Result

Verifier 追加 MCP 绑定、两个窗口状态、Console、耗时、原始错误和剩余风险，并明确下一执行者与动作。

### Verifier run: 2026-09-03

- Verdict: `FAIL`。MCP admission、两个菜单入口、Console 和任务隔离均通过，但两个窗口属于契约明确分离的控制面，无法满足“Snapshot Build 与 Project Control 的 run gate、state、phase 和 publication 状态一致”这一验收项。
- Reviewed HEAD: `3ff9fe35f4918d33dc701cf944df672ea51ce83e`。
- MCP binding: `PASS`。在两个已连接实例中显式选择 `FixtureProject@b2b34e7c28dc27fc`；项目资源报告 `projectRoot=G:/RiceProgram/UnityResDB-clean/FixtureProject`、`projectName=FixtureProject`、Unity `2022.3.47f1`、`is_batch_mode=false`、Edit Mode idle、未编译、未刷新、未运行测试且 `ready_for_tools=true`。
- Project Control: `PASS` for its own visible control state。精确菜单 `Tools/Unity ResDB/Project Control` 执行成功，窗口类型为 `RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectWindow`，标题为 `Unity ResDB`，Setup tab 已打开。可见/对应只读状态为：project root `G:\RiceProgram\UnityResDB-clean\FixtureProject`，project ID `e0689d55-f61d-4146-8128-39db019c928d`，configuration `Initialized`；active profile `development_validation/v1`，activation epoch `1`，queued `None`，applying `None`，last result `Activated`；Project Service `idle`，Worker `complete`，active generation `726959e6-fedf-42cf-a300-26d4825ba9b9`，paused `No`。configuration/profile/status error 均为空。
- Snapshot Build: `PASS` for opening and recording, `FAIL` for the required cross-window consistency。精确菜单 `Tools/Unity ResDB/Snapshot Build` 执行成功，窗口类型为 `RiceWithoutIce.UnityResDB.Editor.UnityResDBBuildWindow`，标题为 `ResDB Build`。窗口状态为：Mode `Snapshot`，Activation `Inactive`，Run gate `Open`，State `Dormant`，Phase `None`，Publication `None`，Publication units `0`，Processed units `0`，Reconcile state `Dormant`；Last error 与 Last invalidation reason 均为空。
- Control-plane consistency: `FAIL`。`docs/contracts/unity-window-control-v1.md` 的 Legacy separation 明确规定 0.2 AssetDatabase Snapshot Build 与 0.3 Project Control 使用独立类型和路径，Project Control 不激活旧 producer。Project Control 展示的是外部 Project Service/profile 状态，Snapshot Build 展示的是旧 `UnityResDBEditorBootstrap` 状态；当前前者已有 active generation 且 Worker `complete`，后者仍为 `Inactive/Dormant/None`。这些字段不是同一状态源，不能作为一致状态通过验收。
- Console Error: `PASS`。按任务要求执行一次只读 Error 查询，原始结果为 `Retrieved 0 log entries.`，UnityResDB 相关错误为 `无`。
- Protected state: `PASS`。开始与结束的短 Git 状态路径集合一致；staging 为空。本次只修改此任务卡，未新增源码、配置、Package、ProjectSettings 或本机保护状态路径；未启动/创建/关闭/重连/配置 Unity 或 MCP，未运行 Build、Fixture Tests、回归、容量或性能任务，也未扫描 `Library/ResDB`。
- Elapsed: `4m58s`（`14:20:24` 至 `14:25:22`，Asia/Shanghai），未超过 10 分钟阈值。
- Original MCP routing message before explicit binding: `Multiple Unity instances are connected. Call set_active_instance with Name@hash from mcpforunity://instances. Available instances: ['FixtureProject@b2b34e7c28dc27fc', 'Unity@d5f3526ad084b740'].` 显式绑定后未再出现错误。
- Remaining risk: 当前任务卡把两个刻意隔离的控制面写成同一状态一致性 Gate，后续若直接据此推进 Snapshot Build Gate，可能混淆 0.3 外部 Project Service 与 0.2 legacy producer 的 activation/run-state 所有权。未运行任何后续检查来消除此风险。

## Planner decision: 2026-09-03

- Decision: 接受原始 `FAIL` 作为任务验收条件与冻结合同之间的冲突，不归因于实现缺陷，也不派发 Coder 修复。
- Contract basis: `docs/contracts/unity-window-control-v1.md` 的 Legacy separation 明确规定 Project Control 与 legacy Snapshot Build 使用独立类型、路径和状态源；前者不得激活后者。
- Acceptance revision: 退役“两个窗口的 run gate、state、phase 和 publication 必须一致”这一跨窗口条件，改为分别验证两个窗口可观察且自洽，并验证两者的所有权、类型和路径保持分离。
- Evidence disposition: 保留上方 Verifier `FAIL` 原文作为不可变历史证据；本任务按修订后的 admission/control-plane 范围完成。不得把 Project Control 的 active profile 或 active generation 解释为 Snapshot Build 已激活。
- Follow-up: First Full Index 进入独立的 `TASK-004`；不得借此决策启动 legacy Snapshot Build。

## Next

- Actor: User
- Action: 决定是否将 `TASK-004` 交给 `resdb.verifier.standard`，并在测试前明确授权一次可控的 First Full Index。
