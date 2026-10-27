# TASK-175：prior-control绑定新尝试 e 提案

日期：2026-10-27。状态：用户已批准 attempt-e；Coder 已启动。attempt-d因停止边界违规无效，不复用其PASS。

## 目标

在新的独立RunId下，只验证attempt-b的20项编排证据能否安全绑定到attempt-c的Provider运行身份。该尝试不重跑43项检查、不重跑Provider语义、不启动管理员入口/WPR/Unity、不执行采样。

## 失败原因与修复边界

attempt-d首次校验发现本地`Run-Once-Administrator.ps1`和`Task175.PriorControl.ps1`的声明hash落后于文件内容，按规则停止；随后未经新授权重跑，导致attempt-d整体无效。

attempt-e只改变准备顺序和证据封存：

1. 在临时 authoring 区生成完整脚本与配置；
2. 脚本和配置全部停止写入；
3. 对所有运行时脚本计算最终SHA-256；
4. 将最终hash写入只读 command/launch manifest；
5. 再复制冻结脚本到执行目录，并核对复制前后hash；
6. 只读绑定校验通过后生成 receipt；
7. 任一失败立即停止，禁止修改hash、重新运行或换同一RunId继续。

执行脚本自身不得在运行中修改自己的声明hash。authoring目录和执行目录必须分离，且执行目录写保护；若Windows文件权限无法安全设置，则改为只读来源快照加复制后一次性核对，并把保护能力写入receipt，不能假称不可变。

## 绑定内容

继续引用attempt-b：

- stable snapshot SHA-256：`fb4f30e72165883ce81a691b7847ff22c2f5a2bf1f458de9f5f20adc1c88f7c7`；
- `preparation-receipt.json`；
- `orchestration-generated-result.json`；
- S01–S20恰好一项且全部通过；
- 共享编排、adapter、Rules和WPR profile hash。

继续绑定attempt-c：

- Y02输入hash和字节数；
- low Provider host、Reader、WPR profile及binary manifest；
- attempt-c稳定快照 SHA-256：`33b1db46c62fd755eff6b6353e960dc5fbf443088a1a43b2e7694c0e07a7e177`。

receipt必须同时记录：

```text
orchestration_controls_executed = 0
orchestration_controls_imported = 20
prior_control_evidence_used = true
runtime_entry = READY_WITH_IMPORTED_PRIOR_CONTROLS
```

不得把导入的20项写成本轮实测20项。

## 固定预算与停止规则

累计准备预算沿用1200秒口径，已用48.7048616秒；新尝试最多使用剩余1151.2951384秒，不重置预算。唯一guarded准备调用只执行来源核对、最终hash核对、路径保护和计数语义检查。

首个必要失败立即封存原错误、ledger、owner、stdout/stderr和closure，之后项标记NOT_RUN；不自动修复、不重写hash、不重试、不使用同一RunId继续。稳定后只读Verifier仅复核本提案范围。

## 通过后的边界

通过只表示 prior-control 证据绑定成立。它仍不证明WPR能力、ETL解码、Provider方法映射或CPU归因。真实管理员采样必须在本尝试稳定复核后，由用户另行批准`CaptureAuthorized`及必要的`CleanupAuthorized`。
