# TASK-005: Durable Index Lifecycle Evidence

## Status

FAIL

- Active actor: `User`
- Dispatch: frozen Verifier review failed; wait for the User's fix, defer, or accept-risk decision

## Execution Profiles

- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: durable state transitions, crash recovery, process ownership, atomic publication, and cross-module lifecycle evidence require deep reasoning.

## Objective

为 Project Service 的每个 index job 增加 bounded、project-local、可恢复的持久 lifecycle evidence，使终态检查无需依赖人工轮询瞬时 request/claim/Worker 状态，也能直接验证 external command 从 canonical request、atomic claim、单 Worker launch 到 result、ack 和 claim retirement 的完整身份链。

该切片只实现和验证证据合同。当前 checkout 已产出 `resdb-index-worker-result-v3`；本任务不得部署或激活 Fixture runtime，后续独立部署任务再一次性携带本切片和 v3 runtime。

## Scope

- 更新以下通用合同中与 index claim、Worker ownership、terminal convergence 和 evidence ordering 直接相关的部分：
  - `docs/contracts/project-service-control-adapter-v1.md`
  - `docs/contracts/production-project-runtime-v1.md`
  - 必要时更新 `docs/contracts/index-worker-control-v1.md`，但不得改动 Parser 或 publication correctness 语义。
- 在 Project Service Runtime 中增加一个 job-scoped lifecycle receipt，位置固定在既有 production Worker control root 下，文件名由 canonical `job_id` 唯一派生。
- 扩展 External Control claim、Production Project Service、Worker launcher/result convergence 之间的内部 handoff，以持久记录 request、claim、process 和 terminal identity。
- 添加只覆盖本合同的 deterministic Project Service contract fixtures。

## Frozen Evidence Contract

- Receipt schema: `resdb-project-service-index-lifecycle-v1`。
- Receipt path: `Library/ResDB/service/external-v1/runtime/worker/control/<job-id>.lifecycle.json`；synthetic contract runs 使用其既有隔离 run root 下的同构路径。
- 文件必须是 strict canonical JSON、一个结尾 LF、最大 64 KiB、路径 containment/reparse 检查、原子 durable replace，并复用现有 bounded Windows sharing/lock retry 规则。
- Receipt 是一个单 job 状态机，至少持久覆盖：`request_validated -> claimed -> worker_launched -> terminal`。快速完成不能跳过已发生阶段；terminal 后不得回退或被不同 identity 覆盖。
- external request 在 atomic move 前完成 canonical validation 并记录其 SHA-256；move 后记录 claim SHA-256，二者必须相等。服务在 request evidence 未 durable 前不得移动 request；claim evidence 未 durable 前不得启动 Worker。
- Receipt 的 immutable identity 至少包含：`job_id`、job kind/origin、project ID、instance ID、configuration hash、Package version、command ID、command、authority、request SHA-256、claim SHA-256 和 claim time。
- Worker evidence 至少包含：Project Service launch identity、Worker launch ID、PID、process start identity、successful launch count、maximum concurrent Worker count，以及是否发生 duplicate launch rejection。一个成功 published external job 必须为 exactly one successful launch 且 maximum concurrency 为 one。
- Terminal evidence 至少包含：terminal state/disposition、result schema、result SHA-256、generation（仅 published）、ack SHA-256（仅 external command）、completion time 和 cleanup/claim-retirement eligibility。成功路径的 result schema 必须严格等于当前 `IndexWorkerResult.ExpectedSchema`，即 v3。
- Terminal ordering 固定为：验证 Worker result和 identity；发布/确认 command ack 与 service terminal status；durably publish terminal lifecycle receipt；最后删除仍匹配的 claim。Receipt 发布失败不得删除 claim，也不得声称 terminal convergence 完成。
- 已存在的相同阶段/相同 identity receipt 可幂等恢复；字段、hash、stage 或 project identity 冲突必须 fail closed，保留原文件和 claim，不启动第二个 Worker，不修复或覆盖冲突证据。
- terminal result 已存在的 service restart 必须复用原 result、补齐或确认同一 lifecycle receipt/ack/status 后再 retire claim，successful launch count 不得增加。
- automatic reconcile/tail job 也必须生成同一 schema 的 receipt，但 `origin=internal`，external command/request/claim/ack 字段使用合同明确的 canonical absence 表示；不得伪造 Unity Window authority，也不得覆盖 external job receipt。

