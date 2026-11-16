# TASK-312: ZT 有界 Material / Animation 现场基线

## Status

STOP / CANDIDATE_CAPABILITY_MISMATCH。Parent: ENGINEERING_PLAN E3 / TASK-309、TASK-310、
TASK-311。

用户于本轮以“同意授权”批准原卡。下文方案保留原执行范围，原卡副本见
`.codex-artifacts/task312-zt-bounded-field-baseline/authorized-card-before-stop.md`。
本轮已执行一次备份、TASK-305 runtime 安装、对应 package 指向更新及一次 Unity 启动；
随后发现候选不含 TASK-311 API，停止全部后续现场操作。结果以本文末 Result 为准。

以下保留获授权时的方案。原目标是把本地 E1/E2 基线和 published-scope replacement
接到一次受限的 ZT 现场尝试；执行结果为文末 STOP，不能把本地 PASS 外推为现场通过。

## Objective

在 `F:\work\ZT\Client` 上，以 reviewed TASK-305 final candidate 为基础，验证一个
符合当前 Provider 限制的自然 scope 是否能完成：安装绑定、已发布 Base 的安全范围替换、
Formal Base 重新激活、一次人工 Material / Animation Full Rebuild，以及一组有界只读查询。
目标 scope 为 `Assets/GameResources/Art/Scenes/Goods`，excludes 为空，支持类型为
Material / Animation。静态准入预期为 41 项（33 Material、8 Animation）；现场以安装后
封存的 manifest 为准，若身份、数量、meta 或边界不一致则停止。

## Scope and protection

- Target: `F:\work\ZT\Client`, Unity `2022.3.47f1`。
- Candidate: `dist/0.3.0-preview.1-task305-mutation-clock-final/`，release manifest
  SHA256 `b57abe65b037856798e2ca0b28dc00e51fb474644f5241412749f54998d5077a`。
- Preserve the existing published Base, old generations, readers, cursors, evidence,
  unrelated dirty state, and all owned runtime sidecars until their normal retirement
  condition is met.
- No deletion of old Base, journal clearing, hand editing of control state, or bypass of
  identity/receipt/pointer checks.
- Prefab / Scene, recursive graph, Enrichment, automatic maintenance and AI mutation
  window are outside this first E3 attempt.

## Authorization envelope

- Required new decision: one real backup/install, one published-scope replacement to the
  reviewed scope, explicit Formal Base reactivation, one manual Full, and bounded read-only
  queries in the target project.
- No approval is implied by this draft. Without explicit authorization, only local review or
  further card edits may proceed.
- Within an authorized attempt, AI may perform normal readiness checks, diagnostics,
  direct in-scope corrections and proportional verification. A first anomaly stops the
  attempt; it is not retried or reconnected.

## Execution sequence

1. Record target identity, candidate/runtime binding, current scope/profile, published
   generation, pending controls and process ownership; stop on mismatch.
2. Close only the target Unity if required, create the exact backup, install the candidate,
   and verify the runtime/package pair. No unrelated project is touched.
3. Reopen once if needed, wait for import/compile, confirm no compiler errors, ResDB Ready,
   Formal Base controls and the five registered read/query tools.
4. Preview and apply `PublishedScopeReplacement` with the reviewed root, empty excludes and
   Material/Animation type set. Recheck the receipt and active-pointer digest at commit.
5. Explicitly reactivate Formal Base for the new binding. Do not treat the old Base as the
   new scope's baseline.
6. Set the human Full stop budget to 120 seconds and submit exactly one Full Rebuild. A
   timeout, cancellation, input drift, incomplete coverage, publication failure or any
   ownership leak is a STOP; retain the old active generation.
7. If Full publishes successfully, perform at most seven read-only calls on that same
   generation: status; search page 1; search page 2; get one manifest Material; get one
   manifest Animation; one dependency read; and one reverse-reference read when the target
   GUID is present in the published facts. No retry, cursor substitution or fresh reconnect.

## Acceptance criteria

