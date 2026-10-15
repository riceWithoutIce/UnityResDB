# TASK-092 Full Rebuild Failure Attribution and Evidence Contract

状态：DONE

- Parent task：`TASK-090`
- Date：`2026-10-13`
- Active actor：`User/Planner`；Active writer：`none`
- Dispatch status：`verified_pass_with_limits`
- Authorization：用户在任务卡创建后回复“好的 我们继续”，推进已对齐的 Coder 实现、限定验证和随后独立只读 Verifier；不包括真实运行、发布安装、commit 或 push。

## Execution Profiles

- Execution mode：`subagent`
- Coder：`resdb.coder.deep`
- Verifier：`resdb.verifier.deep`
- Model / Reasoning：`gpt-6.1-sol` / `high`
- Selection reason：错误传播、跨进程结果、并发资源上下文和清理结果需要一次连贯实现与稳定快照复核。按当前路由合同使用最小上下文，不继承完整历史。

## 背景

TASK-090 Attempt 2 的真实 ZT Full Rebuild 在 candidate build 阶段失败，结果仅保留 `fast_full_rebuild_failure`。现有证据可以证明失败阶段、运行绑定和 fail-closed publication，但不能区分 I/O、数据无效、资源限制、路由/provider 或其他具体原因。这会阻断后续性能归因和有针对性的修复。

本任务只解决失败根因的分类与可见性，不重新运行 ZT，不改变 Full Rebuild 的解析、路由、写入或发布语义。

## 目标

建立一个稳定、有限、脱敏且可审计的失败归因契约，使每次 Full Rebuild 失败至少能够表达：

- 稳定 failure code 和异常分类；
- 失败阶段；
- 有界错误摘要；
- 失败 route 或逻辑路径（可获得时）；
- source/attempt identity（可获得时）；
- initiating failure 与 cleanup/diagnostic failure 的独立结果。

建议的分类集合：

- `io_failure`
- `data_invalid`
- `resource_failure`
- `route_failure`
- `publication_failure`
- `cancelled`
- `timeout`
- `unclassified_failure`

具体公开 code 应与现有合同和实现保持一致；不得仅通过字符串猜测异常类型。

分类是诊断维度，失败阶段是另一个维度，既有 outcome/reason 仍是终态行为的依据。优先保留现有稳定 code，禁止为了归类将具体 code 全部改写成泛化名称。未知类型必须如实标记 `unclassified_failure`，不得凭耗时、最后进度或消息关键词推测根因。取消和 timeout 不合并。

缺少路径或 identity 的失败允许显式 absent；只从发生失败的真实调用边界取得上下文，不将两个并行 parser 的全局“最后路径”当作失败资源。诊断消息采用可信模板或明确脱敏、有界的摘要，不直接复制任意异常 Message。完整堆栈和资源正文不进入状态或本任务证据。致命进程退出/无法分配内存时不承诺一定能写诊断。

## Frozen implementation paths

仅限 `Packages/com.rice.unity-resdb/` 下：

- `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildCoordinator.cs`、`FastFullRebuildProduction.cs`：失败归因、结果及其生产读写边界。
- 同目录 `SourceEpochWorkerGate.cs`、`SourceEpochProductionWorkerSession.cs`、`IndexWorkerProductionRoutes.cs`、`IndexWorkerRuntime.cs`：仅传递真实失败上下文和已有清理证据，不改变执行算法。
- 同目录 `ProductionProjectService.cs`、`ExternalControlAdapter.cs`：仅结果消费/ack 所需最小接线；不扩大到 Editor UI 重设计。
- 同目录一个独立生产诊断模型/codec 和 Harness-only `FullRebuildFailureAttributionContractTests.cs`，以及 `Program.cs`/`Run-Contract-Tests.ps1` 的 selector 接线与必要 source snapshot 输入。
- `docs/contracts/fast-full-rebuild-v2.md` 的直接诊断契约、此卡 append-only Results 及 roadmap 记录。

如必须跨出上述范围或改变正常用户行为、publication/outcome 语义，先交回 Planner，不自行扩展。

## 允许范围

