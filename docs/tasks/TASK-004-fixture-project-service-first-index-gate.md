# TASK-004: Fixture Project Service First Index Gate

## Status

DONE

- Active actor: `resdb.verifier.standard`
- Dispatch: user-authorized focused verification; no Coder participation

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.standard
- Selection reason: bounded, user-authorized Unity control-plane/runtime observation; no implementation change is planned.

## Objective

验证已初始化的项目控制面能通过可见 Unity Window 发起一次小规模 First Full Index，并在不触碰 legacy Snapshot Build 的前提下完成 Project Service、Index Worker、generation publication 和基础数据库证据的闭环。

## Scope

- 使用人工已经打开且已连接的目标项目级 Unity MCP。
- 只使用 `Tools > Unity ResDB > Project Control` 的 0.3 external Project Service 入口。
- 在既有受控 fixture 范围内执行一次小规模 `First Full Index`。
- 观察 request/claim、Project Service/Worker 生命周期、terminal result、`valid_complete` generation、publication receipt、SQLite integrity 和清理状态。
- 记录一次 focused 运行的耗时、Console 错误和生成证据归属。

## Constraints

- 必须先取得 User 对本次 Index 入口点击的明确授权；没有授权时只做只读前置检查。
- Coder 和 Verifier 不主动启动 Unity、不创建 Unity 工程，也不在后台启动 Unity、BatchMode 或其他 Unity 验证进程。
- 只使用人工已经打开且可用、并能精确识别目标项目的项目级 Unity MCP；不可用、断开或无法识别时立即通知用户，保持 `BLOCKED`，不得自行启动、重连、重新配置或探测其他端点。
- 不打开、点击或激活 legacy `Snapshot Build`，不调用 AssetDatabase producer。
- 不修改源文件、Package、ProjectSettings、MCP 配置或用户级配置；不修改原始资源文件。
- 不扫描或清理完整的 `Library/ResDB`；只读取本次任务明确产生的 bounded request/claim/ack/status/result/receipt/active-generation 文件。
- 不执行全量回归、容量测试、性能矩阵、大型资源读取、外部工程扫描或第二次 First Full Index。
- 发生失败、取消、超时或证据不一致时，停止后续动作并保留现场；不得重试、删除证据或静默退回 legacy/普通 Parser 路径。
- Git 操作仅做最小状态确认，不提交、不暂存任务外文件。
- 不查询 AIServer Memory 或 Wiki，除非 User 为本任务明确要求。

## Non-goals

- 不实现或修改 Project Service、Index Worker、Parser、Provider、Aggregator、SQLite 或 Unity Window 代码。
- 不验证自动 Watcher/增量维护、Pause/Resume/Cancel、恢复重启、性能预算或大型场景策略。
- 不验证 Snapshot Build、legacy producer、MCP 查询工具或外部消费者工程。

## Acceptance Criteria

- [ ] MCP 精确绑定目标 fixture 项目，项目 identity、configuration 和 active profile 可读且无错误。
- [ ] User 明确授权后，仅通过 Project Control 提交一个 project-bound `full_index` 请求；request、claim、ack 的 command/job identity、authority、configuration hash 和 project identity 一致。
- [ ] Project Service 与 Index Worker 遵守单服务/单 Worker 生命周期；运行期间没有重复 claim、第二个 Worker 或越权 legacy producer。
- [ ] 成功路径发布一个与本次 job/configuration 绑定的 `valid_complete` generation，active pointer、terminal result、publication receipt 和 SQLite integrity 证据彼此一致。
- [ ] 终态后没有本次任务遗留的 claim/temporary publication 文件；任何失败或取消都保持旧 active generation，不产生部分发布。
- [ ] 测试前后 Console 无 UnityResDB 相关错误，生成证据均归属于当前 fixture 项目的 `Library/ResDB`。

## Verification

- Exact entry: `Tools > Unity ResDB > Project Control`，先做一次只读状态记录；经 User 授权后点击一次 `First Full Index`（或窗口中等价的 `full_index` 入口），再读取本次 bounded control/result/publication artifacts。
- Expected duration: `<= 10 minutes`; 若预计或实际超过 10 分钟，先通知 User 并停止启动任何后续检查。
- Adjacent regression suite: `none`；本任务只做一次 focused gate，不运行普通 Package 全套或容量套件。
- 不调用 MCP 写入/索引工具，不启动第二个 Unity/MCP 实例，不重复运行。

## Result

Verifier 追加精确绑定、授权动作、生命周期、generation/receipt/SQLite、清理、Console、耗时、原始错误和剩余风险；若无法满足前置条件，明确记录 `BLOCKED`，不以近似证据替代。

