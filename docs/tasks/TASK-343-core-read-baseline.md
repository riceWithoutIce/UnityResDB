# TASK-343: Core stored Base read baseline

## Status

PASS_STORED_BASE_READ_BASELINE — 现场八次核心只读调用完成；结论仅限 stored Base 响应一致性，保留 observation_gap。

- Parent task / authorized stage: TASK-342 核心路线收口后的已授权核心只读基线。

## Execution Profiles

- Execution mode: subagent（本地文档准备与独立只读复核）。
- Coder: resdb.coder.standard；Verifier: resdb.verifier.standard。
- Reasoning: inherit main session at each role's dispatch；不由 standard 推断等级。
- Selection reason: 两文档有界准备；现场由用户已创建、已加载正式工具的目标会话执行，是必要能力路由，不新建会话、不重新注册。当前源码会话未加载 `unity_resdb`，不得替代调用。

## Objective

在目标 `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`、Unity `2022.3.62f3` 上，取得正式五工具的 stored Base 读取及有界响应一致性证据。执行结果不得扩称源对照完整性、整工程、Ready/profile 复核、freshness、E4、Full 或性能验收。

## Scope

- 本地唯一写入位置：本卡与 `docs/ENGINEERING_PLAN.md` 开头进展段；保留所有已有改动。
- 现场只用正式 `resdb_status`、`res_get_base`、`res_search_base`、`res_base_dependencies`、`res_base_references`，加已有 UnityMCP 的身份只读核对。
- 现场执行者拥有新证据目录 `.codex-artifacts/task343-core-read-baseline/attempt-<new>/`；现场才创建，不覆盖旧 attempt。原始证据保留供本任务复核，后续回收由维护者明确决定；不创建进程、连接或临时注册。

## Authorization envelope

- Authorization source: 用户此前允许核心 status/base/search/deps/refs 只读工作，最新“ok 那我们继续”承接该范围；新卡不推导写授权或重复审批。
- Inherited target/effects: 上述唯一目标、stored 只读查询、独立原始证据保存。
- Protected state: 不变更资源、scope/profile、包、manifest、发布数据、Unity/Service 状态或端点。
- Genuinely new effects: none。工具缺失仅报告，不注册、重配或启动替代路径；不自动向其他聊天发送消息。
- Autonomous work: 卡内有界技术选择、证据记录与独立文档复核。缺决定性身份或能力时停止受影响操作并报告。
- Live attempts: 下列至多八次串行核心调用是 AI 选择的本次有界计划，不是新增用户限额或无限重试授权；首异常关闭当前 attempt，保留原始首错，不重试/重连。

## Constraints

- 用户关闭 Custom Tools 路线：不注册/启用 `resdb_automation_v1`，不操作 Enable/Disable All、Reconfigure Clients、Custom Tools，不排查注册同步。可选包保持 dormant owned candidate，删除另立任务。
- 禁止 Full、Recovery、scope/profile 修改、资源修改、包删除、manifest 回滚、Unity/Service 启动或重启、端点切换。HTTP 502 或任一错误立即停止，不恢复历史 STOP。
- Coder 为唯一写入者；Verifier 只读稳定 Result。本地不调用 Unity/Service/MCP、产品查询，不运行测试或启动验证进程。

## Non-goals

不创建样本、扩大 scope、追 cursor、递归查图或做负向 freshness 测试；不为 stored 读取修复 observation gap。

## Acceptance Criteria

- [x] 可直接转发的身份核对、串行参数、停止及证据规则完整，未伪称现场执行。
- [x] 历史结果、用户报告和本地主动核对证据分开；限制及下一执行者明确。
- [x] 现场按下列计划保存原始证据，给出仅针对 stored 读取的一致性结论。

## Gate Classification

- Functional hard gates: 身份不符、工具错误、已发布 generation/coverage 不一致或有证据的响应矛盾，停止并报告原始事实。
- External prerequisites: 目标会话已有精确五工具、用户已打开的目标工程与可识别的已有 UnityMCP；不可用只阻塞现场操作，不重配置。
- Evidence warnings: 已知 freshness `unavailable/observation_gap` 不算本轮 stored 基线新失败；缺类型/非空关系或截断页导致 PARTIAL/未证明。
- 当前 Functional verdict: PASS_STORED_BASE_READ_BASELINE；Evidence status: COMPLETE_FOR_BOUNDED_PLAN。freshness、Ready/profile、源对照与整工程不在此结论内。