- [ ] Backup/install and process ownership match the candidate manifest; unrelated state is
  unchanged.
- [ ] Scope replacement reports the new reviewed scope, retains the old active pointer and
  explicitly requires a new Full baseline and profile reactivation.
- [ ] Formal Base is active for the new binding before Full.
- [ ] Full result is complete for all 41 expected Material/Animation resources, with source
  and meta identity, coverage, diagnostics/deferred fields and no orphan active rows.
- [ ] Published generation is atomic; failure leaves the old active generation readable.
- [ ] The bounded queries read one generation, page consistently, and return the expected
  Material/Animation identities and one-hop relation results.
- [ ] All owned worker/service/bridge/lock/temporary resources close or have an explicit
  terminal owner; freshness is reported separately and is not inferred from publication.

## Gate classification

- Functional hard gates: identity/config mismatch, scope drift, receipt/pointer drift,
  incomplete Full, old active loss, orphan rows, inconsistent generation, or leaked owned
  process/lock.
- External prerequisites: target Unity version, candidate manifest, service availability,
  and a clean enough target state for one bounded attempt.
- Warnings: 120 seconds is an attempt budget, not a throughput guarantee; freshness and
  full-engine resource coverage remain separate claims.
- Functional verdict: `BLOCKED` for the complete field objective; attempt outcome `STOP`.
- Evidence status: `PARTIAL`.

## Verification and evidence

Keep complete request/response payloads, candidate and runtime hashes, target identity,
scope/profile receipts, old/new generation pointers, query cursors, process snapshots and
the first STOP reason under a new immutable TASK-312 artifact directory. Evidence classes
must remain distinct: local harness, standalone runtime, packaged service, Unity-native,
MCP/named-pipe, freshness and ZT field evidence.

## Result — 2026-11-11

**STOP / PARTIAL**。候选哈希符合原卡，但卡片遗漏了能力与候选的一致性校验：TASK-305
早于 TASK-311，实际发布包缺少 `PreviewPublishedScopeReplacement`、
`ApplyPublishedScopeReplacement` 和 `CompletePublishedScopeReplacement`。本轮不能
完成 scope replacement，更不能将本地 TASK-311 PASS 继承为该旧包的能力。

实际效果和证据：

- 备份 12,821 个文件、13,332,772,692 B；包含 manifest/lock、ProjectSettings、runtime、
  service、control 和工程级 `.codex/config.toml`，复制后逐文件哈希核对。
- 正式 installer 调用一次，exit 0；runtime 切为 TASK-305。installer 本身不更新 UPM，
  随后精确更新 manifest/lock 各一处，package/runtime 均指向 TASK-305。
- Unity 2022.3.47f1 启动一次，PID 24648。停止快照中 Service PID 70464、state=idle，
  无 pending requests/claims。未通过 Console/MCP 确认编译与 Ready，不作该项通过声明。
- scope replacement、profile activation、Recovery、Full 及 Base 查询均为 0。
- 旧 binding/scope、工程级注册、active-generation pointer 哈希未变；三个保留 generation
  的全部九个文件哈希与备份一致。启动后的 service status/producer 有变化，未声称全部
  control 文件无漂移或 freshness 通过。
- 前置曾发生 unityMCP resources/list 握手 HTTP 404；没有重试/重连。然而执行仍继续到
  安装和启动，这不符合原卡首异常停止要求。该执行偏差与候选绑定失误均保留，不能
  把本轮评为现场 PASS，也不能以新的卡覆盖原停止状态。

完整结果见 `.codex-artifacts/task312-zt-bounded-field-baseline/conclusion.md`，快照和
候选缺失证明同目录保存。Unity/Service 留在已安装 TASK-305 的工程生命周期管理下；
未擅自回滚、终止其它会话或清理旧 Base。

## Next

TASK-313 在现有实现/自检授权内准备含 TASK-311 的新候选并窄复核，不访问真实工程。
本轮已消费的一次安装/启动预算不恢复；不在此卡上继续安装、scope 或 Full。