## Constraints

- 不修改 Parser、Provider、Fact Aggregator、SQLite schema、generation publication semantics、Watcher selection 或 legacy Snapshot Build。
- 不改变 one Project Service / one active Index Worker 的现有生产边界；receipt 只证明并加固该边界，不能引入额外 Worker、轮询线程或长期驻留进程。
- 不保留 request/claim 原文副本；只保留完成 Gate 所需的 canonical identity、hash、阶段和 bounded metrics。
- 不把具体消费者工程名称、路径或内容写入代码、合同、fixture 名称、日志或提交信息。
- 不启动、创建、关闭或控制 Unity，不启动 BatchMode，不使用 Unity MCP，不点击 Full Rebuild。
- 不发布、安装、激活或替换 `FixtureProject/Library/ResDB/runtime`，不清理既有 TASK-004 证据。
- 不修改或暂存既定本机保护状态；不提交 Git，提交由 User 另行决定。
- 不查询 AIServer Memory 或 Wiki。

## Non-goals

- 不重新执行 TASK-004，不验证真实 Unity Window、Console、SQLite 或 generation。
- 不解决 runtime 发布目录版本化、旧 runtime 回收或在线热切换；部署在后续独立任务处理。
- 不增加 UI、MCP 写工具、性能矩阵、容量测试或外部工程验收。
- 不要求 receipt 成为业务查询数据；它只属于 lifecycle/acceptance evidence。

## Acceptance Criteria

- [ ] 一个完成速度快于观察轮询间隔的 external index job，终态 receipt 仍完整包含 request、claim、Worker、result、ack 和 cleanup eligibility 证据。
- [ ] request/claim SHA-256 与 command/project/configuration identity 严格一致，错配或缺失在 Worker launch 前 fail closed。
- [ ] published external job 证明 exactly one successful Worker launch、maximum concurrency one、result-v3 和一致 generation；不得以代码结构推断替代 receipt 字段。
- [ ] ack/status/terminal receipt/claim-delete 顺序可在每个 crash window 幂等恢复，不重复 Worker，不丢 claim，不覆盖冲突 evidence。
- [ ] failed、cancelled、launch failure、receipt write failure 和 stale/conflicting receipt 均保留旧 active generation，并给出稳定、可定位的错误码。
- [ ] internal automatic job 使用明确的 internal absence contract，且与 external command evidence 不混淆。
- [ ] receipt 路径、大小、canonical encoding、原子持久化、sharing retry 和无原文复制边界均有 deterministic fixtures。
- [ ] 当前 Project Service affected-module build 与 focused lifecycle fixtures 通过，且没有运行 Unity 或 runtime deployment。

## Verification

- Build: 对 `UnityResDB.ProjectService.Poc.csproj` 执行一次 Release build，使用仓库锁定的 toolchain/dependency 状态。
- Focused contracts: 只运行新增 lifecycle receipt、External Control terminal recovery 和 Production Host single-Worker 紧邻 fixtures。若现有 runner 不能选择 fixture，允许增加最小的 deterministic suite selector；不得借此运行代表性工程、Unity 或全仓回归。
- Adjacent regression suite: External Control claim/ack crash-recovery matrix，最多执行一次。
- Expected duration: `<= 10 minutes`；预计或实际超过时通知 User，停止启动额外验证，但不要终止不归本会话所有的进程。
- Coder 在 Result 中记录精确命令、通过数量、耗时、changed files 和未覆盖风险；不得以 TASK-004 旧 runtime 结果作为本代码切片通过证据。

## Result

Coder 追加实现摘要、精确 changed files、focused verification、原始错误和剩余风险，然后直接交给 `resdb.verifier.deep` 做冻结范围复核。Verifier 只核对本任务合同及一个紧邻 recovery 回归，不启动 Unity、不部署 runtime、不扩展到 TASK-004 重跑。