### Verifier run: 2026-09-03

- Verdict: `FAIL` for the frozen evidence gate。Project Control `full_index` 实际成功发布了一个完整 generation，但瞬时 external request/claim 与运行中无重复 Worker 没有被直接观察；此外本次 Worker terminal result 使用 `resdb-index-worker-result-v2`，与当前 checkout 源码声明的现行 v3 schema 不一致。这些证据缺口不能由成功终态近似替代。
- Reviewed HEAD: `3ff9fe35f4918d33dc701cf944df672ea51ce83e`。
- MCP binding and Editor preflight: `PASS`。显式选择 `FixtureProject@b2b34e7c28dc27fc`；MCP 报告 project root `G:/RiceProgram/UnityResDB-clean/FixtureProject`、Unity `2022.3.47f1`、非 BatchMode、Edit Mode idle、无编译/刷新/测试且 `ready_for_tools=true`。
- Project identity and profile: `PASS`。Project ID `e0689d55-f61d-4146-8128-39db019c928d`，instance ID `d3e905d598dfb799fadc68c452525b7644649471a8d871ec86186cceab03ab5c`，configuration hash `294f6cd4649bf41420a4266392f839c0b52568bc1c85ba7f006e3fc3fc495236`；active profile `development_validation/v1`，profile hash `f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9`，activation epoch `1`。configuration/profile/status/request error 均为空。
- Preflight control state: `PASS`。Project Service 为 `idle/complete`、`paused=false`、`dirty=false`，没有 pending `index.request`、`index.claim`、run-control 或 cancel。由于 fixture 已有完整 generation，Project Control 按钮实际显示 `Full Rebuild`；任务卡允许它作为等价 `full_index` 入口。
- User confirmation and action count: User 在动作前明确回复 `确认`，随后按要求在 Project Control 手动点击一次并回复 `以点击`（按上下文记录为“已点击”）。Computer Use 未暴露可定位的 Unity 原生窗口，因此 Verifier 没有用 UI 自动化代点，也没有调用 MCP 写入/索引工具、内部 Enqueue、legacy Snapshot Build 或第二次入口。
- Terminal command: `PASS`。新 `index.ack.json` 记录 `command=full_index`、command ID `48de119a-1024-46d4-9413-cc3dedcb2ce5`、`disposition=published`、完成时间 `2026-09-03T07:01:37Z`，并精确绑定上述 project/instance/config/package identity；error code/message 为空。它确定性映射到唯一 job `job-48de119a102446d49413cc3dedcb2ce5`。
- Request/claim lifecycle: `FAIL` for direct evidence。第一次点击后读取时 external request 和 claim 已被终态收敛删除，只保留 ack；因此无法直接逐字段核对 request、claim、ack，也无法直接证明 claim 生命周期中从未出现重复 claim。终态 absence 是正确清理证据，但不能替代任务卡要求的瞬时 observation。
- Worker request: `PASS`。唯一 job request 为 `resdb-index-worker-request-v3`，generation `f4385048-ef4c-4f66-8d6a-340ccc5c61b3`，plan `mode=full/reasons=[manual_full]`，Manifest receipt `complete=true`、`11/11` records；source root 仅为当前 fixture 的 `Assets`。Manifest `scope.settings_hash` 与 project configuration hash 一致，attempt settings project ID 与 execution profile `development_validation/v1` identity 一致。
- Service/Worker lifecycle: `PARTIAL`。job status 记录单一 launch ID `f833deaa-bedc-4125-bbda-30ff2d71fe00`、Worker PID `37268`、`phase=completed`、`11/11` records、heartbeat sequence `22`、未请求取消；结果记录 maximum parser concurrency `2`、单一 Aggregator writer loop/connection、zero backpressure。终态 Worker PID 已退出；仅观察到一个 Project Service owner（PID `22268`，launch ID `41d30adb-66e8-4409-8b76-ad44486b2b8a`）。未发现第二个 job 或错误，但未覆盖瞬时运行全区间，故不把 absence 推断成完整唯一性证明。
- Worker terminal result: functional `PASS`, schema risk retained。`job-...result.json` 记录 `state=published`、`published=true`、`candidate_status=valid_complete`、`11/11/11` manifest/indexed/processed records、`11` identities、`4` Provider attempts、`21` facts、`1070 ms` elapsed、无 failure、fallback `0`、v4 summary `complete=true`。文件 schema 为 `resdb-index-worker-result-v2`；当前 checkout 的 `IndexWorkerResult.ExpectedSchema` 为 v3、v2 仅列为 previous schema，因此本次运行不能证明当前 v3 runtime artifact 已部署。
- Generation/publication: `PASS` for the command's immutable generation。terminal result 的 `active_generation_after`、首次运行后 active pointer 和 generation manifest 均为 `f4385048-ef4c-4f66-8d6a-340ccc5c61b3`；manifest 为 `unity-resdb-external-generation-v1`、`candidate_status=valid_complete`、database bytes `81920`、database SHA-256 `c30c2bf115e6f1df7e8376892da0d685b06b74a8f94cb390b9e0eb1d8c945c25`。实际 `resdb.sqlite` 长度与 SHA-256 完全一致，publication marker 内容为 `unity-resdb-external-generation-v1`。
- SQLite integrity: `PASS`。以只读 immutable URI 打开该 81,920-byte database；`PRAGMA integrity_check` 返回唯一结果 `ok`（补充 `quick_check` 同为 `ok`）。
- Post-publication convergence: 在 full-index ack 后，既有自动 reconcile 随即运行并把当前 active pointer 推进到 `c7502986-3941-4549-ba69-db98ad71e829`；Project Service 最终回到 `idle/complete`、`dirty=false`。这不是第二次人工点击，也不是 legacy producer；本任务不验收自动 Watcher，但该推进意味着最终时点 active pointer 已不再指向本次 full-index generation。本次 `f438...` generation 仍保持不可变且可验证。
- Cleanup: `PASS` for the bounded job。external index request/claim 均不存在；本 job 的 staging directory 不存在；publication staging immediate entry count 为 `0`；Worker stdout/stderr 不存在；Worker PID 已退出。未删除、清理或重试任何证据。
- Console: `PASS`。运行前与运行后各一次只读 Error 查询均返回原始结果 `Retrieved 0 log entries.`；UnityResDB 相关 Console 错误为 `无`。
- Git/protected state: `PASS`。开始与结束的短 Git 状态路径集合一致，staging 为空；本任务只更新 TASK-004。未修改源码、Package、ProjectSettings、MCP/用户配置或资源，未提交/暂存 Git，未运行测试、全量回归、容量/性能任务、外部工程扫描或完整 `Library/ResDB` 扫描。
- Elapsed: index Worker 报告 `1.070s`；任务墙钟 `14m32s`（`14:50:50` 至 `15:05:22`，Asia/Shanghai），其中包含等待 User 确认和手动点击。超过 10 分钟后已通知 User，未启动扩展或相邻检查，只完成已开始的固定 artifact、SQLite、Console 与 Git 收束。
- Original observer errors while the subsequent automatic reconcile held locks: `The process cannot access the file '...\\index-worker-launch.lock' because it is being used by another process.`；`The process cannot access the file '...\\index-worker.lock' because it is being used by another process.`。这些是只读 hash/content 尝试遇到的共享拒绝，不是 Unity Console 或 Worker terminal error；未重试读取锁内容。
- Remaining risks: external request/claim 和完整运行区间唯一性缺少直接证据；当前部署 Worker 仍产出 result-v2，未证明 checkout 的 result-v3 runtime；自动 reconcile 会在 terminal ack 后快速推进 active pointer，后续 Gate 需要冻结可观察窗口或使用不改变生产语义的持久 receipt，不能依赖人工点击后的轮询碰运气。

