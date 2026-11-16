# TASK-347: freshness next-field plan

## Status

`PASS_BOUNDED_ROUTE_C` / `COMPLETE_FOR_DECLARED_SCOPE`. 本卡已完成路线 B 的 observation baseline 与路线 C 的一次有界 Full、发布链核对及限定 fresh 读取。结论仅覆盖声明 scope 与本次读取快照；TASK-345 的 `STOP_FIRST_ERROR` 与 TASK-346 的 `heartbeat_interval_exceeded` first-latch、同 epoch `state=gap` 均保留。

## Execution Profiles

- **A 只读保持当前状态**：只读取并保存当前身份/owner/lease/producer/status 与已有 evidence；不触发 Recovery、Full 或 freshness read。外部效果为零，适合先保持 STOP 与未知项。
- **B 一次 Recovery + observation baseline + bounded status/require_fresh=false read（建议起点）**：在一次明确授权的 Recovery 后重新建立 observation baseline，再执行有界 status 与 `require_fresh=false` 读取。Recovery 仅验证新 observation/queue epoch、producer/session 连续性和 lease 状态是否准入，不改动 Base 内容，也不直接建立 fresh；正常结果可以是 `baseline_required` 或仍为 `unavailable`。
- **C 一次有界 Full（必要时先 Recovery）+ bounded stored/fresh reads**：在身份/owner/lease/producer 已准入且同 epoch observation baseline 成立后，执行一次有界 Full，发布 successor generation，再做 bounded stored 与 `require_fresh` reads。外部效果包括重新枚举声明范围、构建/发布 successor generation、更新 active generation 与应用凭据；若先 Recovery，还会产生新 epoch。该路线信息量最大、现场影响和失败面也最大。

“继续”只表示推进已明确授权的当前计划阶段，不能解释为 Recovery、Full、消费者切换或 service 状态变更授权。B/C 都必须由用户明确选择并给出一次性范围、目标 project/instance/config、owner/lease 与 producer 许可；A 无需新增现场授权。

## Authorization

用户需在执行前明确选择 A、B 或 C，并确认是否允许相应外部效果。B 至少需要一次 Recovery、同一 project/instance/config 身份、active owner/lease、producer 进程身份与新 epoch 建立；Recovery 只建立 observation head/continuity，不产生 Full fence 或 applied receipt。C 还需明确 Full 的 scope/profile、资源/时间预算、successor generation 发布权限及 stored/fresh 读集合。任何路径均禁止重试、重连、切换端点；首个异常立即 `STOP_FIRST_ERROR`，不得以重新连接或重复调用绕过。

共同前置核对：保存 before 的 project_id、instance_id、config_hash、owner/lease identity、producer_epoch、queue_epoch、producer state、active generation、generation/hash、freshness/watermark，以及调用预算和工具端点。Recovery/Full 后保存 after 对应字段并证明 epoch/generation 的关系；不因同 PID、同路径、`available/published/BaseOnly`、Editor Ready/profile 或静态 watermark 把状态升级为 fresh。

## Acceptance

- A：完整保留 current same-epoch `state=gap`、first-latch 与 owner/lease/status before 证据；结论仍为 `PASS_LOCAL_ONLY`，freshness 未建立。
- B：Recovery 成功后必须记录新 epoch、producer/session 身份、observation head/chain hash、continuity revision、owner/lease 与 active generation before/after；不得把 observation head/continuity 写成 Full fence/applied receipt。bounded status 与 `require_fresh=false` 读必须保存完整原始 envelope、generation/hash、freshness/watermark 与 query identity；正常结果可为 `baseline_required` 或 `unavailable`，不报告 fresh。若要验证 fresh，必须另行授权 C 的显式 Full，取得 fence/applied receipt 后再做 `require_fresh=true` 读取。
- C：除 B 的证据外，Full 必须保存 source/scope/profile、输入 manifest 与 source/.meta hash、parent/successor generation、prepared/applied/fence、coverage/completeness、observation epoch/head/chain hash 及 active pointer before/after；stored 与 fresh reads 必须分别保存完整响应和 freshness。不得把 stored 成功当作 fresh 或 source-to-DB completeness。
- 三条路线都必须逐项保留 before/after、epoch、generation、hash、freshness 证据及首异常原文；缺字段、身份不匹配、epoch 漂移、lease/producer 非准入、generation/hash 不一致、freshness rejection 或任何 wire/transport 异常均 STOP。

## Stop

首异常立即停止当前路线，不重试、不重连、不换端点、不追 cursor、不追加读取、不自动 Recovery/Full。历史 STOP 不回填；新一次用户授权须建立新的 evidence root、调用预算和 before 快照。任何需要扩大 scope、改变 profile、切换消费者或真实发布/服务状态的动作都回到用户决策。

## Result

路线 B 已完成：用户手动 Recovery 后，终态为 `baseline_required / observation_reestablished_full_required`，producer/queue epoch 均更新，producer 为 `observing`，owner lease 为 `active`。Recovery 后 bounded `resdb_status` 与 Material `require_fresh=false` 读取各成功一次；结果保持 `unavailable / baseline_required`，未宣称 fresh。证据见 [TASK-347 B Result](../../../Test/ResdbTest/ResdbTest_0/Evidence/UnityResDB-clean/TASK-347-B-manual-recovery-1794649425239-781855f5/Result.md)。

路线 C 已完成：用户手动提交一次 Full，configured stop budget 为 120 秒；Full 在预算内发布 successor，`fence → prepared → applied` 链、scope/profile、输入 manifest、coverage、observation epoch/head/chain 和 active pointer 核对通过。随后仅执行一次 `resdb_status`、一次 stored Material `require_fresh=false` 读取和一次 Animation `require_fresh=true` 读取，三份响应均为 `fresh / caught_up`，绑定同一 successor、applied receipt、observation epoch，observed/applied watermark 均为 `0`。声明 scope 为 `Assets/ResdbSmoke`，类型为 Material/Animation，coverage `expected=2/complete=2`。完整证据见 [TASK-347 C Result](../../../Test/ResdbTest/ResdbTest_0/Evidence/UnityResDB-clean/TASK-347-C-manual-full-1794650192793-a1abdcf1/Result.md)。

本结论不扩展为整工程 source-to-DB completeness、持续 freshness、性能、设备、长稳或发布就绪；不把 legacy `coverage.watermark_state=not_observed` 改写为 fresh 证据。无第二次 Full/Recovery、重试、重连、端点切换、Custom Tools、`resdb_automation_v1` 或资源/config/package/manifest 修改。

## Next

路线 B/C 的本次有界现场工作已结束。后续若要扩大 scope、继续 Full、做整工程完整性、性能、设备、长稳或发布验收，需另立范围和授权；当前不追加现场调用。

## References

- [TASK-189 recovery/freshness proposal and formal observation cards](TASK-189-formal-base-refresh-freshness-proposal-20261103.md)
- [TASK-209](TASK-209-recovery-reader-safety.md)（以仓库现有 TASK-209 相关 freshness/recovery 约束为准）
- [TASK-325 material callback chain](TASK-325-material-callback-chain.md)
- [TASK-330 publication read distribution](TASK-330-publication-read-distribution.md)
- [TASK-345 freshness proof bounded attempt](TASK-345-freshness-proof-attempt.md)
- [TASK-346 observation gap attribution](TASK-346-observation-gap-attribution.md)
- [formal-base-observation-and-freshness-v1](../contracts/formal-base-observation-and-freshness-v1.md)