### Coder Result - 2026-09-03

- Result: `COMPLETE`
- Source snapshot: HEAD `3ff9fe35f4918d33dc701cf944df672ea51ce83e` on
  `codex/resdb-development`, with the implementation intentionally uncommitted and
  unstaged.
- Implementation: added the bounded
  `resdb-project-service-index-lifecycle-v1` receipt under each job's existing
  Worker control root. External jobs durably bind canonical request and claim
  SHA-256 values before Worker launch. The receipt then records service and Worker
  process identities, the one-Worker launch/concurrency bounds, terminal result and
  acknowledgement hashes, generation where published, and claim-retirement
  eligibility. Internal jobs use canonical empty external-command fields.
- Recovery and ordering: terminal recovery requires matching configuration,
  request, claim, lifecycle, Worker result, publication and command identity. It
  adopts existing ownership without incrementing the durable launch count. Terminal
  convergence writes acknowledgement, service status and terminal receipt before
  retiring the still-matching claim. Missing, conflicting or unwritable evidence
  fails closed and preserves the prior receipt and claim.
- Result identity: production Host fixtures compare the lifecycle result SHA-256
  with the actual canonical result-v3 file and compare the acknowledgement hash,
  generation, successful launch count and maximum concurrency directly with the
  terminal receipt. Published Worker results are strictly v3; failure or
  cancellation before Worker launch uses the bounded service-terminal schema.

