# TASK-344: observation_gap 离线诊断收口

## Status

COMPLETE_FOR_OFFLINE_DIAGNOSIS — 仅完成 observation_gap 的静态原因分类与现场确认边界；没有现场修复或 freshness 结论。

## Execution Profiles

- Execution mode: subagent（离线源码/既有证据复核）。
- Coder: resdb.coder.standard；Verifier: resdb.verifier.standard。
- Reasoning: inherit main session；standard 不能推断后台等级。

## Authorization envelope

- Authorization source: 用户已授权的核心只读范围及当前“继续”；本卡只增加离线诊断文档，不产生新的现场效果。
- Coder 为唯一写入者；保留所有既有改动。不得调用 Unity、Service、MCP，不启动进程，不读写目标工程，不修改产品源码、配置、资源、包或 manifest，不创建/修改现场证据。
- 不触碰 Full、Recovery、资源、scope/profile；不建议重试、重连、切端点或启停 Unity/Service。

## Evidence reviewed

- [TASK-343](TASK-343-core-read-baseline.md) 的现场八次核心读取：stored identity/generation/coverage 一致，但所有 freshness 为 `unavailable/observation_gap`，`watermark_state=not_observed`；该状态不能被 status 的 `available/published/BaseOnly` 或 Unity editor ready 解释为 fresh（TASK-343:91、99）。
- 历史 TASK-189-d 诊断/观察协议文档及 TASK-332 的限制：同 epoch 的 heartbeat、reload 或 producer/session 变化不自动证明 freshness；gap 期间不得以诊断性进展清除业务拒绝。
- `FormalBaseObservationStore`：`CaptureSnapshot` 对 gap 进入 continuity 锁存（:200-218、:232-249）；heartbeat/epoch/sequence/head、producer state、journal lock lease、capture 异常等路径均可置 `continuityLost` 并返回 `unavailable/observation_gap`（:257-370、:420-434）。同 epoch heartbeat 只有在连续性、进程身份、窗口及 head 校验等条件满足时才推进（:263-326），因此单独 heartbeat 不能自动清 gap。
- `UnityResDBFormalProducerDiagnostics`：只记录 heartbeat tick 的阶段、间隔、状态与异常，证据写失败不能替换业务结果；它能帮助归因但不构成 fresh 证明（`Editor/Watch/UnityResDBFormalProducerDiagnostics.cs`:80-170）。
- `FormalBaseQueryObservedService`：查询前后分别 capture active generation/hash 与 observation；before/after 不稳定、snapshot 不一致、generation/binding 不匹配均返回 unavailable；`RequireFresh` 只有 proof state 为 `fresh` 才通过（:22-73、:119-143）。

## Diagnosis

### 已证原因（静态可证的原因类别）

1. observation continuity 被锁存：同 epoch 内丢失、倒退或不匹配的 sequence/head（或其他非法 heartbeat 变化），或 heartbeat 间隔/推进超过 fence；epoch 切换本身不等于 gap。
2. producer 处于 `gap`，或 producer 进程身份、journal lock lease、capture/head 校验链不连续；`starting` 是相邻的非 fresh `producer_unavailable` 状态，不归入 `observation_gap`。
3. capture/observation 读取发生受控异常，或 query before/after 的 active generation/hash、snapshot 发生变化。

这些是正式实现支持的原因类别，不等于 TASK-343 现场已经证明了其中某一具体分支。

### 当前未知

TASK-343 原始结果没有 producer diagnostic、gap 记录或 before/after observation wire，因此无法从现有证据判定具体是 heartbeat 超时、continuity 锁存、capture chain 异常、generation/binding 不匹配，还是现场时序造成的 query_state_changed。不能把历史真实失败、用户报告的 Ready、或当前 stored 读取状态混为同一根因。

## Offline next steps

- 继续保留 TASK-343 的原始 envelope 和 `observation_gap` 边界，静态核对上述源码行与历史控制用例的命名/停止规则。
- 形成现场所需的最小证据清单：同一请求的 before/after observation snapshot、active generation/hash、producer epoch/session/process identity、heartbeat sequence/state/interval、capture stage/exception、gap record 及 query `RequireFresh` 参数。
- 现场证据应逐字段保留原始响应；首个异常即停止，不用重试或替代端点补证。

## Must be confirmed on site

只能在已授权目标会话中确认：实际 producer diagnostic/gap record 内容；heartbeat 是否在 fence 内推进；epoch、process identity、queue/head/capture chain 是否连续；query 前后 active generation 与 snapshot 是否稳定；`require_fresh=true` 是否因 proof 非 fresh 被拒绝。上述现场步骤不在本卡执行范围。

## Acceptance and stop rules

- Acceptance requires cited source/evidence lines, explicit unknowns, and the distinction between historical failures and TASK-343 observation state.
- `available/published/BaseOnly`、editor ready、同 epoch heartbeat、静态 watermark 或 stored Base 成功都不能单独升级为 freshness。
- 发现需要 Unity/Service/MCP、Full/Recovery、scope/profile、资源或现场证据写入时立即停止并另行授权。

## Result

静态诊断完成：observation_gap 的正式原因类别、未知具体分支、离线准备项及必须现场确认项已收口。Result 仅称离线静态诊断，不称现场修复、freshness 通过或根因已确定。