## Verification

### 现场前置身份核对

确认正式命名空间精确暴露上述五工具。从最新 UnityMCP instances 列表选择完整目标，再依次读取 `editor/state`、`project/info`，核对完整路径、Unity 版本及 idle；任何错误/身份不符立即停止。每次从最新列表取得实例身份，不复用瞬时 hash，不把 hash、端点或聊天 ID 固化到卡。必要时交叉核对目标 `ProjectSettings/UnityResDBSettings.json` 与 `Library/ResDB/control/external-v1/project.json` 的 `project_id`；与现场返回身份对应，不以路径猜测身份。

### 串行核心计划（最多八次）

1. `resdb_status`，无参数；保存发布、available、mode、project/instance/config/generation/coverage 与实际 freshness 信息。
2. `res_search_base(query="Assets/ResdbSmoke/", resource_type="Material", limit=10, require_fresh=false)`。
3. 对第 2 步返回首个 GUID 调用 `res_get_base(guid=<GUID>, require_fresh=false)`。
4. `res_search_base(query="Assets/ResdbSmoke/", resource_type="Animation", limit=10, require_fresh=false)`。
5. 对第 4 步返回首个 GUID 调用 `res_get_base(guid=<GUID>, require_fresh=false)`。
6. 从上述 Animation/Material covered GUID 中优先选有 reference facts 者，调用 `res_base_dependencies(guid=<GUID>, limit=10, require_fresh=false)`；均无 facts 则选一个 covered GUID 验证空页。
7. 第 6 步有 fact 时，对其 `target_guid` 调用 `res_base_references(guid=<target_guid>, limit=10, require_fresh=false)`，核对同一事实的 `resource_guid`、`source_path`、`field_path`、`target_guid`、`target_file_id`、`ordinal`。若第 6 步无 fact，则对一个 covered GUID 查 references，只记录空/第一页，不宣称非空闭环。
8. `resdb_status`，无参数，核对首尾身份及已发布 generation/coverage。

某类型无搜索项时跳过该类型 get、停止对应分支并记 PARTIAL；不得创建样本或扩大查询。其他独立分支只在无错误且身份一致时继续。每次核对 project/instance/config/generation/coverage；任何错误或不一致立即结束 attempt，不补齐余下调用、不重试。`has_more=true` 只验首十条；未见对应 fact 时记关系匹配未证明，不武断 FAIL，不追页。反向目标允许不在 Base 内，按实际 `target_in_base` 披露。

每步保存完整入参、原始响应及 tool envelope；structured/text 解析不得丢原文。完整记录 get 的 facts、诊断/deferred 项，一跳的逐字段 FileID/事实多重性，分页 returned_count/has_more/next_cursor 与 freshness/watermark；不把 deferred 或部分页改写成完整覆盖。status 契约不提供工程路径、Ready 或 active profile，缺这些字段不是产品遗漏；以相应身份证据核对，Ready/profile 本轮接口未复核。静态 `watermark_state=not_observed` 不证明 fresh，独立 freshness 仍按 `unavailable/observation_gap` 披露。

- 本地检查：只读核对两文档内容、参数/边界/链接与 Result；不运行产品测试，无相邻回归套件。

## Result

2026-11-13 现场执行完成（以下本地准备记录保留为历史，不覆盖）：从本轮最新 instances 选定完整 ResdbTest_0 实例，editor/state 与 project/info 确认 `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`、Unity `2022.3.62f3`、idle；两份目标身份 JSON 的 project_id 及 external-v1 的 instance_id 与正式 status 返回匹配。精确五工具已暴露。

按卡串行执行 8/8 次核心调用，无错误、HTTP 502、重试、重连或追页。Material/Animation 搜索各 1 项，get 均为 Complete：Material 为 2 facts / 4 null_reference diagnostics / 3 deferred fields；Animation 为 1 fact / 4 null_reference diagnostics / 0 deferred fields，均未创建 enrichment job。选择 Animation 的非空 facts 做 dependencies，返回 1 条；对实际 target_guid 查 references，返回 Material 与 Animation 共 2 条，`target_in_base=false`。依赖与反向同一事实的 resource_guid、source_path、field_path、target_guid、target_file_id、ordinal 六字段完全匹配且多重性保持，两条反向事实也分别匹配两份 get。目标仍为 unresolved，不解释为已解析图。