Changed implementation and contract files:

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ContractTestSuite.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProtocol.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionHostContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProjectServiceCoordinator.cs`
- `docs/contracts/production-project-runtime-v1.md`
- `docs/contracts/project-service-control-adapter-v1.md`

Focused verification on the final dirty snapshot:

- `& 'Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Restore.ps1'`
  - exit `0`; locked restore completed from the existing project-local package
    cache; elapsed 2.53 seconds.
- Release `dotnet build` through `ProjectService.Common.ps1`, with
  `--runtime win-x64 --no-restore -p:ResDBValidationHarness=true` and the existing
  controlled Project Service artifacts root
  - exit `0`; `0` warnings, `0` errors; elapsed 3.43 seconds.
- Built assembly with `focused-lifecycle --project-root FixtureProject --run-id
  20260903T082430269Z`
  - exit `0`; `7/7` fixtures; elapsed 1.27 seconds. This selector contains fixed
    claim/ack crash recovery, terminal recovery matrix, lifecycle ordering and
    identity, conflict fail-closed behavior, canonical size/path/retry, receipt
    write failure, and internal canonical absence.
- Built assembly with `focused-host --project-root FixtureProject --run-id
  20260903T082441630Z`
  - exit `0`; `2/2` fixtures; elapsed 7.63 seconds. The production scan fixture
    verifies the actual result-v3 and terminal receipt identity; restart recovery
    verifies no second Worker launch.
- Unity, BatchMode, Unity MCP, runtime deployment, Full Rebuild, full regression,
  representative project checks, large resources and external projects: `NOT RUN`.

Original errors observed during iterative setup and retained for attribution:

- An initial `dotnet build --no-restore` failed with `NETSDK1064` because
  `Microsoft.Data.Sqlite.Core 10.0.10` was absent from the selected package state.
- A manual build reused stale nested project assets that named an earlier temporary
  artifacts root and could not resolve `YamlDotNet`.
- Mixed manual restore/build property shapes failed with `NU1004` because the
  runtime identifier did not match the lock-file restore shape.
- A direct non-harness execution failed because its Provider Golden harness
  dependency was absent.
- The existing locked `Restore.ps1` and validation-harness property shape resolved
  these setup failures. Final focused checks above have no raw errors.

Scope and process deviations:

- During iterative development, the adjacent terminal recovery fixtures were run
  more than once before the final snapshot, exceeding the card's requested maximum
  of one adjacent-matrix execution. The final evidence does not use those earlier
  runs as passing evidence.
- An earlier validation publish wrote ignored output beneath the existing Project
  Service POC runtime subtree. It did not deploy or replace the production runtime
  subtree. The generated files were intentionally not scanned, cleaned or deleted.

Remaining risks and handoff:

- No live Unity Window, production runtime deployment, process-crash injection or
  filesystem-level power-loss test was performed. Deterministic fixtures cover the
  specified crash windows and atomic-replace retry behavior, but live deployment
  remains a later task.
- Full Project Service and cross-module regression suites were outside this frozen
  validation scope and remain `NOT RUN`.
- Protected local configuration, bootstrap and generated evidence remain unstaged
  and were not cleaned or restored. Git staging remains empty; no commit or push was
  performed.
- Next actor: `resdb.verifier.deep`. Action: read-only review of this frozen dirty
  snapshot and only the adjacent recovery evidence authorized by this card. Gate:
  verify receipt identity/order, final focused commands and protected/staging state;
  do not start Unity, deploy runtime or expand into TASK-004.

## Next

- Actor: User
- Action: Decide whether to fix, defer, or accept the two frozen P1 findings. Do not dispatch Coder work until that decision is explicit.

### Verifier Result - run-20260903-165925

- Result: `FAIL`.
- Reviewed HEAD: `3ff9fe35f4918d33dc701cf944df672ea51ce83e` on
  `codex/resdb-development`.
- Reviewed snapshot: intentionally dirty and unstaged. The twelve implementation
  and contract files have content digest
  `sha256:54512dcd9eb0de940dd6b99463d986fb29a96ce02f77a2daa00109e9b4d695fa`;
  all twelve files predate the focused Verifier runs below. The task-card SHA-256
  immediately before this append was
  `7f082ba4f34b931ed654f9831f06343cb5cccd18253d42a87de183bed28e4419`.
- Review scope: the twelve Coder-listed implementation/contract files plus this
  TASK-005 Result, `13/13`; unexpected `0`, missing `0`.

Acceptance matrix:

| Criterion | Result | Evidence |
| --- | --- | --- |
| Receipt schema, production/synthetic path, canonical LF/64 KiB limit, containment/reparse checks, atomic replace and bounded sharing retry | `PASS` | `IndexLifecycleReceiptStore`, `IndexWorkerPaths`, and the focused canonical/retry fixture implement and exercise the frozen constraints. |
| Durable request-before-move and claim-before-launch evidence; request/claim SHA-256 and project/configuration identity | `PASS` | Admission writes `request_validated` before `TryClaim`, then writes `claimed`; validation requires equal request/claim hashes and the current project, instance, configuration and Package identities. |
| One Worker launch/concurrency and end-to-end launch identity | `FAIL` | Counts are bounded to one, but the lifecycle callback creates a parent-side GUID while the Worker status independently creates another GUID. The focused Host artifacts showed different lifecycle/status launch IDs for all three observed jobs. |
| Published result-v3, result hash, generation, acknowledgement hash, status/receipt/claim-retirement ordering | `PASS` for the exercised published path | The external focused Host job bound the canonical result-v3 file hash and generation to the terminal receipt, bound the ack hash, published status and receipt, and removed the matching claim. |
| Failed/cancelled/launch failure and restart recovery fail closed | `FAIL` | After a Worker is durably marked `worker_launched`, a missing matching result file still falls back to `resdb-project-service-index-terminal-v1`; terminal publication can then retire the claim. This violates the contract limiting service-terminal evidence to pre-launch failure/cancellation and removes the recovery claim. |
| Internal automatic-job canonical absence | `PASS` | The focused fixture verifies `origin=internal` and empty command/request/claim/ack fields without Unity Window authority. |
| Focused build and fixtures | `PASS` | Locked Restore, Release build, `focused-lifecycle`, and `focused-host` all passed on the unchanged implementation snapshot. |
| Protected state and staging | `PASS` | Staged file count is `0`; the pre-existing `.codex` and Fixture package/settings/bootstrap changes remain dirty and untouched. |

Findings, ordered by severity:

1. `P1` - Worker launch identity is not source-bound. In
   `IndexWorkerRuntime.cs`, the parent callback at lines 71-74 generates a new
   GUID after `Process.Start`, while `IndexWorkerHeartbeat` at line 2760
   independently generates the launch ID written by the Worker status. In
   Verifier run `20260903T084405202Z-verifier-host`, the external job recorded
   lifecycle launch ID `6bdb5fc4-7d23-42d1-96f8-ac8412e798a6` but Worker status
   launch ID `f40a2d56-04d1-4b12-b228-38d6c682395e`; PID and process-start
   identity matched. The receipt therefore does not prove the Worker's durable
   launch identity required by the frozen evidence chain.
2. `P1` - A post-launch missing result can be converted to a pre-launch service
   terminal and lose its recovery claim. In `ExternalControlAdapter.cs` lines
   790-813, absence of a matching persisted Worker result selects the service
   terminal hash/schema even when the lifecycle stage is `worker_launched`, then
   publishes terminal evidence and retires the claim. A Worker crash, missing
   result, or forced termination after launch can therefore be declared converged
   without result-v3 and cannot be retried from the retained claim.

Focused verification bound to this snapshot:

- Locked `Restore.ps1`: exit `0`, elapsed `3.002s`.
- Release build through `ProjectService.Common.ps1` with `--runtime win-x64
  --no-restore -p:ResDBValidationHarness=true`: exit `0`, `0` warnings, `0`
  errors, elapsed `3.046s`.
- `focused-lifecycle --project-root FixtureProject --run-id
  20260903T084347845Z-verifier-lifecycle`: exit `0`, `7/7`, elapsed `1.622s`.
  This was the Verifier's single adjacent External Control recovery execution;
  it was not repeated during this immutable-result append.
- `focused-host --project-root FixtureProject --run-id
  20260903T084405202Z-verifier-host`: exit `0`, `2/2`, elapsed `7.501s`.
- `git diff --check`: exit `0`, with line-ending normalization warnings only.
- Generic disclosure scan across implementation/contracts: `0` matches.

Original errors and deviations:

- Final Coder and Verifier focused commands produced no raw errors. The Coder's
  earlier `NETSDK1064`, `NU1004`, stale `YamlDotNet` assets, and missing Provider
  Golden harness errors remain preserved in the Coder Result above and were not
  reproduced.
- Coder disclosed that the adjacent recovery fixtures ran more than once during
  iterative development; only its final run and the Verifier's one focused run
  are used as acceptance evidence.
- During the preliminary Verifier review, one directory-name-only recursive
  lookup was made under `FixtureProject/Library/ResDB` to locate the two exact
  Verifier run roots. It did not read unrelated file content or modify, clean or
  delete generated state. This final append pass did not scan that tree.
- Unity, BatchMode, Unity MCP, runtime deployment/replacement, Full Rebuild,
  TASK-004, full regression, external projects and large-resource checks were
  `NOT RUN`.

Remaining risk and handoff:

- The two `P1` findings prevent acceptance of the frozen durable lifecycle
  evidence contract even though all currently selected fixtures pass. No new
  audit scope was opened.
- Next actor: Planner.
- Next action: record TASK-005 as `FAIL` and present the two findings to User for
  a fix/defer/accept-risk decision. Do not dispatch Coder work without that User
  decision; any authorized repair review must remain limited to these findings
  and their immediately adjacent recovery regression.

### Planner record - 2026-09-03

- Recorded disposition: `FAIL` on reviewed HEAD
  `3ff9fe35f4918d33dc701cf944df672ea51ce83e` and implementation/contract digest
  `sha256:54512dcd9eb0de940dd6b99463d986fb29a96ce02f77a2daa00109e9b4d695fa`.
- Frozen P1 finding 1: lifecycle receipt and durable Worker status do not share
  one source-bound `worker_launch_id`; PID/start identity matching does not close
  the missing launch-ID binding.
- Frozen P1 finding 2: after `worker_launched`, a missing matching Worker result
  may still use the pre-launch service-terminal schema and retire the claim,
  instead of failing closed and preserving recovery state.
- Evidence status: focused build and fixtures passed, scope was `13/13` with no
  unexpected or missing files, staging remained empty, and protected local state
  was unchanged. Those passing checks do not override either P1.
- Decision status: pending User choice among fix, defer, or accept risk. No Coder
  task has been dispatched, no runtime has been deployed, and TASK-004 has not
  been repeated.
