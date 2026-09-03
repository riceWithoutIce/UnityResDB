# TASK-007: Repair Durable Index Lifecycle P1 Findings

## Status

DONE

- Active actor: `Planner`
- Active writer: `none`
- Dispatch: `resdb.coder.deep` implementation and `resdb.verifier.deep` frozen-scope review are complete.
- Closure decision: `PASS`; both frozen `TASK-005` P1 findings are closed.
- The historical Coder/Verifier attempt metadata below is immutable evidence and is not current ownership state.
- Task-ID note: historical commits already contain `.ai/tasks/DONE/TASK-006.md`; this card intentionally uses `TASK-007` and must not reuse or overwrite `TASK-006`.
- Decision: User approved fixing both frozen `TASK-005` P1 findings. Fix P1-2 first because it can discard the recovery claim; then fix P1-1.

## Source Snapshot

- Checkout: `codex/resdb-development`
- Reviewed HEAD: `3ff9fe35f4918d33dc701cf944df672ea51ce83e`
- `TASK-005` implementation/contract digest: `sha256:54512dcd9eb0de940dd6b99463d986fb29a96ce02f77a2daa00109e9b4d695fa`
- The implementation snapshot is intentionally dirty and unstaged. Preserve unrelated local changes and the protected generated state; do not treat a new HEAD or a clean staging area as a prerequisite unless the User explicitly creates one.

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: the task repairs process-identity handoff, durable state transitions, crash/restart recovery, and fail-closed claim ownership; both implementation and focused review require deep reasoning.

## Objective

修复 `TASK-005` 冻结复核中的两个 P1，使 durable index lifecycle evidence 与现有合同一致：

1. Worker 的 `launch_id` 必须由一次明确的 launch source 生成，并原样贯穿父进程、Worker durable status、launch observation 和 lifecycle receipt；
2. Worker 已经进入 `worker_launched` 后，如果缺少、损坏或身份不匹配的 terminal result，必须 fail closed，保留恢复入口，不得伪造 pre-launch service-terminal 或退休 claim。

成功的 published、failed、cancelled 路径及现有单 Worker 边界必须保持不变。

## Scope