- 修改 Full Rebuild coordinator/result/evidence 的失败归因和序列化边界；
- 增加 bounded、脱敏、append-only 的失败证据字段；
- 增加 deterministic fixtures，覆盖分类映射、路径/route 归因和 cleanup failure 不覆盖 initiating reason；
- 保留既有 `published=false`、active generation 不变和 candidate cleanup 的 fail-closed 语义；
- 开发阶段不引入旧结果迁移或旧队列兼容；新增诊断使用明确版本/字段边界，历史证据不改写，不伪造历史失败原因。

## 明确不在范围内

- 不修改 YAML/Meta 解析器、provider route、aggregator、SQLite 写入、commit 策略或并发度；
- 不修复 TASK-090 的端到端耗时；
- 不重新运行真实 ZT Full Rebuild；
- 不启动 Unity、Unity MCP、Runtime、Index 或 Dataset capture；
- 不读取私有资源正文，不把完整异常堆栈或资源正文写入状态文件；
- 不处理 Editor 状态文件 `FileNotFoundException` 竞争问题。该问题单独记录为状态读取可靠性任务；
- 不 stage、commit、push，也不清理既有受保护状态或历史证据。

## 验收边界

1. 最小状态检查后保存任务相关修改前后绑定，重新计算 source snapshot，并记录精确 changed files；保留已有 dirty/protected 状态。
2. 使用既有验证 wrapper 执行一次串行 locked restore / Release win-x64 build / focused chain。Harness 与 production 真实图各 restore/build 一次，不自行额外重复。任一步失败立即停止并记录 PARTIAL；不自动开启新 Attempt。
3. focused selector 必须覆盖：
   - 每个稳定失败分类；
   - 未分类异常的兜底映射；
   - 有界/脱敏消息；
   - initiating reason 保留；
   - cleanup/diagnostic failure 不覆盖 initiating reason；
   - 发布前 failed/cancelled/timeout 不产生成功 publication proof；发布后错误保留新 active generation，遵循既有“索引已生效，任务待恢复”语义。
4. 只读 Verifier 仅复核本任务 findings 及紧邻回归；不得扩展为真实运行或性能验收。
5. 生成不可变 Coder Result、Verifier Result 和 evidence receipt；保留所有历史 Attempt。

精确入口（本任务增加 selector）：

`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-failure-attribution -RunId task092-initial-20261013 -HardTimeoutSeconds 600`

该 selector 运行新 focused fixtures，并仅运行一套相邻 `FullRebuildRunControlClosureContractTests`。优先复用真实生产入口注入错误，至少证明 coordinator -> Worker result codec -> Service/ack 的消费链保留错误，不用纯分类函数测试代替接线验证。新测试及 selector dispatch 保持 Harness-only，production 图不能引用测试类。使用既有 project-service owned validation root 和 evidence/cleanup wrapper，不建立新框架。

开发自检与冻结验收分开：在本任务授权的累计开发预算内，Coder 可修正普通编译、局部接线和 fixture 构造错误并重跑受影响的 build/self-check；每次失败仍追加不可变 receipt，不得重置预算、弱化断言或扩大范围。Attempt 2 的 `success` 残留引用属于此类普通编译错误，不另设人工授权门。语义冲突、行为正确性失败、ownership/source drift/evidence/cleanup/环境恢复失败、预算耗尽或范围变化才返回 User/Planner。

源码稳定后执行一次冻结验收链，硬上限 600 秒：Harness/Production locked restore、Release build、focused selector 和一个相邻 suite。冻结链首个失败即停；不在同一链内通过修源码继续，不重跑性能或真实工程。使用 process/child-only toolchain 环境，不写 User/Machine 环境变量或持久 PATH；不调整依赖/lock。wrapper 完整成功且 writer 已释放后，自动交独立只读 Verifier，无重复 build/selector 或性能运行。父 Planner 等待终态，不审核正在修改的源码。

## 成功标准

- 同一异常在 focused fixtures 中映射到稳定且可审计的分类；
- 结果包含有界诊断信息，且不泄露资源正文或无界堆栈；
- cleanup 失败不会替换 initiating failure；
- 既有成功、取消、超时、发布失败和 fail-closed 语义没有紧邻回归；
- 真实 ZT 重跑仍标记为后续单独准入门，不因本任务通过而自动执行。