所有核心响应的 project/instance/config/generation/coverage/mode/publication_state 一致，首尾完整 observed status 相同；搜索与 get identity 相同，text 与 structuredContent 一致。generation 为 `d445e1a3-94cc-4734-af29-c7ae51cf1024`，声明覆盖 `Assets/ResdbSmoke` 的 Material/Animation，complete_count=expected_count=2。四个分页响应均 `has_more=false`、next_cursor=null，returned_count 依次 1/1/1/2。

完整入参、原始工具返回 envelope（原始 text 与 structuredContent 均保留）、身份核对、逐项比较与 SHA-256 清单保存在独立 [现场证据目录](../../.codex-artifacts/task343-core-read-baseline/attempt-20261113T043224Z-67b9963b/Result.md)，机读结果为同目录 verification.json。证据目录归本任务保留，未覆盖旧 attempt。Functional verdict: PASS_STORED_BASE_READ_BASELINE；Evidence status: COMPLETE_FOR_BOUNDED_PLAN。

所有 freshness 仍为 `unavailable/observation_gap`，watermark_state 为 `not_observed`；未证明 fresh，未复核 Ready/profile，不扩称源对照、整工程、E4、Full、性能或发布验收。无产品、资源或配置修改，无 Custom Tools 操作、scope/profile/包/manifest 操作或 Unity/Service 启停；仅保存证据并更新本卡和计划开头进展。

独立只读现场复核 PASS：8 次调用顺序/参数/串行时序、完整 text/structured envelope、身份匹配、首尾及逐响应一致性、事实六字段/FileID/多重性、分页及限制均与原始证据相符；初始 16 项证据 SHA-256 全部匹配。本卡 Result/Next 与计划开头同步准确，无需修正。复核未修改文件、调用产品工具或扩大范围；记录保存在同 attempt 的 independent-review.json。

### 本地准备历史

2026-11-13 本地准备完成，现场待执行，无产品修改或测试。Coder 实际模型 `gpt-6.1-sol`；reasoning 请求原生继承，确切后台 level 不可确认。只新增本卡并更新工程计划开头段；未创建现场证据或调用任何目标工具。

证据分层：TASK-340 安装导入通过、TASK-341 `CLOSED_NO_GO`、TASK-342 `PASS_LOCAL_ONLY` 保持历史原样。用户报告目标无 C# 错误、ResDB Ready、Formal Base、核心 Validate 通过；目标独立会话正式五工具已暴露，status 一次成功（available=true、published、BaseOnly），UnityMCP 已选目标且身份/路径/版本/idle 核对成功。这些均为 USER_REPORTED，未持有完整原始 wire，不作为本轮现场通过证据。主线程另只读核对上述两份目标 JSON 的 project_id 与用户报告一致；此核对不等于产品查询或 Ready/profile/freshness 复核。

本地文档 Functional verdict: PASS；Evidence status: COMPLETE。现场 Functional verdict: INCONCLUSIVE；Evidence status: DEFERRED。无新增运行资源需回收；保留的可选包归原任务 ownership，不能随本卡删除。

独立只读复核 PASS：两文档与正式工具源码一致，参数、身份及 generation/coverage 比较、关系事实字段、分页和证据边界准确；用户报告与本地核对未冒充现场验收，授权及首异常停止规则保持，无必要修正。Verifier 使用 `gpt-6.1-sol`，reasoning 请求原生继承，确切后台 level 不可确认。未执行现场操作或产品测试。

## Next

- Actor: 用户已创建且加载工具的 ResdbTest_0 目标会话。
- Completed: 最新目标身份核对及 8/8 核心 stored Base 只读调用完成，原始证据已保存。
- Next action: 本轮有界现场调用结束，不追加产品调用；后续验收由维护者另定范围。保留 observation_gap 与 Ready/profile 未复核边界，不恢复历史 STOP 或 Custom Tools 路线。