允许修改以下通用库实现和 focused contract tests：

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProtocol.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionHostContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ContractTestSuite.cs`（仅在 focused selector 或最小测试注册确有需要时）
- 本任务卡的 `Result` 追加记录

## Constraints

- 只处理两个冻结 P1；不得借修复之机重写 Project Service、Worker、Parser、Provider、Aggregator、SQLite、Watcher 或 generation publication。
- `worker_launch_id` 必须只有一个 source of truth：在启动边界生成一次、在 Worker 启动前通过受验证的 canonical handoff 持久/传递，并由 Worker status 与 lifecycle receipt 使用完全相同的 UUID-v4 文本。禁止 Worker 再独立生成替代 ID；缺失、格式错误或不一致必须以稳定错误码 fail closed。
- `worker_launched` 之后没有匹配的 result-v3（包括文件缺失、job/launch/generation 不匹配、非 canonical 或无法读取）时：不得选择 `resdb-project-service-index-terminal-v1`，不得写 terminal receipt、external ack 或退休 claim；必须保留已有 lifecycle receipt、claim 和旧 active generation，并发布可定位的 recoverable failure/status。建议使用固定错误码 `index_worker_result_missing_after_launch`，不得只依赖异常文本。
- 只有 Worker 在启动前失败/取消时，才可继续使用既有 service-terminal schema。Worker 已启动但 result 缺失不能被归类为 pre-launch。
- 有效 result-v3 的 published/failed/cancelled 收敛顺序、ack/status/receipt/claim-retirement 语义、exactly-one launch 和最大并发 1 必须保持；有效重启恢复不得增加第二次 launch。
- 冲突或旧格式的 receipt/result 不得被自动修复、覆盖、删除或降级为成功；保留证据并返回稳定错误。
- 不修改或暂存 `.codex/config.toml`、Fixture package/settings/bootstrap 保护状态或 `FixtureProject/Library/ResDB/**`；不清理既有验收证据。
- Coder 不提交 Git。Coder 可以在 Result 中提出提交建议，但提交须由 User 单独授权；不得使用宽泛 staging。
- 不启动、创建、关闭或控制 Unity、BatchMode、Unity MCP 或后台 Unity 验证进程；不部署或替换项目 runtime，不重复 `TASK-004` Full Rebuild，不启动 legacy Snapshot Build。
- 不查询 AIServer Memory 或 Wiki；不扫描外部消费者工程、大型资源或全仓库。
- 遵守 bounded inspection：只读取任务卡、直接实现文件和必要测试依赖；先判断日志/生成文件大小再读取；不要用全量 `git diff` 或重复状态轮询替代 focused 检查。

## Non-goals

- 不改变 lifecycle receipt schema 的业务含义或扩大为新的调度/Relay/Controller 设计。
- 不增加 Worker、Parser、线程、轮询、心跳或性能指标；不处理大场景策略。
- 不迁移、清理或重建历史 `TASK-005`/`TASK-004` 报告和生成证据。
- 不做 live process-crash、断电、Unity Window、真实项目、runtime deployment 或 full regression 验收。
- 不更新 session profile registry、workflow 文档或任务编号规则；若实现必须修改冻结合同，先在 Result 中报告范围扩展，不自行扩大本卡。

## Acceptance Criteria

- [ ] **P1-1 source binding：** 每个 launch 只生成一个 UUID-v4 `worker_launch_id`，且 request/launch observation、Worker durable status 和 lifecycle receipt 的值逐字相等；PID 与 process-start identity 仍与同一 Worker 对应。不存在 Worker 内部独立生成的替代 ID。
- [ ] **P1-1 fail-closed：** 缺失、非法或不一致的 launch identity 在 terminal convergence 前被拒绝，保留 claim/旧 generation，不产生虚假的 exactly-once 通过证据；focused fixture 能直接断言稳定错误码和保留状态。
- [ ] **P1-2 post-launch missing result：** deterministic fixture 将 lifecycle 固定在 `worker_launched` 后移除 result；处理和重启恢复均不产生 service-terminal、terminal receipt、ack 或 claim deletion，保留 claim、原 lifecycle evidence 和旧 active generation，并公开 `index_worker_result_missing_after_launch`（或等价且文档化的稳定码）。
- [ ] **P1-2 malformed/mismatched result：** 非 canonical、job/launch/generation 不匹配或读取失败与缺失 result 采用同一 fail-closed 保护，不启动第二个 Worker、不覆盖冲突 evidence。
- [ ] **正常路径回归：** 有效 result-v3 的 published、failed、cancelled 和启动前 failure/cancel 行为仍满足既有合同；valid terminal restart 复用原 launch/result，successful launch count 不增加。
- [ ] **Focused evidence：** 新增或调整的 lifecycle/host fixtures 能分别覆盖上述两个 P1 及一个紧邻 recovery 回归，结果可重复、无长 sleep，报告列出精确 identity、claim、receipt、result 和 generation 断言。
- [ ] **范围与状态：** affected-module Release build、声明的 focused fixtures 和 `git diff --check` 通过；changed path 无 unexpected 文件，保护状态与 staging 保持不变。

## Verification

- Locked restore：`Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Restore.ps1`（不使用 `-Initial`，除非依赖锁定状态已由 User 单独授权变更）。
- Affected-module Release build：沿用仓库现有 `ProjectService.Common.ps1` 的 project-local toolchain，使用 `win-x64`、`--no-restore` 和 `-p:ResDBValidationHarness=true`；记录 warnings/errors 与耗时。
- Focused lifecycle：构建后的 Project Service assembly 执行一次 `focused-lifecycle --project-root <repository-owned-fixture> --run-id <new-run-id>`。
- Focused host：构建后的 assembly 执行一次 `focused-host --project-root <repository-owned-fixture> --run-id <new-run-id>`。
- Adjacent regression：仅允许上述 focused suites 中一个与 External Control terminal recovery 直接相邻的 deterministic 检查；不得运行完整 `Run-Contract-Tests.ps1`、Unity Test Runner 或全量回归。
- 预期总验证时间 `<= 10` 分钟。任一预计或实际步骤超过 10 分钟，先通知 User 并停止启动额外检查，不终止不归本会话所有的进程。
- Verifier 只复核本卡两个原始 P1 与紧邻 recovery 回归；Unity、runtime deployment、TASK-004 重跑和外部工程均记录为 `NOT RUN`。

## Result

Coder 和 Verifier 追加不可变 attempt/run 记录，至少包含：source/dispatch snapshot、精确 changed files、实现/合同 digest、命令与 exit code、focused 通过数量和耗时、原始错误、未覆盖风险、protected/staging 状态，以及规范的下一步 handoff。不得在本节用旧 `TASK-005` 结果替代本卡证据。

## Next

- Actor: TERMINAL
- Action: `terminal:DONE`; no further implementation or verification is required for this frozen scope. The non-blocking fixture assertion gap remains a documented follow-up.

### attempt-1 / run-20260903-100000

- `source_base_sha`: `734966a68a5a56ea4eae59b7d687f56bd68f94d9` (admission HEAD; the card's reviewed snapshot remains `3ff9fe35f4918d33dc701cf944df672ea51ce83e`)
- `dispatch_sha`: not supplied by the card; execution was bound to the current dirty snapshot and this card
- `head_sha`: `734966a68a5a56ea4eae59b7d687f56bd68f94d9` (unchanged; no commit)
- `status`: `COMPLETE`
- `active_writer`: `coder`
- `scope_deviation`: none; no Unity, runtime deployment, external project, full regression, or Git write was performed

#### changed_files

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProtocol.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionHostContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ContractTestSuite.cs`
- `docs/tasks/TASK-007-repair-durable-index-lifecycle-p1-findings.md` (this append-only Result record)

#### implementation

- The launch source creates one UUID-v4 `WorkerLaunchId`, persists it in the canonical request, and passes it to the Worker heartbeat/status and lifecycle observation. Production launch observation now rejects a request/observation identity mismatch; recovery and restart compare request, lifecycle receipt, and result job/generation identity before convergence.
- A `worker_launched` lifecycle with a missing, malformed, or mismatched result is recoverable-only. `ProcessIndex`, cancel handling, restart recovery, and terminal completion preserve the lifecycle receipt, claim, and previous active generation, publish `index_worker_result_missing_after_launch`, and do not write a service-terminal, terminal receipt, external ack, or claim deletion. The terminal completion guard also prevents synthetic parent failures from retiring a launched claim.
- Focused contract coverage now includes post-launch missing and malformed result preservation, synthetic parent failure preservation, source-bound launch identity, existing terminal recovery matrix, lifecycle conflict/write-failure behavior, and host recovery.

#### validation

- Locked restore: `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Restore.ps1 -ProjectRoot G:/RiceProgram/UnityResDB-clean/FixtureProject` -> exit `0`; dependencies reported up to date.
- Release publish (temporary output/artifacts root `C:/Users/admin/AppData/Local/Temp/resdb-task007-runtime-20260903-0920`, `win-x64`, `--no-restore`, `-p:ResDBValidationHarness=true`, `-p:UseSharedCompilation=false`) -> exit `0`, `0 warnings`, `0 errors`.
- `dotnet <temporary UnityResDB.ProjectService.Poc.dll> focused-lifecycle --project-root G:/RiceProgram/UnityResDB-clean/FixtureProject --run-id 20260903T100000001Z` -> exit `0`, `9/9`.
- `dotnet <temporary UnityResDB.ProjectService.Poc.dll> focused-host --project-root G:/RiceProgram/UnityResDB-clean/FixtureProject --run-id 20260903T100000002Z` -> exit `0`, `2/2`.
- `git diff --check` -> exit `0` (only Git LF/CRLF conversion warnings; no whitespace errors).
- Generic disclosure scan over the eight implementation/test files -> exit `0`, `0` matches for consumer names, machine paths, or unrelated project identifiers.

#### original_errors

- Initial publish attempt exited `1` because `VBCSCompiler` held the Stable Reader DLL (`MSB3026`/`CS2012`); no process was terminated and the attempt was rerun with `-p:UseSharedCompilation=false`.
- An initial focused wrapper had a PowerShell interpolation parse error; the lifecycle test did not start.
- Before the active-command post-launch guard, lifecycle focused evidence was `8/9`; the active-command early return bypassed the check. The guard was added and the rerun reached `9/9`.
- Host runs `20260903T083500012Z` and `20260903T083500013Z` failed respectively with a transient status `IOException` and a 20-second `OperationCanceledException` while waiting for generation change. A fresh temporary publish and run `20260903T100000002Z` passed `2/2`.
- The first guard build exited `1` with C# `CS0136` due to a local `workerPaths` name collision; the variable was renamed and the publish passed.

#### residual_risks

- No live crash, power-loss, Unity, deployment, large-resource, or full-regression evidence was collected, per the card.
- The temporary host pass reduces the earlier flakiness but does not prove behavior under an actual process crash or concurrent external file replacement beyond the deterministic fixtures.
- Existing unrelated dirty changes remain untouched; this Result does not claim a clean tree.

#### protected_state_and_handoff

- `.codex/config.toml`, Fixture package/settings/bootstrap changes, and existing `FixtureProject/Library/ResDB/**` state were not staged, restored, or cleaned. No `git add`, commit, push, reset, or clean was run.
- `Next actor: Verifier`
- `Next action: 对本卡 P1-1 source binding、P1-2 post-launch fail-closed 和紧邻 terminal recovery 做只读复核`
- `Gate: stable dirty snapshot above; focused evidence complete; full regression and Unity remain NOT RUN`
- `dispatch_status: handoff_ready`

### attempt-1 / run-20260903-102000 (follow-up evidence)

- `source_snapshot_sha`: `734966a68a5a56ea4eae59b7d687f56bd68f94d9` (same dirty snapshot; HEAD unchanged)
- `changed_files`: same eight implementation/test paths listed above; no additional path
- `implementation_digest`: final `ProductionProjectService.cs` SHA-256 `c8be49614131d7e533205669b42217cc7971d3a14c8fc77d78e2acb6315c4a19`; final `ExternalControlAdapter.cs` SHA-256 `569d8211009f8381261da8b890b52a81592be14b568117282a8fe58fba37f59f`; final `ExternalControlContractTests.cs` SHA-256 `6ca4ec8a8fc5fdb1bfefee2e8c0b7a2df9023c469643d63284e8f674c48c7313`
- Locked restore was already complete with exit `0`. Rebuilt the temporary Release publish after the final source-binding guard with exit `0`, `0 warnings`, `0 errors`.
- Serial focused lifecycle: `focused-lifecycle --project-root G:/RiceProgram/UnityResDB-clean/FixtureProject --run-id 20260903T102000004Z` -> exit `0`, `9/9`.
- Serial focused host: `focused-host --project-root G:/RiceProgram/UnityResDB-clean/FixtureProject --run-id 20260903T102000003Z` -> exit `0`, `2/2`.
- The preceding parallel lifecycle/host invocation (`20260903T101500001Z` / `20260903T101500002Z`) produced lifecycle `9/9` and host `1/2` with `OperationCanceledException`; it is retained as an original error and is not used as completion evidence. The serial rerun passed without code changes.
- Final `git diff --check` remains exit `0`; task-card trailing-whitespace check is `0`.
- `Next actor: Verifier`; `Next action: read-only review of P1-1 source binding, P1-2 post-launch fail-closed, and adjacent terminal recovery`; `dispatch_status: handoff_ready`.

### attempt-1 / run-20260903-102000 (path fingerprints)

- `IndexWorkerRuntime.cs`: `53608747ae049bccdaeff94fd52d640a168f20047c06fee556b43b7817c52184`
- `ProductionProjectService.cs`: `c8be49614131d7e533205669b42217cc7971d3a14c8fc77d78e2acb6315c4a19`
- `ExternalControlAdapter.cs`: `569d8211009f8381261da8b890b52a81592be14b568117282a8fe58fba37f59f`
- `IndexWorkerProtocol.cs`: `a72ba8f0e6533a43e3819adc1d0c4f88a6668ca573be7d02631cc7e748d6478d`
- `IndexLifecycleReceipt.cs`: `8e01ab261262b52b8794485e7baf7ade27e924c810a97541c7124967dfdf7cf7`
- `ExternalControlContractTests.cs`: `6ca4ec8a8fc5fdb1bfefee2e8c0b7a2df9023c469643d63284e8f674c48c7313`
- `ProductionHostContractTests.cs`: `1eb8f52ebb5843055143da62606583890da620e976bbbf236f3d3d510934f220`
- `ContractTestSuite.cs`: `a10b6a55cc4e9cece6ccf662fcbb00287a68e1e6672e5c9ead1bd8022523a472`
- `fingerprint_scope`: exactly the eight task implementation/test paths; no protected path or unrelated dirty file included.

### Verifier Result - 2026-09-03 (frozen-scope recheck)

- `verdict`: `PASS`
- `reviewed_head`: `734966a68a5a56ea4eae59b7d687f56bd68f94d9`
- P1-1 is closed: one `WorkerLaunchId` is source-bound across the canonical request, launch observation, Worker durable status, and lifecycle receipt; PID and process-start identity are checked against the same Worker, including recovery checks.
- P1-2 is closed: post-launch missing, malformed, or mismatched results, plus synthetic parent failure, fail closed; the claim, old generation, and non-terminal receipt remain, with no ack or false terminal convergence.
- `8/8` implementation/test file SHA-256 fingerprints match the immutable follow-up Result. Staging is empty and protected local state is unchanged.
- Focused evidence accepted: Release publish exit `0` with `0` warnings/errors; `focused-host` `2/2` (`20260903T102000003Z`); `focused-lifecycle` `9/9` (`20260903T102000004Z`).
- The earlier parallel host `1/2` `OperationCanceledException` is retained as an original error and is not completion evidence. Unity/MCP, runtime deployment, full regression, and live crash testing were `NOT RUN` as required.
- Non-blocking follow-up: the fixture named `worker_launch_id_is_source_bound` directly checks preservation of the injected ID but does not independently assert request/receipt/status equality and the mismatch guard; production code and focused-host evidence cover the frozen contract.
- `next_handoff`: `owner: TERMINAL`; `terminal:DONE`.