## 当前证据

- TASK-090 Attempt 2 terminal snapshot：`.codex-artifacts/task090/attempt2-20261013/terminal-evidence/snapshot.json`
- TASK-090 Attempt 2 analysis：`.codex-artifacts/task090/attempt2-20261013/terminal-analysis.json`
- TASK-090 任务卡：`docs/tasks/TASK-090-zt-full-rebuild-acceptance.md`

## 当前状态与交接

- 状态：DONE（冻结源码/生成验收）
- Active actor：User/Planner；Active writer：none
- Next action：对齐 TASK-090 后续发布/安装及真实运行准入；本卡不授权这些操作。
- Development allowance：已结束；无额外开发 self-check，唯一冻结链 39,089ms 完成。
- Stage B、真实 ZT、Full Rebuild 性能和发布验收：NOT AUTHORIZED

## Coder Result — Initial attempt, 2026-10-13

- Actor：`resdb.coder.deep`；implementation stable，writer released。
- Functional verdict：FAIL；Evidence status：PARTIAL；current task status：BLOCKED，等待 User/Planner 决定限定修复与新验证授权。不得自动准入 Verifier。
- Implementation：新增 `full_rebuild_failure_attribution_v1`，保留 terminal reason；已接入 coordinator、真实 route exception boundary、gate cleanup evidence、Worker canonical result、Service safe status/ack。未知异常保持 unclassified，摘要固定模板，路径来自实际失败调用边界；Harness-only 15 fixtures 与 selector 接线完成。
- Changed files：`Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/` 下 `FastFullRebuildCoordinator.cs`、`FastFullRebuildProduction.cs`、`SourceEpochWorkerGate.cs`、`SourceEpochProductionWorkerSession.cs`、`IndexWorkerProductionRoutes.cs`、`ExternalControlAdapter.cs`、`Program.cs`、新增 `FullRebuildFailureAttribution.cs`、新增 `FullRebuildFailureAttributionContractTests.cs`；`Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`；`docs/contracts/fast-full-rebuild-v2.md`；本卡及 `docs/ROADMAP.md` append-only Result。另保存本任务 `.codex-artifacts/task092/initial-20261013/before.json`、`coder-result.json`；具体文件 SHA256 在 result。未改 `IndexWorkerRuntime.cs`、`ProductionProjectService.cs`、csproj、lock、环境或受保护状态。
- Exact one-shot command：`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-failure-attribution -RunId task092-initial-20261013 -HardTimeoutSeconds 600`；exit 1；elapsed 43,780 ms。首次失败后停止，无源码修复和重跑。
- Harness locked restore / Release win-x64 build：exit 0 / 0，一次；图为 ProjectService、StableReader、FactAggregator、UnityYamlProvider.Poc、UnityYamlProvider.Harness。Production locked restore / Sidecar Release win-x64 build：exit 0 / 0，一次；真实图为 Sidecar、ProjectService、StableReader、FactAggregator、UnityYamlProvider.Poc；`ResDBValidationHarness=false`；独立输出 isolation 校验通过。两图均未观察到 warning/error。
- Primary：expected 15，executed 10，9 PASS / 1 FAIL。PASS：`io_failure_coordinator_worker_codec_service_ack`、`data_invalid_coordinator_worker_codec_service_ack`、`resource_failure_coordinator_worker_codec_service_ack`、`route_failure_coordinator_worker_codec_service_ack`、`publication_failure_coordinator_worker_codec_service_ack`、`cancelled_coordinator_worker_codec_service_ack`、`timeout_coordinator_worker_codec_service_ack`、`unknown_exception_remains_unclassified`、`cleanup_failure_preserves_initiating_reason`。这些 fixtures 从真实 coordinator 注入异常，经 canonical Worker result 两次读回，交真实 Service adapter 完成 ack/lifecycle；结果 hash 绑定通过。
- First failure：`diagnostic_failure_preserves_initiating_reason`，`Secondary diagnostic failure was not retained.`。原因为新增 secondary retention 在首次不可变 Fast terminal 写入后再次调用 create-new `WriteFastResult`；`WriteCanonical` 的既有 `replace=false` 拒绝第二次写入，该写入错误被吞掉，原 initiating terminal 保留而 secondary 消失。修复必须将诊断收集/闭合放在首次不可变 terminal 落盘之前，保留既有结果和 publication 语义；本次没有擅自启用替换。
- Remaining primary NOT RUN：`bounded_summary_codec_rejects_raw_body`、`concurrent_exception_context_is_not_last_path`、`stop_budget_timeout_is_distinct_from_cancel`、`post_commit_failure_keeps_active_generation_for_recovery`、`success_has_no_initiating_failure`。相邻 `FullRebuildRunControlClosureContractTests` expected 10 / executed 0，NOT RUN。
- Source binding：before `65d29672b89185b2c2ea92a9f11bcdaad6d180c241a58be9e69b70305f496862`；tested/after `6da0319d26360e70559ba41deb3d3fb90209749a5c9060d557e0f2917fec8faf`；HEAD `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`。wrapper 后重算相同，没有验证后源码修改。
- Immutable receipt：`.codex-artifacts/unityresdb-validation/evidence/project-service/task092-initial-20261013/result.json`；SHA256 `54a43aef73ff5c0c74dced22192c9f351a0209ef17b73b8ee520e28a485ad969`。status `failure`，cleanup `removed` / error `none`，本 run root 已移除；persistent environment `unchanged`。历史证据和既有 dirty state 保留。
- NOT RUN：独立 Verifier、余下 fixtures、相邻 suite、Unity/MCP、真实 Runtime deploy/install/activation、私有 Assets/Dataset 读取、ZT rerun、性能及真实发布验收；无 git add/commit/push。