## Planner decision: 2026-09-03

- Functional disposition: 接受本次 Project Control `full_index` 的功能路径为成功，但保留冻结 Gate 的 `FAIL`；成功终态不能替代缺失的 lifecycle 证据。
- Runtime disposition: 当前 checkout 已要求 `resdb-index-worker-result-v3`，本次 v2 来自较旧的已部署 runtime，不需要把源码降回 v2，也不单独进行一次临时重部署。
- Follow-up order: 先由 `TASK-005` 增加持久、可恢复、bounded 的 external index lifecycle evidence，并在终态绑定现行 result-v3；完成代码与 focused contracts 后，再建立一次独立的 runtime 部署与 TASK-004 focused recheck。这样只需要一次新部署和一次新 Full Rebuild。
- Safety: 在 TASK-005 完成、部署切片另行获批且目标 runtime 重新加载前，不重复 Full Rebuild，不启动 legacy Snapshot Build，也不启动其他运行 Gate。

## Next

- Completed: `TASK-004` focused run 已执行；`full_index` 功能成功并留下可验证的 `valid_complete` generation，但冻结证据 Gate 因瞬时 lifecycle observation 缺口与 result-v2/v3 runtime 偏移判为 `FAIL`。
- Next actor: Coder
- Next action: 执行 `TASK-005`，只实现和验证持久 lifecycle evidence；不部署 Fixture runtime，不运行 Unity 或 Full Rebuild。
