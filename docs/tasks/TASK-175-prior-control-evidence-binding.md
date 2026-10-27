# TASK-175：prior-control证据绑定与运行入口准入

日期：2026-10-27。状态：attempt-d 首次绑定校验发生 runtime_file_drift；随后未经新授权错误重跑，当前 attempt-d 判为 INVALID，不得用于采样准入。需要新的 RunId 与用户授权才能继续。不执行管理员采样。

## 背景

attempt-b 实测通过原4项PS、20项编排、16项reader和3项绑定，但因Y01首差异整体FAILED。attempt-c 仅按限定范围重建两套host，B01/B03和Y01—Y06通过，明确未重跑编排，因此`orchestration_controls_executed=0`。旧管理员入口只接受单一`orchestration_controls=20`，当前不能直接启动。

本卡只解决历史编排证据的可验证绑定，不把历史结果伪装为attempt-c重跑，也不执行WPR或管理员命令。

## 范围

新根：`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-d/`；准备RunId `task175-preparation-d`，未来运行RunId `task175-provider-d`，独立nonce、instance和runtime目录。保留a/b/c全部证据，禁止修改其快照或报告。

允许复制并校验：attempt-b的`stable-snapshot.json`、`preparation-receipt.json`、`orchestration-generated-result.json`、其声明的`Task173.Common.ps1`、`Task174.Orchestration.ps1`、`Task174.RuntimeAdapter.ps1`和相关命令/owner输出。只生成prior-control manifest、启动receipt/launch绑定及校验脚本。不得读取ZT/raw、启动Unity/Service/MCP、运行WPR/ETL/Provider采样、下载依赖/符号、修改生产源码、终止外部进程或重跑20项。

## 绑定契约

manifest必须声明：

- `mode=IMPORTED_PRIOR_STABLE`；来源attempt-b及snapshot/receipt/orchestration-result绝对仓库路径和SHA-256；
- `orchestration_controls_executed=0`、`orchestration_controls_imported=20`；
- 来源receipt的`orchestration_controls=20`、`ps=4`、`reader=16`、`binding=3`、joined/output closed/no-retry；整体FAILED仅因封存Y01首差异；
- orchestration result `schema`正确、`complete=true`、`expected_count=20`、S01—S20恰好各一次且全部passed；
- attempt-b和attempt-c共享编排/adapter/规则文件的hash关系满足冻结白名单；c的Provider host、输入、reader、WPR profile和二进制单独绑定；
- `prior_control_evidence_sha256`和来源文件hash写入新receipt及ledger。

所有校验必须在管理员身份检查、WPR start或任何目标进程启动之前完成。失败时只写失败receipt并停止，不补跑、不改hash、不伪填20、不操作默认或外部实例。

## 入口语义

新入口必须同时输出两个清晰字段：`orchestration_controls_executed=0`与`orchestration_controls_imported=20`，并设置`runtime_entry=READY_WITH_IMPORTED_PRIOR_CONTROLS`。若保留旧兼容字段，只能标注`derived_from_prior_evidence=true`，不能将其解释为本轮实测。

真实运行的后续receipt必须记录`prior_control_evidence_used=true`、来源RunId、来源snapshot hash及两种计数。该绑定只证明会话编排机制；不证明Provider方法映射、WPR能力、ETL解码或CPU归因。

## 固定检查与预算

准备唯一guarded调用，累计预算仍≤1200秒，累计已用48.7048616秒，剩余≤1151.2951384秒，不重置。检查只包含来源hash/20项集合/共享源码hash/当前c身份/计数语义/路径保护；不重跑43项或12次Provider语义。

首个必要失败即停，保留原文和receipt；Coder稳定后由原Verifier只读复核本卡绑定及紧邻入口检查。通过后仍需用户另行批准`CaptureAuthorized`和有限`CleanupAuthorized`，本卡不触发UAC或真实采样。