Completed: 实现稳定，唯一验证在 secondary diagnostic persistence fixture 失败后停止，失败证据与 Result 已保存，writer released。
Next actor: User/Planner
Next action: 决定仅该诊断持久化修复及新单次验证授权；完整成功前不启动 Verifier。

## Coder Result — Attempt 2, 2026-10-13

- Actor：`resdb.coder.deep`；本次源码停止修改，writer released。此前 Initial attempt Result 与 receipt 保持不可变；本 Result 是独立追加记录，覆盖当前交接状态。
- Functional verdict：FAIL；Evidence status：PARTIAL；current task status：BLOCKED。Next actor：User/Planner；Verifier 未准入。
- Authorization：User 仅授权将 secondary diagnostic state 收集/合并提前到首次不可变 Fast result 写入之前，并执行一次新限定验证；不启用 `replace=true`，不改变 initiating reason、outcome/publication 或 cleanup 语义。
- Attempt 2 implementation delta：只修改 `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`，新增 canonical `FastResultSha256`，调整 `WriteTerminalResultAndCandidateDiagnostics` 为先计算 hash、在内存中收集 secondary diagnostic failure、最后只写入一次 Fast result。该实现尚未通过编译/行为验收。
- Exact one-shot command：`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-failure-attribution -RunId task092-attempt2-20261013 -HardTimeoutSeconds 600`；wrapper exit 1；elapsed 18,171 ms。首次失败后停止，没有自动修复或重跑。
- Harness locked restore：PASS；Harness Release win-x64 build：FAIL。First failure：`FastFullRebuildProduction.cs(634,18): CS0103: 当前上下文中不存在名称“success”`。归因：局部变量已改名为 `diagnosticsPublished`，条件仍使用 `if (!success)`。这是本次编译阶段失败，不能视为原 secondary diagnostic fixture 已闭合。
- Production locked restore/build：NOT RUN。Focused failure-attribution selector：expected 15 / executed 0，NOT RUN。相邻 `FullRebuildRunControlClosureContractTests`：expected 10 / executed 0，NOT RUN。
- Source binding：Attempt 2 receipt source snapshot `52ec966678cc328822b5c48c3fbb967fe176daa14399bd9190e3e79ea9c73e0e`；changed source file SHA256 `637c329c4baeda1545da8dff223693f3d5575fce5264ca7f96cb29d57a6083ff`，收尾时只读重算一致，没有验证后源码修改。
- Immutable wrapper receipt：`.codex-artifacts/unityresdb-validation/evidence/project-service/task092-attempt2-20261013/result.json`；SHA256 `8c148d5c59bc3fb2d1c3f2c5a8f53843bde16389a285fabcc19a817651073104`。status `failure`，cleanup `removed` / error `none`；本 run root 已由 wrapper 清理；persistent environment `unchanged`。Receipt 的 `original_error` 为 `dotnet failed with exit code 1.`；精确 CS0103 来自该次命令输出及当前源码核对，并非 receipt 中保留的编译日志。
- Evidence note：`.codex-artifacts/task092/attempt2-20261013/coder-result.json`；本卡与 roadmap 仅追加本次记录。历史 Attempts 和既有 dirty/protected 状态保留。
- NOT RUN：独立 Verifier、Unity/MCP、真实 Runtime deploy/install/activation、私有资源读取、ZT rerun、性能及真实发布验收；无环境/PATH 持久写入、git add/commit/push。

