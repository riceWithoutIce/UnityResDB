# TASK-175：封存编排证据绑定设计

日期：2026-10-27。状态：只读设计，尚未实现、构建、提权或采样。

## 问题

attempt-b 已实际完成并通过原4项PS、20项编排、16项reader和3项绑定检查，但随后因Y01首差异停止，整体receipt为`FAILED`。attempt-c 只重跑了受影响的B01/B03和六对语义，明确把编排重跑数记为0。因此attempt-c不能把`orchestration_controls`直接写成20；同时真实入口仍要求20，导致采样前置接线未就绪。

需要把“历史已通过的编排证据”作为可验证的外部输入绑定到attempt-c，而不是伪造本轮计数或为采样重跑无关套件。

## 采用的证据模型

新增独立`prior-control-evidence.json`，只引用attempt-b的既有封存文件，不修改a/b/c快照：

```json
{
  "schema": "task175-prior-control-evidence-v1",
  "mode": "IMPORTED_PRIOR_STABLE",
  "source_attempt": "task175-preparation-b",
  "source_snapshot": { "path": ".../attempt-b/stable-snapshot.json", "sha256": "..." },
  "source_receipt": { "path": ".../attempt-b/preparation-receipt.json", "sha256": "..." },
  "orchestration_result": { "path": ".../attempt-b/orchestration-generated-result.json", "sha256": "..." },
  "executed_in_current_attempt": 0,
  "imported_pass_count": 20,
  "scope": "shared Task174 orchestration only",
  "runtime_binding": "task175-provider-c",
  "no_retry": true
}
```

入口与receipt分别保留两个字段：`orchestration_controls_executed=0`、`orchestration_controls_imported=20`，并增加`prior_control_evidence_sha256`。旧的单一`orchestration_controls=20`不能继续作为本轮实测含义；若为兼容旧入口保留派生值，必须同时写明`derived_from_prior_evidence=true`，不能写入“本轮通过”。

## 绑定校验

入口在任何管理员检查、WPR start或目标进程启动前，按以下顺序只读校验：

1. attempt-b snapshot、receipt和`orchestration-generated-result.json`路径在仓库内，SHA-256与绑定文件一致；缺失、hash漂移或路径越界立即拒绝。
2. 源receipt的`orchestration_controls=20`、`ps_controls=4`、`reader_controls=16`、`binding_controls=3`，且`all_commands_joined=true`、`all_outputs_closed=true`、`first_failure_stop_no_retry=true`；整体`status=FAILED`允许存在，但失败原因只能是已封存的Y01语义差异。
3. orchestration result 的schema、`complete=true`、`expected_count=20`、completed集合必须恰为S01—S20且每项`passed=true`；ledger中的实例仅为fixture，不能被解释为真实WPR会话。
4. attempt-b 的20项运行所使用的编排/adapter/规则源码与c的相应文件逐项hash一致；若c改变了这些文件，绑定失效。Y01计数分类修复及c的host输出不得改变这组共享编排源码。
5. c的未来runtime `run_id`、nonce、instance、low host、reader、输入hash和二进制manifest单独核对；prior evidence只证明编排机制，不证明c的Provider语义、二进制或输入未漂移。
6. 生成新的preparation receipt时，保留`orchestration_controls_executed=0`和`orchestration_controls_imported=20`，并把所有历史来源hash写入ledger。只在上述条件全部满足时生成`runtime_entry=READY_WITH_IMPORTED_PRIOR_CONTROLS`。

任何一个校验失败都必须在启动管理员入口之前停止；不尝试补跑20项、不自动重写hash、不启动WPR、不操作外部进程。

## 证据边界

这项绑定只解决入口的编排准入，不把attempt-b的失败receipt变成整体PASS，也不把历史fixture执行当作本轮执行。c的B01/B03和Y01—Y06保持独立报告；attempt-b的43/43仍标为历史证据。真实运行receipt必须同时报告`prior_control_evidence_used=true`、来源RunId和两种计数。

它不绑定旧PS/reader/B02之外的任何结果，不覆盖Provider方法映射、WPR能力、ETL解码或CPU归因。真实管理员采样仍需用户另行授权；本设计不触发UAC或运行入口。

## 最小实施顺序

新尝试只做：生成绑定manifest→执行上述只读校验→生成新的启动receipt/launch绑定→停止写入并交Verifier。稳定复核只检查来源hash、20项集合、共享源码hash、当前c身份以及计数语义。通过后再向用户申请单次CaptureAuthorized和有限CleanupAuthorized；不在绑定尝试中采样。