Completed: Attempt 2 在首次 Harness build 编译失败后停止，失败收据与独立 Coder Result 已保存，writer released。
Next actor: User/Planner
Next action: 决定上述残留变量引用的限定编译修复及新单次验证授权；没有新明确授权不修改源码、不重试、不准入 Verifier。

## Coder Result — Attempt 3 continuation / frozen acceptance, 2026-10-13

- Authorization continuation：User 已同意在一个授权的连续开发切片内修复常规编译/接线/fixture 错误，不再逐错误请求批准；历史失败 receipt 不改写。当前限定修改为 `FastFullRebuildProduction.cs` 的残留 `success` → `diagnosticsPublished` 引用，不扩大实现或弱化断言。
- Numeric budget：连续开发 child self-check 累计上限 600s（按 child check 实际 wall 累加，不计源码编辑/等待）；随后唯一冻结 wrapper 上限 600s，首错停止。本 continuation 无额外开发 self-check（0ms）；修正静态收口后直接执行唯一冻结链 39,089ms。两阶段均在预算内。
- Actual frozen RunId：`task092-continuation-acceptance-20261013`。父 Planner 指定 `task092-attempt3-frozen-20261013` 的消息在此唯一链完成后到达；如实保存实际 ID，不重命名、复制或重跑 receipt。
- Functional verdict：PASS；Evidence status：COMPLETE（本任务源码/生成 focused 验收范围）。Implementation snapshot stable；writer released；Next actor：父 Planner，可准入独立只读 Verifier。本任务尚未以 Coder PASS 代替 Verifier 或真实运行验收。
- Exact frozen command：`pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-failure-attribution -RunId task092-continuation-acceptance-20261013 -HardTimeoutSeconds 600`；wrapper exit 0；elapsed 39,089ms；无重跑。
- Harness 与 Production locked restore / Release win-x64 build：各一次，全部 PASS；两图均 0 warnings / 0 errors；独立 graph 输出各 5/5 校验通过。Production `ResDBValidationHarness=false`；Harness-only fixtures 未混入生产图。
- Primary focused failure attribution：15/15 PASS；原 `diagnostic_failure_preserves_initiating_reason` 已通过，并通过有界 summary、并行 context、stop-budget timeout、post-commit recovery 及成功无 initiating failure 的剩余 fixtures。相邻 `FullRebuildRunControlClosureContractTests`：10/10 PASS。
- Source binding：receipt tested snapshot 与收尾只读重算均为 `01d12ac7450e0409f73103c2f4cc944d4b292aaaa15582827b255417de682cb7`。唯一 continuation 源码文件 SHA256 `bcdd7772a9c15647b576f9bc8d10fdd1b4b6e2d8ce0d6a290b37d000f2ef3dd1`。对 Initial Result 的 changed-file hashes 只读比对，除 `FastFullRebuildProduction.cs` 外其余原任务源码/contract/wrapper 均保持原 hash；源码验证后未修改。
- Immutable receipt：`.codex-artifacts/unityresdb-validation/evidence/project-service/task092-continuation-acceptance-20261013/result.json`；SHA256 `0f1285810c2794c1f9fcd44d4d74eb46bd18905568a414c6bcf51938757ec4cb`；status `success` / original_error `none`；cleanup `removed` / cleanup_error `none`；persistent environment `unchanged`。
- Immutable Coder evidence：`.codex-artifacts/task092/attempt3-20261013/coder-result.json`；Initial 与 Attempt 2 的 receipts/Results 均保留。已有 dirty/protected 状态保留。
- NOT RUN：独立 Verifier（交父 Planner 派发）、Unity/MCP、真实 Runtime deploy/install/activation、ZT rerun、私有资源读取、真实性能及发布验收；无环境/PATH 持久写入、git add/commit/push。

Completed: 窄编译引用修复与唯一冻结验收全部通过；稳定源码绑定及完整 receipt 已保存，writer released。
Next actor: 父 Planner → 独立只读 Verifier
Next action: 仅审核 TASK-092 冻结需求、原 finding 与紧邻回归；不重复 build/selector，不扩展真实 Runtime/Unity/ZT/性能验收。

## Independent Verifier Result — Attempt 3 frozen review, 2026-10-13

- Role：`resdb.verifier.deep`，GPT-6.1-sol/high；独立只读，已释放审核角色。
- Functional verdict：PASS。Evidence status：COMPLETE，仅限冻结源码与 generated focused acceptance。无 BLOCKER；无需要当前处理的 actionable finding。原 secondary diagnostic 持久化问题已关闭。
- 独立重算 source snapshot：`01d12ac7450e0409f73103c2f4cc944d4b292aaaa15582827b255417de682cb7`，与 receipt/Coder Result 一致。Receipt SHA256：`0f1285810c2794c1f9fcd44d4d74eb46bd18905568a414c6bcf51938757ec4cb`。原任务文件中仅 `FastFullRebuildProduction.cs` 与 Initial hash 不同，当前 hash 与 Attempt 3 一致。
- `FastFullRebuildProduction.cs:612` 先尝试 candidate diagnostics，失败合入 secondary，最后在第 660 行唯一调用 `WriteFastResult`。`IndexWorkerProtocol.cs:961` 保持 `replace=false`。成功 diagnostics 不修改结果；预计算 hash 与最终写入共用 canonical serializer，`CandidateCostDiagnostics.cs:137` 读端仍核对实际结果 hash。失败 diagnostics 独立保留，不改 initiating reason/outcome。
- `FullRebuildFailureAttribution.cs:50` 基于真实异常类型/明确 code 映射，classification 与 stage 独立；未知/aggregate 保持 unclassified。摘要采用固定模板，路径/route/identity/type/secondary 数量有界。route/session 使用异常局部上下文，无全局 last-path 游标。
- Gate 保留 initiating 与 cleanup；coordinator 保留原终态 reason 与 cleanup。`ExternalControlAdapter.cs:1420` 通过实际 canonical Worker result、handoff/claim/lifecycle 绑定，再以实际结果 hash 闭合 ack；失败采用安全 classification/stage/summary。
- Fixtures 注入真实 coordinator，经生产 Worker codec 与 Service adapter/ack。Receipt 支持 primary 15/15、adjacent 10/10，原诊断 fixture 已通过。新增测试与 dispatch 同受 `RESDB_PROVIDER_VALIDATION_HARNESS` 保护；独立 Harness/Production locked restore/Release build 的 wrapper 与 receipt 自洽，Verifier 未重跑。
- 未发现解析、路由、写入、并发、取消或 publication 决策改变。发布前 fail-closed、发布后保留新 active generation/receipt recovery 有紧邻断言。
- Limits：fixtures 不是实际 ZT 或完整 OS Worker/Runtime 运行。成功诊断绑定重排只读源码核验，无额外运行。旧 Attempt 及 TASK-090 历史失败原因没有改写。
- NOT RUN：restore/build/selector 重跑、Unity/MCP、Runtime 安装/部署/激活、ZT Full Rebuild、私有资源读取、性能、真实发布验收。Verifier 未修改文件/task/evidence、未联系 Coder、未执行 Git mutation。

Completed: TASK-092 冻结验收与独立复核 PASS；任务收尾为 DONE，限定源码/生成证据。
Next actor: User/Planner
Next action: 对齐 TASK-090 后续运行；真实发布/安装/运行仍须单独准入，commit/push 未执行。
